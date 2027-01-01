extends LitSuiteSection

## Shader library and precompile: the variant matrix derived from the axes (names,
## flags round trips, selection closure, interaction rules, entry files matching the
## generated source), every variant compiled and rendered by the real renderer (a
## broken variant falls back to the unlit material and reads white in the dark), the
## on-disk entry shaders, the world-SDF encode pipeline, and the precompiler's work
## list, bundle hash, marker, config file, labels, and overlay.

const Lib := preload("res://addons/lit/runtime/lit_shader_library.gd")
const Pre := preload("res://addons/lit/runtime/lit_shader_precompiler.gd")
const Globals := preload("res://addons/lit/runtime/lit_shader_globals.gd")
const Overlay := preload("res://addons/lit/nodes/lit_precompile_overlay.gd")
const Config := preload("res://addons/lit/editor/lit_precompile_config.gd")
const SHADER_DIR := "res://addons/lit/shaders/"
const AMBIENT := 0.1


func run() -> void:
	env(Color(AMBIENT, AMBIENT, AMBIENT))
	_matrix()
	_selection_closure()
	_interaction_rules()
	_entry_equivalence()
	await _render_matrix()
	_precompiler()
	await _ramp_twins()
	await _overlay()


func _parse(src: String) -> Dictionary:
	var d := {"shader_type": "", "render_mode": "", "defines": {}, "includes": {}}
	for line in src.split("\n"):
		var l: String = line.strip_edges()
		if l.begins_with("shader_type"):
			d.shader_type = l.substr(0, l.find(";") + 1)
		elif l.begins_with("render_mode"):
			d.render_mode = l.substr(0, l.find(";") + 1)
		elif l.begins_with("#define"):
			d.defines[l.substr(7).strip_edges()] = true
		elif l.begins_with("#include"):
			d.includes[l.substr(8).strip_edges()] = true
	return d


func _matrix() -> void:
	var case_name := "variant_matrix"
	var all: Array = Lib.all_variant_flags()
	check_true(case_name, "matrix non-empty (%d variants from %d axes)" % [all.size(), Lib.AXES.size()], not all.is_empty())
	var names := {}
	var ok_prune := true
	var ok_unique := true
	var ok_inverse := true
	var ok_src := true
	var ok_flags_of := true
	var ok_line := true
	var ok_cone := true
	for fl in all:
		var f: String = Lib.variant_name(fl) + ".gdshader"
		ok_prune = ok_prune and Lib._prune(fl) == fl
		ok_line = ok_line and (fl & Lib.F_LINE == 0 or fl & Lib.F_STOCH != 0)
		ok_cone = ok_cone and fl & (Lib.F_CONE | Lib.F_STOCH) != Lib.F_CONE | Lib.F_STOCH
		ok_unique = ok_unique and not names.has(f)
		names[f] = true
		ok_inverse = ok_inverse and Lib.flags_from_path(SHADER_DIR + f) == fl \
				and Lib.flags_from_variant_name(f.get_basename()) == fl
		var p := _parse(Lib.source_for(fl))
		var want := {}
		for axis in Lib.AXES:
			if fl & axis.flag != 0:
				want[axis.define] = true
		ok_src = ok_src and p.defines == want and p.includes.size() == 1 and p.shader_type != "" and p.render_mode != ""
		ok_flags_of = ok_flags_of and Lib.flags_of(Lib.get_receiver(fl)) == fl
	check_true(case_name, "prune is a fixed point on every member", ok_prune)
	check(case_name, "the matrix holds 80 variants", 80, all.size())
	check_true(case_name, "every line member carries stoch", ok_line)
	check_true(case_name, "no member carries cone with stoch", ok_cone)
	check_true(case_name, "variant names are unique", ok_unique)
	check_true(case_name, "name <-> flags inverse for every variant", ok_inverse)
	check_true(case_name, "generated source: defines from the axes, one include", ok_src)
	check_true(case_name, "flags_of reads the flags back from generated shaders", ok_flags_of)
	for tier in Lib.ENTRY_PATHS:
		check_true(case_name, "entry tier %d is a matrix member" % tier, all.has(tier))
	check(case_name, "unknown variant name maps to -1", -1, Lib.flags_from_variant_name("lit_receiver_bogus"))
	check(case_name, "non-Lit shader path maps to -1", -1, Lib.flags_from_path("res://foo.gdshader"))
	check_true(case_name, "get_receiver caches (same object twice)", is_same(Lib.get_receiver(Lib.F_CONE), Lib.get_receiver(Lib.F_CONE)))
	check_true(case_name, "generated source carries the plugin version", Lib.source_for(0).contains("lit_version=%s" % lit_version))


func _fold(flags_list: Array[int], combo: int) -> int:
	var out := 0
	for i in flags_list.size():
		if combo & (1 << i) != 0:
			out |= flags_list[i]
	return out


func _selection_closure() -> void:
	var case_name := "variant_selection"
	var node_axes: Array[int] = []
	var act_axes: Array[int] = []
	var tier_mask := 0
	for axis in Lib.AXES:
		match axis.scope:
			"node": node_axes.append(axis.flag)
			"activity": act_axes.append(axis.flag)
			"tier": tier_mask |= axis.flag
	check(case_name, "TIER_MASK equals the tier-scope axes", tier_mask, Lib.TIER_MASK)
	var members := {}
	for fl in Lib.all_variant_flags():
		members[fl] = true
	var ok := 0
	var total := 0
	for tier in Lib.ENTRY_PATHS:
		for nc in 1 << node_axes.size():
			var node := _fold(node_axes, nc)
			for ac in 1 << act_axes.size():
				var act := _fold(act_axes, ac)
				total += 1
				var got: int = Lib.resolve(tier, node, act)
				if members.has(got) and (got & tier_mask) == tier:
					ok += 1
	check(case_name, "resolve() over every legal input lands on a member with its tier preserved", total, ok)


func _interaction_rules() -> void:
	var case_name := "variant_rules"
	var rules := [
		[Lib.F_YSORT, Lib.F_SELF_EXCL, 0, "ysort implies self-exclusion"],
		[Lib.F_LINE, Lib.F_LINE | Lib.F_STOCH, Lib.F_CONE, "line implies stoch"],
		[Lib.F_CONE | Lib.F_STOCH, Lib.F_STOCH, Lib.F_CONE, "stoch folds cone"],
		[Lib.F_CONE | Lib.F_LINE, Lib.F_STOCH | Lib.F_LINE, Lib.F_CONE, "line folds cone into stoch"],
		[Lib.F_MASKS | Lib.F_GX, Lib.F_MASKS, Lib.F_GX, "masks folds gx"],
		[Lib.F_RX | Lib.F_GX, Lib.F_RX, Lib.F_GX, "rx folds gx"],
		[Lib.F_MASKS | Lib.F_RX | Lib.F_GX, Lib.F_MASKS | Lib.F_RX, Lib.F_GX, "masks+rx folds gx"],
	]
	for r in rules:
		var got: int = Lib._prune(r[0])
		check_true(case_name, r[3], got & r[1] == r[1] and got & r[2] == 0)


func _entry_equivalence() -> void:
	var case_name := "entry_shaders"
	for tier in Lib.ENTRY_PATHS:
		var path: String = Lib.ENTRY_PATHS[tier]
		var a := _parse(FileAccess.get_file_as_string(path))
		var b := _parse(Lib.source_for(tier))
		check_true(case_name, "%s matches the generated source for its tier" % path.get_file(),
				a.shader_type == b.shader_type and a.render_mode == b.render_mode and a.defines == b.defines and a.includes == b.includes)
		var sh := load(path) as Shader
		check_true(case_name, "%s compiles (uniforms visible)" % path.get_file(), sh != null and sh.get_shader_uniform_list().size() > 10)
		check(case_name, "%s flags_of from its path" % path.get_file(), tier, Lib.flags_of(sh))
	check_true(case_name, "common include resolves", ResourceLoader.exists(Lib.COMMON_INCLUDE_PATH))
	check(case_name, "every include unit ships", 10, Lib.INCLUDE_UNITS.size())


func _render_matrix() -> void:
	var case_name := "variant_render"
	var all: Array = Lib.all_variant_flags()
	label("every receiver variant rendered: dark with no light, lit under one (a broken variant reads white)",
			Vector2(24, 74))
	var sprites: Array = []
	var origin := Vector2(60, 130)
	var t0 := Time.get_ticks_msec()
	for i in all.size():
		var fl: int = all[i]
		var s := Sprite2D.new()
		s.texture = tex_sized(Vector2(36, 36))
		var mat := ShaderMaterial.new()
		mat.shader = Lib.get_receiver(fl)
		s.material = mat
		@warning_ignore("integer_division")
		s.position = origin + Vector2((i % 12) * 100, (i / 12) * 110)
		add_child(s)
		label(Lib.variant_name(fl).trim_prefix("lit_receiver_").replace("_", "\n"), s.position + Vector2(-18, 22), 9)
		sprites.append([fl, s])
	var t1 := Time.get_ticks_msec()
	await frames(3)
	var t2 := Time.get_ticks_msec()
	var img := await capture()
	say("SUITE   variant matrix: %d shaders created in %d ms, first 3 frames %d ms" % [all.size(), t1 - t0, t2 - t1])
	var dark_ok := 0
	var compiled := 0
	var kept := 0
	for e in sprites:
		var v := lum(img, e[1].position, 4)
		if v < AMBIENT + 0.08:
			dark_ok += 1
		else:
			check_approx(case_name, "%s renders dark with no light" % Lib.variant_name(e[0]), AMBIENT, v, 0.08)
		if (e[1].material as ShaderMaterial).shader.get_shader_uniform_list().size() > 10:
			compiled += 1
		if Lib.flags_of((e[1].material as ShaderMaterial).shader) == e[0]:
			kept += 1
	say("SUITE   variant matrix: uniform lists read in %d ms" % (Time.get_ticks_msec() - t2))
	check(case_name, "variants reporting their uniforms (compiled under the real renderer)", all.size(), compiled)
	check(case_name, "variants rendering ambient-dark with no light (no fallback-white)", all.size(), dark_ok)
	check(case_name, "the registry left every variant on its own shader (no activity, no walk)", all.size(), kept)
	var l := point_light(Vector2(640, 300), 900.0, 0.6, Color.WHITE, 400.0)
	l.falloff = 0.0
	await frames(2)
	img = await capture()
	var lit_ok := 0
	for e in sprites:
		var v := lum(img, e[1].position, 4)
		if v > AMBIENT + 0.25:
			lit_ok += 1
		else:
			check_gt(case_name, "%s lights up under a point light" % Lib.variant_name(e[0]), v, AMBIENT, 0.25)
	check(case_name, "variants lit by a point light", all.size(), lit_ok)
	l.queue_free()
	var mgr := get_node("/root/LitManager")
	var wsdf := mgr.get_node_or_null("LitWorldSdf") as SubViewport
	check_true("world_sdf", "the world-SDF SubViewport lives under LitManager", wsdf != null)
	check_true("world_sdf", "world-SDF encode shader compiled",
			wsdf != null and (wsdf.get_child(0).get_child(0).material as ShaderMaterial).shader.get_shader_uniform_list().size() > 0)
	if RenderingServer.has_method("get_rendering_device") \
			and RenderingServer.call("get_rendering_device") != null:
		check(("world_sdf"), "R16F pack pipeline ready on a RenderingDevice renderer", 2, mgr._registry._world_sdf._wsdf_rd_init)
	else:
		check(("world_sdf"), "no RenderingDevice (Compatibility): the R16F pack is skipped", -1, mgr._registry._world_sdf._wsdf_rd_init)


func _precompiler() -> void:
	var case_name := "precompile"
	var work: Array = Pre.work_list()
	var entries_folded := true
	for tier in Lib.ENTRY_PATHS:
		entries_folded = entries_folded and work.has(Lib.ENTRY_PATHS[tier]) != work.has(tier)
	var has_variants := true
	var twins := 0
	for fl in Pre.default_variant_flags():
		var twin: int = (fl & ~Lib.F_RAMP) | Lib.F_SELF_EXCL
		if fl & Lib.F_RAMP != 0 and work.has(twin):
			twins += 1
			has_variants = has_variants and not work.has(fl)
		else:
			has_variants = has_variants and work.has(fl)
	var cfg_present := FileAccess.file_exists(Pre.CONFIG_PATH)
	if cfg_present:
		check_true(case_name, "a lit_precompile.cfg is present: work list comes from it", work.size() > 0)
	else:
		check_true(case_name, "each entry file or its base variant is listed, never both", entries_folded)
		check_true(case_name, "full work list carries the world-SDF encode shader", work.has("res://addons/lit/shaders/sdf/lit_world_sdf_encode.gdshader"))
		check_true(case_name, "default work list carries every default variant once, ramp twins folded", has_variants)
		check(case_name, "20 ramp variants fold into their full-tier twins", 20, twins)
	var pair := [Lib.F_SELF_EXCL | Lib.F_CONE, Lib.F_CONE | Lib.F_RAMP, Lib.ENTRY_PATHS[0], 0]
	check(case_name, "dedupe keeps one of each twin pair", 2, Pre.dedupe(pair).size())
	check(case_name, "dedupe keeps a ramp variant whose twin is absent", 1, Pre.dedupe([Lib.F_CONE | Lib.F_RAMP]).size())
	check(case_name, "static shaders: three entries + encoder", 4, Pre.static_shaders().size())
	var ysort_was = ProjectSettings.get_setting("lit/render/y_sorting", false)
	set_setting("lit/render/y_sorting", false)
	var dflt: Array[int] = Pre.default_variant_flags()
	var on_ysort := 0
	for fl in dflt:
		if fl & Lib.F_YSORT != 0:
			on_ysort += 1
	check(case_name, "default build with y_sorting off: 60 variants (fast 40 + full 20)", 60, dflt.size())
	check(case_name, "and none on the y-sort tier", 0, on_ysort)
	set_setting("lit/render/y_sorting", true)
	check(case_name, "default build with y_sorting on: the full 80", 80, Pre.default_variant_flags().size())
	var ys_cfg := ConfigFile.new()
	ys_cfg.set_value("lit", "shaders", PackedStringArray([]))
	var sixty := PackedStringArray()
	for fl in dflt:
		sixty.append(Lib.variant_name(fl))
	ys_cfg.set_value("lit", "variants", sixty)
	check(case_name, "a config naming the 60 non-ysort members parses to 80 with y_sorting on", 80, Array(Pre.parse_config(ys_cfg)).size())
	set_setting("lit/render/y_sorting", false)
	check(case_name, "and to 60 with it off", 60, Array(Pre.parse_config(ys_cfg)).size())
	ys_cfg.set_value("lit", "variants", PackedStringArray(["lit_receiver_stoch_line_ysort"]))
	check(case_name, "a config naming only a y-sort variant parses to an empty list with y_sorting off (not null)", [], Pre.parse_config(ys_cfg))
	set_setting("lit/render/y_sorting", true)
	check(case_name, "and keeps it with y_sorting on", [Lib.F_SELF_EXCL | Lib.F_YSORT | Lib.F_STOCH | Lib.F_LINE], Pre.parse_config(ys_cfg))
	ys_cfg.set_value("lit", "variants", PackedStringArray(["lit_receiver_cone_fast_ramp"]))
	check(case_name, "one fast variant with y_sorting on yields itself then its y-sort counterpart only",
			[Lib.F_CONE | Lib.F_RAMP, Lib.F_SELF_EXCL | Lib.F_YSORT | Lib.F_CONE], Pre.parse_config(ys_cfg))
	var cone_full: int = Lib.resolve(Lib.F_SELF_EXCL, 0, Lib.F_CONE)
	var found := {"flags": [0, Lib.F_SELF_EXCL, cone_full, Lib.F_SELF_EXCL | Lib.F_YSORT], "shaders": [Lib.ENTRY_PATHS[0]]}
	var gap_cfg := ConfigFile.new()
	gap_cfg.set_value("lit", "variants", PackedStringArray([Lib.variant_name(0), Lib.variant_name(Lib.F_SELF_EXCL), Lib.variant_name(cone_full)]))
	gap_cfg.set_value("lit", "shaders", PackedStringArray([Lib.ENTRY_PATHS[0]]))
	var gaps: Dictionary = Config.config_gaps(found, gap_cfg)
	check_true(case_name, "config gaps: a config covering the scan has none (y-sort tier follows the setting)",
			gaps.variants.is_empty() and gaps.shaders.is_empty())
	gap_cfg.set_value("lit", "variants", PackedStringArray([Lib.variant_name(0), Lib.variant_name(Lib.F_SELF_EXCL)]))
	gap_cfg.set_value("lit", "shaders", PackedStringArray([]))
	gaps = Config.config_gaps(found, gap_cfg)
	check(case_name, "config gaps name a scanned variant the config leaves out", PackedStringArray([Lib.variant_name(cone_full)]), gaps.variants)
	check(case_name, "config gaps name a scanned shader the config leaves out", PackedStringArray([Lib.ENTRY_PATHS[0]]), gaps.shaders)
	set_setting("lit/render/y_sorting", ysort_was)
	var h1: String = Pre.bundle_hash(work)
	check_true(case_name, "bundle hash is a 32-char md5", h1.length() == 32)
	check(case_name, "bundle hash is deterministic", h1, Pre.bundle_hash(work))
	check_true(case_name, "bundle hash changes with the work list", Pre.bundle_hash([0]) != h1)
	if bool(ProjectSettings.get_setting("lit/startup/precompile_shaders", false)):
		check_true(case_name, "marker fresh after this run's boot precompile", Pre.marker_fresh(work))
	check_true(case_name, "marker not fresh for a different work list", not Pre.marker_fresh([0]))
	var values: Dictionary = Pre.marker_values(work)
	check(case_name, "marker values carry the bundle hash", h1, values.bundle)
	check(case_name, "marker values carry the work-list hash", str(work).md5_text(), values.worklist)
	check(case_name, "marker values carry the renderer and driver",
			"%s/%s" % [RenderingServer.get_current_rendering_method(), RenderingServer.get_current_rendering_driver_name()], values.renderer)
	var marker_backup := FileAccess.get_file_as_bytes(Pre.MARKER_PATH)
	Pre._write_marker(Pre.marker_values([Lib.F_CONE]))
	check_true(case_name, "a written marker reads back fresh for its own work list", Pre.marker_fresh([Lib.F_CONE]))
	check_true(case_name, "and not fresh for the full list", not Pre.marker_fresh(work))
	if marker_backup.is_empty():
		DirAccess.remove_absolute(Pre.MARKER_PATH)
	else:
		FileAccess.open(Pre.MARKER_PATH, FileAccess.WRITE).store_buffer(marker_backup)
	check(case_name, "one worker for a single item", 1, Pre.worker_count(1))
	var by_threads: int = maxi(OS.get_processor_count() / Pre.THREADS_PER_WORKER, 1)
	check(case_name, "default: one worker per 6 hardware threads, capped at 4",
			mini(by_threads, Pre.DEFAULT_MAX_WORKERS), Pre.worker_count(1000))
	set_setting(Pre.SETTING_MAX_WORKERS, 1)
	check(case_name, "precompile_max_workers 1 caps the farm at one worker", 1, Pre.worker_count(1000))
	set_setting(Pre.SETTING_MAX_WORKERS, 16)
	check(case_name, "precompile_max_workers 16 leaves the 6-thread rule in charge", mini(by_threads, 16), Pre.worker_count(1000))
	set_setting(Pre.SETTING_MAX_WORKERS, Pre.DEFAULT_MAX_WORKERS)
	var walk_ok := true
	for size in 8:
		var seen := {}
		for step in size:
			seen[Pre.walk_index(step, size)] = true
		walk_ok = walk_ok and seen.size() == size and (size == 0 or (seen.has(0) and seen.has(size - 1)))
	check_true(case_name, "build order visits every item exactly once (sizes 0-7)", walk_ok)
	check(case_name, "build order alternates the list's two ends", [0, 4, 1, 3, 2],
			[Pre.walk_index(0, 5), Pre.walk_index(1, 5), Pre.walk_index(2, 5), Pre.walk_index(3, 5), Pre.walk_index(4, 5)])
	check(case_name, "variant_label(0)", "base", Pre.variant_label(0))
	check_true(case_name, "variant_label names the axes", Pre.variant_label(Lib.F_CONE | Lib.F_SELF_EXCL).contains("shadow_cone")
			and Pre.variant_label(Lib.F_CONE | Lib.F_SELF_EXCL).contains("self_exclusion"))
	check(case_name, "item_label of a path is its basename", "lit_receiver_fast", Pre.item_label(Lib.ENTRY_PATHS[0]))
	check(case_name, "done_key of a variant", "f_%d" % Lib.F_CONE, Pre.done_key(Lib.F_CONE))
	check_true(case_name, "done_key of a path is stable", Pre.done_key("a") == Pre.done_key("a") and Pre.done_key("a") != Pre.done_key("b"))
	if not cfg_present:
		# Parsed with y_sorting off: on, every kept variant also brings its y-sort counterpart.
		var ys_saved = ProjectSettings.get_setting("lit/render/y_sorting", false)
		set_setting("lit/render/y_sorting", false)
		var cfg := ConfigFile.new()
		# (Unknown shader paths and variant names are skipped with a Lit warning; that path
		# is left unexercised so a green run stays warning-free.)
		cfg.set_value("lit", "shaders", PackedStringArray([Lib.ENTRY_PATHS[0]]))
		cfg.set_value("lit", "variants", PackedStringArray(["lit_receiver_fast", "lit_receiver_cone"]))
		if cfg.save(Pre.CONFIG_PATH) == OK:
			var parsed = Pre.config_work_list()
			DirAccess.remove_absolute(Pre.CONFIG_PATH)
			check_true(case_name, "config file: shader paths and variant names parse into a work list",
					parsed is Array and parsed.size() == 3 and parsed[0] == Lib.ENTRY_PATHS[0]
					and parsed[1] == 0 and parsed[2] == (Lib.F_CONE | Lib.F_SELF_EXCL))
			check_true(case_name, "config file removed again", not FileAccess.file_exists(Pre.CONFIG_PATH))
		var stale := ConfigFile.new()
		stale.set_value("lit", "shaders", PackedStringArray([]))
		stale.set_value("lit", "variants", PackedStringArray(["lit_receiver_cone_stoch", "lit_receiver_stoch_line_fast"]))
		# (The stale name warns; the rejection is the check.)
		var kept = Pre.parse_config(stale)
		check_true(case_name, "a stale variant name (lit_receiver_cone_stoch) is rejected and the current one kept",
				kept is Array and kept == [Lib.F_STOCH | Lib.F_LINE])
		stale.set_value("lit", "variants", PackedStringArray(["lit_receiver_cone_stoch"]))
		check_true(case_name, "a config naming only stale variants falls back to the full build (null)", Pre.parse_config(stale) == null)
		if stale.save(Pre.CONFIG_PATH) == OK:
			check_true(case_name, "config_work_list applies that fallback from the file", Pre.config_work_list() == null)
			DirAccess.remove_absolute(Pre.CONFIG_PATH)
		set_setting("lit/render/y_sorting", ys_saved)
		check_true(case_name, "no config file: config_work_list is null", Pre.config_work_list() == null)
	var used = Pre.used_post_shaders()
	var all_post := used is Array
	for pth in (used if used is Array else []):
		all_post = all_post and String(pth).ends_with(".gdshader") and ResourceLoader.exists(String(pth))
	check_true(case_name, "used_post_shaders() lists existing post-effect shaders referenced by saved scenes (%d found)" % (used.size() if used is Array else -1),
			all_post)
	var all_axes := 0
	for axis in Lib.AXES:
		all_axes |= int(axis.flag)
	check(case_name, "the config scan detects every variant axis of the shader library", all_axes, Config.SCANNED_AXES)
	if not cfg_present:
		# The editor's "Generate Lit Precompile Config" is runtime-safe: scan the saved
		# scenes, write the config, parse it back, remove it again.
		# A saved fixture with a shadowless and a Cone Traced line light joins the scan.
		var fixture := "res://Test/test_suite/shader_library/scan_fixture.tscn"
		var fx_root := Node2D.new()
		var dark := LitLineLight2D.new()
		dark.name = "Shadowless"
		dark.shadow_enabled = false
		fx_root.add_child(dark)
		dark.owner = fx_root
		var cone := LitLineLight2D.new()
		cone.name = "ConeTraced"
		cone.shadow_enabled = true
		cone.shadow_algorithm = Lib.ShadowAlgorithm.CONE_TRACED
		fx_root.add_child(cone)
		cone.owner = fx_root
		# Subclassed nodes scan as their base class: a line light and a receiver.
		var sub_line := "res://Test/test_suite/shader_library/scan_fixture_line.gd"
		var sub_rx := "res://Test/test_suite/shader_library/scan_fixture_receiver.gd"
		var fa := FileAccess.open(sub_line, FileAccess.WRITE)
		fa.store_string("extends LitLineLight2D\n")
		fa.close()
		fa = FileAccess.open(sub_rx, FileAccess.WRITE)
		fa.store_string("extends LitSprite2D\n")
		fa.close()
		var line_script := load(sub_line) as Script
		var rx_script := load(sub_rx) as Script
		check(case_name, "a LitLineLight2D subclass scans as its base", "res://addons/lit/nodes/lit_line_light_2d.gd", Config.lit_base_path(line_script))
		check(case_name, "a LitSprite2D subclass scans as its base", "res://addons/lit/nodes/lit_sprite_2d.gd", Config.lit_base_path(rx_script))
		check(case_name, "a non-Lit script scans as nothing", "", Config.lit_base_path(get_script()))
		var sub := line_script.new() as LitLineLight2D
		sub.name = "Subclassed"
		sub.shadow_enabled = true
		fx_root.add_child(sub)
		sub.owner = fx_root
		var sub_r := rx_script.new() as LitSprite2D
		sub_r.name = "SubclassedReceiver"
		sub_r.texture = tex_sized(Vector2(8, 8))
		fx_root.add_child(sub_r)
		sub_r.owner = fx_root
		var packed := PackedScene.new()
		packed.pack(fx_root)
		check(case_name, "line-light scan fixture saved", OK, ResourceSaver.save(packed, fixture))
		fx_root.free()
		var gen: Dictionary = Config.generate()
		DirAccess.remove_absolute(ProjectSettings.globalize_path(fixture))
		for p in [sub_line, sub_rx, sub_line + ".uid", sub_rx + ".uid"]:
			DirAccess.remove_absolute(ProjectSettings.globalize_path(p))
		check_true(case_name, "scan fixture removed again", not FileAccess.file_exists(fixture)
				and not FileAccess.file_exists(sub_line) and not FileAccess.file_exists(sub_rx))
		check_true(case_name, "Generate Lit Precompile Config writes lit_precompile.cfg",
				bool(gen.get("saved", false)) and FileAccess.file_exists(Pre.CONFIG_PATH))
		check_true(case_name, "generated config lists the fast receiver variant and the entry shaders",
				Array(gen.get("variants", [])).has("lit_receiver_fast") and Array(gen.get("shaders", [])).has(Lib.ENTRY_PATHS[0]))
		var ramp_listed := false
		for vname in Array(gen.get("variants", [])):
			ramp_listed = ramp_listed or String(vname).ends_with("_ramp")
		check_true(case_name, "generated config lists the ramp variants (a saved test scene uses shadow_ramp)", ramp_listed)
		var members := {}
		for fl in Lib.all_variant_flags():
			members[fl] = true
		var line_stoch := false
		var cone_stoch := false
		var all_members := true
		for vname in Array(gen.get("variants", [])):
			var s := String(vname)
			line_stoch = line_stoch or (s.contains("_line") and s.contains("_stoch"))
			cone_stoch = cone_stoch or (s.contains("_cone") and s.contains("_stoch"))
			all_members = all_members and members.has(Lib.flags_from_variant_name(s))
		check_true(case_name, "scanned line lights (shadowless and Cone Traced) list a stoch+line variant", line_stoch)
		check_true(case_name, "stoch+line is listed on the fast and full receiver tiers",
				Array(gen.get("variants", [])).has("lit_receiver_stoch_line_fast") and Array(gen.get("variants", [])).has("lit_receiver_stoch_line"))
		check_true(case_name, "no generated name carries cone with stoch", not cone_stoch)
		check_true(case_name, "every generated name round-trips to a matrix member", all_members)
		var listed = Pre.config_work_list()
		check_true(case_name, "generated config parses back into a non-empty work list", listed is Array and listed.size() > 0)
		DirAccess.remove_absolute(Pre.CONFIG_PATH)
		check_true(case_name, "generated config removed again", not FileAccess.file_exists(Pre.CONFIG_PATH))
	_worker_protocol()
	var mgr := get_node("/root/LitManager")
	check_true(case_name, "LitManager exposes precompile_shaders()", mgr.has_method("precompile_shaders"))
	check_true(case_name, "LitManager exposes the progress and finished signals",
			mgr.has_signal("precompile_progress") and mgr.has_signal("precompile_finished"))
	var undeclared := 0
	for g in Globals.defs():
		undeclared += int(not ProjectSettings.has_setting("shader_globals/" + g.name))
	check(case_name, "every Lit shader global is persisted in project.godot", 0, undeclared)
	check(case_name, "add_missing is a no-op once they are", 0, Globals.add_missing())


## The follow side of a worker bake, driven by hand: the plan a worker thread would
## publish, then done-files appearing in the worker directory. No process is spawned.
class WarningCatcher extends Logger:
	var lines: PackedStringArray = []
	var _mutex := Mutex.new()

	func _log_error(_function: String, _file: String, _line: int, code: String, rationale: String,
			_editor_notify: bool, _error_type: int, _script_backtraces: Array[ScriptBacktrace]) -> void:
		_mutex.lock()
		lines.append(code + " " + rationale)
		_mutex.unlock()

	func _log_message(_message: String, _error: bool) -> void:
		pass

	func count(text: String) -> int:
		_mutex.lock()
		var n := 0
		for l in lines:
			if l.contains(text):
				n += 1
		_mutex.unlock()
		return n


## The fast-tier ramp variants dedupe folds into their full-tier twins are still what the
## runtime requests, so they count as warmed and the silent pass instantiates them: a
## shadow ramp turned on after a precompile compiles nothing mid-game and warns of nothing.
func _ramp_twins() -> void:
	var case_name := "precompile_ramp_twin"
	var dflt: Array = Pre.dedupe(Array(Pre.default_variant_flags()))
	var twins: Array[int] = Pre.folded_twins(dflt)
	var requestable := 0
	var covered := 0
	var doubled := 0
	for fl in Lib.all_variant_flags():
		if fl & Lib.F_RAMP != 0 and fl & Lib.F_SELF_EXCL == 0:
			requestable += 1
			if dflt.has(fl) or twins.has(fl):
				covered += 1
			if dflt.has(fl) and twins.has(fl):
				doubled += 1
	check(case_name, "the default list folds 20 ramp twins", 20, twins.size())
	check(case_name, "every fast-tier ramp variant the runtime can request is listed or a folded twin", requestable, covered)
	check(case_name, "no twin is also listed", 0, doubled)
	var one: Array[int] = Pre.folded_twins([Lib.F_SELF_EXCL | Lib.F_CONE, Lib.ENTRY_PATHS[0]])
	check_true(case_name, "a listed full-tier variant yields its fast ramp twin", one.size() == 1 and one[0] == Lib.F_CONE | Lib.F_RAMP)
	check(case_name, "a listed twin pair yields nothing", 0, Pre.folded_twins([Lib.F_SELF_EXCL | Lib.F_CONE, Lib.F_CONE | Lib.F_RAMP]).size())
	check(case_name, "a y-sort variant has no twin", 0, Pre.folded_twins([Lib.F_SELF_EXCL | Lib.F_YSORT]).size())

	var catcher := WarningCatcher.new()
	OS.add_logger(catcher)
	var fl := floor_receiver(Rect2(1000, 780, 360, 240))
	var light := point_light(Vector2(1120, 900), 200.0, 0.9, Color.WHITE, 80.0)
	light.shadow_enabled = true
	var props := group("RampTwin")
	var post := box_receiver(Vector2(1180, 960), Vector2(8, 8), Color.WHITE, props)
	occluder(Vector2(1220, 900), Vector2(16, 60), props)
	await frames(2)
	var pre: Node = Pre.new()
	add_child(pre)
	pre.start(true)
	if pre.is_processing():
		await pre.finished
	pre.queue_free()
	await frames(2)
	var warmed := 0
	var instantiated := 0
	for twin in Pre.folded_twins(Pre.work_list()):
		warmed += int(Lib._warmed.has(twin))
		instantiated += int(Lib._receivers.has(twin))
	var expect := Pre.folded_twins(Pre.work_list()).size()
	check(case_name, "the silent pass marks every folded twin warmed", expect, warmed)
	check(case_name, "and instantiates it", expect, instantiated)
	var build: Node = Pre.new()
	add_child(build)
	build._work = Pre.work_list()
	build._build_quads()
	var gl := RenderingServer.get_current_rendering_method() == "gl_compatibility"
	check(case_name, "GL warms the whole list in one frame, elsewhere the quad pool", build._work.size() if gl else Pre.QUAD_POOL, build._quads.size())
	check(case_name, "GL shows the notice for painted frames before the compile", Pre.NOTICE_FRAMES if gl else 0, build._notice_frames)
	check_true(case_name, "GL warm quads sit on the takeover layer, elsewhere the default",
			build._quads[0].visibility_layer == (Pre.TAKEOVER_LAYER if gl else 1))
	build.queue_free()
	if OS.has_feature("web"):
		check_true(case_name, "a web build never trusts the marker", not Pre.marker_fresh(Pre.work_list()))
	var before := catcher.count("compiled mid-game")
	post.shadow_ramp = 100.0
	await frames(6)
	var after: int = Lib.flags_of((fl.material as ShaderMaterial).shader)
	check_true(case_name, "a sibling's shadow_ramp moves the fast-tier floor to its ramp variant",
			after & Lib.F_RAMP != 0 and after & Lib.F_SELF_EXCL == 0)
	check(case_name, "no 'compiled mid-game' warning after the precompile", 0, catcher.count("compiled mid-game") - before)
	check_true(case_name, "the floor's ramp variant counts as warmed", Lib._warmed.has(after))
	OS.remove_logger(catcher)
	props.queue_free()
	light.queue_free()
	fl.queue_free()
	await frames(1)


func _worker_protocol() -> void:
	var case_name := "precompile_workers"
	var wd := ProjectSettings.globalize_path(Pre.WORKER_DIR)
	var existed := DirAccess.dir_exists_absolute(wd)
	DirAccess.make_dir_recursive_absolute(wd)
	var items: Array = [Lib.F_CONE, Lib.F_STOCH, Lib.ENTRY_PATHS[0]]
	var paths: Array[String] = []
	Pre.clear_worker_dir()
	for item in items:
		paths.append(wd.path_join(Pre.done_key(item)))

	var worker := Pre.new()
	check_true(case_name, "the first claim of an item wins", worker._claim(items[0]))
	check_true(case_name, "a second claim of the same item loses", not worker._claim(items[0]))
	check_true(case_name, "another item is still free to claim", worker._claim(items[1]))
	check_true(case_name, "a claim records which process took the item",
			FileAccess.file_exists("%s.claim/%d" % [paths[0], OS.get_process_id()]))
	worker.free()

	var marker_backup := FileAccess.get_file_as_bytes(Pre.MARKER_PATH)
	var warmed_backup: Dictionary = Lib._warmed.duplicate()
	var pre := Pre.new()
	add_child(pre)
	var seen: Array = []
	var ended: Array = []
	pre.progress.connect(func(done: int, total: int, label: String) -> void: seen.append([done, total, label]))
	pre.finished.connect(func() -> void: ended.append(true))
	pre._mode = Pre.Mode.FOLLOW
	pre._start_msec = Time.get_ticks_msec()
	pre._plan = {"work": items, "marker": Pre.marker_values(items)}
	FileAccess.open(wd.path_join("worker_alive"), FileAccess.WRITE).close()
	pre._process_follow()
	check(case_name, "adopting the plan reports 0 of the list", [[0, 3, ""]], seen)
	FileAccess.open(paths[1] + ".done", FileAccess.WRITE).close()
	pre._follow_poll = 0
	pre._process_follow()
	check(case_name, "a done-file advances progress and names its item", [1, 3, Pre.item_label(items[1])], seen[-1])
	check_true(case_name, "the bake is still running with items left", ended.is_empty())
	FileAccess.open(paths[0] + ".done", FileAccess.WRITE).close()
	FileAccess.open(paths[2] + ".done", FileAccess.WRITE).close()
	pre._follow_poll = 0
	pre._process_follow()
	check(case_name, "the last done-files complete the list", [3, 3, ""], seen[-1])
	check_true(case_name, "finished fires once every item is done", ended.size() == 1)
	check_true(case_name, "a completed bake writes the marker for its list", Pre.marker_fresh(items))
	pre.queue_free()

	Lib._warmed = warmed_backup
	if marker_backup.is_empty():
		DirAccess.remove_absolute(Pre.MARKER_PATH)
	else:
		FileAccess.open(Pre.MARKER_PATH, FileAccess.WRITE).store_buffer(marker_backup)
	Pre.clear_worker_dir()
	check_true(case_name, "clear_worker_dir empties claims and done-files",
			DirAccess.get_files_at(wd).is_empty() and DirAccess.get_directories_at(wd).is_empty())
	if not existed:
		DirAccess.remove_absolute(wd)


func _overlay() -> void:
	var case_name := "precompile_overlay"
	set_setting("lit/startup/precompile_title", "Suite Title")
	set_setting("lit/startup/precompile_verbose", true)
	var pre := Pre.new()
	add_child(pre)
	var ov := Overlay.new()
	ov.attach(pre)
	add_child(ov)
	await frames(1)
	var gl := RenderingServer.get_current_rendering_method() == "gl_compatibility"
	check_true(case_name, "takeover overlay builds a progress bar, on GL a notice instead",
			ov.find_children("*", "ProgressBar", true, false).is_empty() == gl)
	check(case_name, "overlay sits on layer 128 (above game HUDs)", 128, ov.layer)
	var titled := false
	var noticed := false
	for lbl in ov.find_children("*", "Label", true, false):
		titled = titled or (lbl as Label).text == "Suite Title"
		noticed = noticed or (lbl as Label).text == Overlay.NOTICE_TEXT
	check_true(case_name, "lit/startup/precompile_title names the overlay", titled)
	pre.progress.emit(3, 10, "shadow_cone")
	if gl:
		check_true(case_name, "GL notice says the compile can take a while", noticed)
		var on_layer := true
		for item in ov.find_children("*", "CanvasItem", true, false):
			on_layer = on_layer and (item as CanvasItem).visibility_layer == Pre.TAKEOVER_LAYER
		check_true(case_name, "GL notice items sit on the takeover layer", on_layer)
	else:
		check_true(case_name, "precompile_verbose on: a detail label exists", ov._detail != null)
		check_approx(case_name, "progress signal drives the bar (3 of 10)", 3.0, float(ov._bar.value), 0.01)
		check(case_name, "progress signal drives the counter", "3/10", ov._count.text)
		check(case_name, "progress label lands in the detail line", "shadow_cone", ov._detail.text)
	pre.finished.emit()
	var waited := 0.0
	while is_instance_valid(ov) and waited < 3.0:
		await get_tree().create_timer(0.05).timeout
		waited += 0.05
	check_true(case_name, "finished fades the overlay out and frees it", not is_instance_valid(ov))
	if is_instance_valid(ov):
		ov.queue_free()
	pre.queue_free()
	set_setting("lit/startup/precompile_verbose", false)
	var pre2 := Pre.new()
	add_child(pre2)
	var ov2 := Overlay.new()
	ov2.attach(pre2)
	add_child(ov2)
	await frames(1)
	check_true(case_name, "precompile_verbose off: no detail label", ov2._detail == null)
	ov2.queue_free()
	pre2.queue_free()
	set_setting("lit/startup/precompile_async", true)
	var pre3 := Pre.new()
	add_child(pre3)
	var ov3 := Overlay.new()
	ov3.force_takeover = true
	ov3.attach(pre3)
	add_child(ov3)
	await frames(1)
	check_true(case_name, "async on but takeover forced (web, phones): the cover builds, not the floating box",
			not (ov3._root is MarginContainer) and ov3._root.get_child(0) is ColorRect)
	ov3.queue_free()
	pre3.queue_free()
	set_setting("lit/startup/precompile_async", false)
	await frames(1)
