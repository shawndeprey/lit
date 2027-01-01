@tool
extends RefCounted

## The scan behind "Generate Lit Precompile Config" (Project > Tools): finds every
## actual Lit use in the project's saved scenes and writes res://lit_precompile.cfg,
## which the precompiler then runs verbatim instead of its default build (delete the
## file to restore that). Scenes are read through SceneState
## (never instanced), so no scene code runs. Lit usage created purely from code is
## invisible here; dev builds warn when a variant compiles outside the configured
## list, which is the cue to regenerate or hand-extend the file. The y-sort tier
## follows lit/render/y_sorting when the list is built, whatever the file says.

const LitShaderPrecompilerScript := preload("res://addons/lit/runtime/lit_shader_precompiler.gd")
const WorldSdfScript := preload("res://addons/lit/runtime/registry/world_sdf.gd")

const LIGHT_SCRIPTS := {
	"res://addons/lit/nodes/lit_point_light_2d.gd": true,
	"res://addons/lit/nodes/lit_spot_light_2d.gd": true,
	"res://addons/lit/nodes/lit_line_light_2d.gd": true,
	"res://addons/lit/nodes/lit_directional_light_2d.gd": true,
}
const CSHARP_LIGHT_SCRIPTS := {
	"res://addons/lit/csharp/LitPointLightNode2D.cs": "res://addons/lit/nodes/lit_point_light_2d.gd",
	"res://addons/lit/csharp/LitSpotLightNode2D.cs": "res://addons/lit/nodes/lit_spot_light_2d.gd",
	"res://addons/lit/csharp/LitLineLightNode2D.cs": "res://addons/lit/nodes/lit_line_light_2d.gd",
	"res://addons/lit/csharp/LitDirectionalLightNode2D.cs": "res://addons/lit/nodes/lit_directional_light_2d.gd",
}
const CSHARP_LIGHT_PROPERTIES := {
	"ShadowAlgorithm": "shadow_algorithm",
	"ShadowMask": "shadow_mask",
	"ExcludeSceneOccluders": "exclude_scene_occluders",
}
const RECEIVER_SCRIPTS := {
	"res://addons/lit/nodes/lit_sprite_2d.gd": true,
	"res://addons/lit/nodes/lit_animated_sprite_2d.gd": true,
	"res://addons/lit/nodes/lit_tile_map_layer.gd": true,
}

## Every variant axis this scan knows how to detect. The test suite checks it against
## LitShaderLibrary.AXES, so a new axis fails there until the scan below handles it.
const SCANNED_AXES := LitShaderLibrary.F_SELF_EXCL | LitShaderLibrary.F_YSORT 		| LitShaderLibrary.F_CONE | LitShaderLibrary.F_STOCH | LitShaderLibrary.F_GX 		| LitShaderLibrary.F_MASKS | LitShaderLibrary.F_RX | LitShaderLibrary.F_RAMP 		| LitShaderLibrary.F_LINE


## Scan (unless a finished scan is passed in), write the settings, and return a
## summary: {scenes, variants: PackedStringArray, shaders: Array, full: int}.
static func generate(found: Dictionary = {}) -> Dictionary:
	if found.is_empty():
		found = scan()
	var names := PackedStringArray()
	for f in found.flags:
		names.append(LitShaderLibrary.variant_name(f))
	var cfg := ConfigFile.new()
	cfg.set_value("lit", "variants", names)
	cfg.set_value("lit", "shaders", PackedStringArray(found.shaders))
	var err := cfg.save(LitShaderPrecompilerScript.CONFIG_PATH)
	if err != OK:
		push_warning("Lit: could not write '%s' (error %d)" % [LitShaderPrecompilerScript.CONFIG_PATH, err])
	elif Engine.is_editor_hint():
		# The write bypasses the editor's filesystem tracking: rescan so the file
		# shows up in the FileSystem dock, and refresh any open tab showing it
		# (respects the user's auto-reload setting; untouched files are no-ops).
		EditorInterface.get_resource_filesystem().scan()
		EditorInterface.get_script_editor().reload_open_files()
	return {
		"scenes": found.scenes,
		"variants": names,
		"shaders": found.shaders,
		"full": LitShaderLibrary.all_variant_flags().size(),
		"saved": err == OK,
	}

## What a config's work list leaves out of a scan, as {variants: names, shaders:
## paths}; both empty when the config falls back to the full build.
static func config_gaps(found: Dictionary, cfg: ConfigFile) -> Dictionary:
	var gaps := {"variants": PackedStringArray(), "shaders": PackedStringArray()}
	var listed: Variant = LitShaderPrecompilerScript.parse_config(cfg)
	if listed == null:
		return gaps
	for f in found.flags:
		if not listed.has(f):
			gaps.variants.append(LitShaderLibrary.variant_name(f))
	for path in found.shaders:
		if not listed.has(path):
			gaps.shaders.append(path)
	return gaps

## The saved scenes' Lit use without writing anything:
## {scenes: int, flags: sorted variant flags, shaders: static shader paths}.
static func scan() -> Dictionary:
	var acc := scan_begin()
	for scene_path in acc.scene_paths:
		scan_scene(acc, scene_path)
	return scan_finish(acc)

## The scan in steps, so a caller can report progress between scenes: scan_begin,
## then scan_scene for each of acc.scene_paths, then scan_finish for the result.
static func scan_begin() -> Dictionary:
	var scenes: Array[String] = []
	LitShaderPrecompilerScript._collect_scenes("res://", scenes)
	return {"scene_paths": scenes, "tiers": {}, "receivers": false, "rx": false, "cone": false,
			"stoch": false, "lines": false, "masks": false, "ramp": false}

static func scan_scene(acc: Dictionary, scene_path: String) -> void:
	var packed := load(scene_path) as PackedScene
	if packed == null:
		push_warning("Lit: precompile scan could not load '%s'; skipped" % scene_path)
		return
	var state := packed.get_state()
	for i in state.get_node_count():
		var props := {}
		for p in state.get_node_property_count(i):
			props[state.get_node_property_name(i, p)] = state.get_node_property_value(i, p)
		var script_path := ""
		var script = props.get("script")
		if script is Script:
			script_path = lit_base_path(script as Script)
		if script == null or LIGHT_SCRIPTS.has(script_path):
			for key in CSHARP_LIGHT_PROPERTIES:
				if typeof(props.get(key)) in [TYPE_BOOL, TYPE_INT]:
					props[CSHARP_LIGHT_PROPERTIES[key]] = props[key]
		if RECEIVER_SCRIPTS.has(script_path):
			acc.receivers = true
		# Properties are checked by name, not just by script: overrides on instanced
		# sub-scene nodes carry the property without the script.
		# A line light lives in the stoch+line variant whatever its algorithm.
		var line := script_path.ends_with("lit_line_light_2d.gd")
		acc.lines = acc.lines or line
		if props.has("shadow_algorithm"):
			var algo := int(props["shadow_algorithm"])
			acc.cone = acc.cone or (algo == LitShaderLibrary.ShadowAlgorithm.CONE_TRACED and not line)
			acc.stoch = acc.stoch or (algo == LitShaderLibrary.ShadowAlgorithm.STOCHASTIC and not line)
		elif LIGHT_SCRIPTS.has(script_path) and not line:
			acc.cone = true  # absent export = the CONE_TRACED default
		if int(props.get("shadow_mask", 1)) != 1 \
				or bool(props.get("exclude_scene_occluders", false)) \
				or int(props.get("occluder_light_mask", 1)) != 1:
			acc.masks = true
		if int(props.get("shadow_ignore_mask", 0)) != 0:
			acc.rx = true
		if float(props.get("shadow_ramp", 0.0)) > 0.0:
			acc.ramp = true
		var ts = props.get("tile_set")
		if ts is TileSet:
			for l in (ts as TileSet).get_occlusion_layers_count():
				if (ts as TileSet).get_occlusion_layer_light_mask(l) != 1:
					acc.masks = true
		var mat = props.get("material")
		if mat is ShaderMaterial:
			var flags := LitShaderLibrary.flags_of((mat as ShaderMaterial).shader)
			if flags >= 0:
				acc.receivers = true
				acc.tiers[flags & LitShaderLibrary.TIER_MASK] = true
				# A bare receiver carries its ramp on the material only.
				var mat_ramp = (mat as ShaderMaterial).get_shader_parameter("shadow_ramp")
				if mat_ramp != null and float(mat_ramp) > 0.0:
					acc.ramp = true

static func scan_finish(acc: Dictionary) -> Dictionary:
	var tiers: Dictionary = acc.tiers
	# Receiver tiers fluctuate at runtime (LitReceiverHelper re-tiers per frame): any
	# receiver can sit on fast or full, and on the y-sort tier while the project
	# setting is on. Authored material tiers are merged on top.
	if acc.receivers:
		tiers[0] = true
		tiers[LitShaderLibrary.F_SELF_EXCL] = true
		if bool(ProjectSettings.get_setting("lit/render/y_sorting", false)):
			tiers[LitShaderLibrary.F_SELF_EXCL | LitShaderLibrary.F_YSORT] = true

	# Every subset of the observed activity axes is runtime-reachable (algorithms and
	# masks toggle with scene state), so the powerset goes in; resolve() prunes.
	var axes: Array[int] = []
	if acc.cone:
		axes.append(LitShaderLibrary.F_CONE)
	if acc.stoch:
		axes.append(LitShaderLibrary.F_STOCH)
	if acc.lines:
		axes.append(LitShaderLibrary.F_LINE)
	if acc.masks:
		axes.append(LitShaderLibrary.F_MASKS)
		axes.append(LitShaderLibrary.F_GX)
	if acc.ramp:
		axes.append(LitShaderLibrary.F_RAMP)
	var node_opts: Array[int] = [0]
	if acc.rx:
		node_opts.append(LitShaderLibrary.F_RX)
	var seen := {}
	for tier in tiers:
		for n in node_opts:
			for combo in 1 << axes.size():
				var act := 0
				for a in axes.size():
					if combo & (1 << a) != 0:
						act |= axes[a]
				seen[LitShaderLibrary.resolve(tier, n, act)] = true
	var flags_list: Array = seen.keys()
	flags_list.sort()

	var statics: Array = []
	for tier in LitShaderLibrary.ENTRY_PATHS:
		if tiers.has(tier):
			statics.append(LitShaderLibrary.ENTRY_PATHS[tier])
	if not flags_list.is_empty():
		statics.append(WorldSdfScript.ENCODE_SHADER_PATH)
	LitShaderPrecompilerScript._post_scan = null
	statics.append_array(LitShaderPrecompilerScript.used_post_shaders())
	return {"scenes": acc.scene_paths.size(), "flags": flags_list, "shaders": statics}

## The Lit node script a script derives from (itself included), else "": a subclass
## scans as its base class.
static func lit_base_path(script: Script) -> String:
	var s := script
	while s != null:
		if LIGHT_SCRIPTS.has(s.resource_path) or RECEIVER_SCRIPTS.has(s.resource_path):
			return s.resource_path
		if CSHARP_LIGHT_SCRIPTS.has(s.resource_path):
			return CSHARP_LIGHT_SCRIPTS[s.resource_path]
		s = s.get_base_script()
	return ""
