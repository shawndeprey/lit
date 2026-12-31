extends RefCounted

## World-space shadow SDF: a hidden SubViewport shares the scene's World2D, framed over
## the world region that can shadow the view (view rect + hull of visible shadow-casting
## light positions - every march segment lies inside that hull). Godot generates its SDF
## natively there; an encode quad copies it into the viewport's color target as signed
## distance in world px, and receiver marches sample that instead of the screen SDF, so
## shadows are zoom- and pan-invariant.

const WORLD_SDF_SIZE := 2048
const WORLD_SDF_NODE := "LitWorldSdf"
# Also warmed by the shader precompiler (against a matching HDR target).
const ENCODE_SHADER_PATH := "res://addons/lit/shaders/sdf/lit_world_sdf_encode.gdshader"
# Frames of unconditional rendering after (re)creation; a lone UPDATE_ONCE on a fresh
# viewport races pipeline readiness and bakes a black SDF.
const WORLD_SDF_WARMUP := 30

var _wsdf_vp: SubViewport
var _wsdf_mat: ShaderMaterial
var _wsdf_xform := Transform2D()
var _wsdf_mult := 1.0
var _wsdf_texel := 0.0
var _wsdf_origin_w := Vector2.ZERO
var _wsdf_warmup := WORLD_SDF_WARMUP
var _wsdf_basis_last := Vector4.INF
var _wsdf_origin_last := Vector2.INF
var _wsdf_tex_published := false
var _wsdf_occ: Array = []        # [node, xform, visible, is_occluder, res, sdf_col, poly hash]
var _wsdf_occ_dirty := true
var _wsdf_layer_changed := false
# Facade fan-out for tilemap changed signals; every layer in the tree is connected here.
var _on_changed := Callable()
var _wsdf_occ_root: Node = null
# The R16F pack needs classes Godot 4.8 leaves out of its web builds, where naming one is a
# parse error, so its script is loaded only when there is a RenderingDevice API to call.
const WORLD_SDF_PACK_PATH := "res://addons/lit/runtime/registry/world_sdf_pack.gd"
var _wsdf_pack: RefCounted = null
var _wsdf_pack_missing := false
var _wsdf_pack_age := 0
var _wsdf_rd_init: int:          # 0 untried, 1 pending, 2 ready, -1 unavailable
	get:
		if _wsdf_pack != null:
			return _wsdf_pack.state
		return -1 if _wsdf_pack_missing else 0


func set_fan_out(cb: Callable) -> void:
	_on_changed = cb


func mark_content_dirty() -> void:
	_wsdf_occ_dirty = true


## Re-render once; the cached list stays valid.
func mark_layer_changed() -> void:
	_wsdf_layer_changed = true


## Create (or re-find after a script reload) the world-SDF SubViewport under `host`.
func _ensure_world_sdf(host: Node, viewport: Viewport) -> bool:
	if _wsdf_vp != null and is_instance_valid(_wsdf_vp):
		return true
	var found := host.get_node_or_null(WORLD_SDF_NODE) as SubViewport
	if found != null:
		_wsdf_vp = found
		_wsdf_mat = found.get_child(0).get_child(0).material as ShaderMaterial
		_wsdf_warmup = WORLD_SDF_WARMUP
		_wsdf_tex_published = false
		return true
	var vp := SubViewport.new()
	vp.name = WORLD_SDF_NODE
	vp.size = Vector2i(WORLD_SDF_SIZE, WORLD_SDF_SIZE)
	vp.world_2d = viewport.world_2d
	vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	vp.use_hdr_2d = true
	vp.disable_3d = true
	# Occluders still rasterize into the SDF under a restrictive cull mask, so the
	# viewport draws nothing but the encode quad.
	vp.canvas_cull_mask = 1 << 19
	var layer := CanvasLayer.new()
	var rect := ColorRect.new()
	rect.size = Vector2(WORLD_SDF_SIZE, WORLD_SDF_SIZE)
	rect.visibility_layer = 1 << 19
	var mat := ShaderMaterial.new()
	mat.shader = load(ENCODE_SHADER_PATH)
	rect.material = mat
	layer.add_child(rect)
	vp.add_child(layer)
	host.add_child(vp)
	RenderingServer.viewport_set_sdf_oversize_and_scale(vp.get_viewport_rid(),
			RenderingServer.VIEWPORT_SDF_OVERSIZE_100_PERCENT,
			RenderingServer.VIEWPORT_SDF_SCALE_100_PERCENT)
	_wsdf_vp = vp
	_wsdf_mat = mat
	_wsdf_warmup = WORLD_SDF_WARMUP
	_wsdf_tex_published = false
	return true

## Frame the world-SDF viewport over everything that can shadow the view this frame
## (view rect + shadow-casting light positions; directionals extend the rect one view
## diagonal toward the light) and publish the sampling globals. The viewport re-renders
## only when its content or framing changed: on the world-anchored grid an unchanged
## framing re-renders to identical texels, so skipping those renders is invisible.
func update(host: Node, viewport: Viewport, visible: Array, kinds: PackedByteArray,
		canvas_xform: Transform2D, world_rect: Rect2, occ_root: Node) -> void:
	if not _ensure_world_sdf(host, viewport):
		return
	var dirty := false
	if _wsdf_vp.world_2d != viewport.world_2d:
		_wsdf_vp.world_2d = viewport.world_2d
		dirty = true

	var rect := world_rect
	var diag := world_rect.size.length()
	for i in visible.size():
		var light = visible[i]
		if not light.shadow_enabled:
			continue
		var kind := kinds[i]
		if kind == 1:
			# Extend by the light's effective world-px shadow cap, so the window always
			# contains its marches at any zoom (a view-derived extension would shrink
			# the world coverage when zoomed in, truncating shadows on screen).
			var reach: float = maxf(light.shadow_reach, 0.0) \
					* clampf(light.shadow_length, 0.0, 1.0)
			var toward := -Vector2.from_angle(light.global_rotation) * reach
			rect = rect.expand(world_rect.position + toward).expand(world_rect.end + toward)
		elif kind >= 3:
			if kind == 4:
				rect = rect.merge(light.path_rect_in(light.global_transform))
				continue
			var half: Vector2 = light.global_transform.basis_xform(Vector2(light.length * 0.5, 0.0))
			rect = rect.expand(light.global_position - half).expand(light.global_position + half)
		else:
			rect = rect.expand(light.global_position)
	rect = rect.grow(8.0)

	# Texel from the view, not the hull: sized to cover the worst-case directional hull
	# at any angle plus slack, so hull motion neither rescales the grid nor slides the
	# window every frame. The pow2 multiplier covers hulls stretched further by distant
	# lights, with hysteresis against flip-flop.
	var floor_texel := ((maxf(world_rect.size.x, world_rect.size.y) + diag) * 1.06 + 32.0) \
			/ float(WORLD_SDF_SIZE)
	var needed := maxf(rect.size.x, rect.size.y)
	var cap := float(WORLD_SDF_SIZE - 8)
	while needed > floor_texel * _wsdf_mult * cap:
		_wsdf_mult *= 2.0
	while _wsdf_mult > 1.0 and needed < floor_texel * _wsdf_mult * cap * 0.45:
		_wsdf_mult *= 0.5
	var texel := floor_texel * _wsdf_mult

	# Reframe only when the texel changed (zoom, escalation) or the hull escaped the
	# framed window. The world-anchored origin snaps to texel multiples, so the window
	# slides in whole texels and a reframe never re-discretizes an outline.
	var cov := texel * float(WORLD_SDF_SIZE)
	var framed := Rect2(_wsdf_origin_w, Vector2(cov, cov))
	if not is_equal_approx(texel, _wsdf_texel) or not framed.grow(-4.0 * texel).encloses(rect):
		_wsdf_texel = texel
		_wsdf_origin_w = ((rect.get_center() - Vector2(cov, cov) * 0.5) / texel).floor() * texel
		dirty = true

	var s := 1.0 / texel
	var xf := Transform2D(Vector2(s, 0.0), Vector2(0.0, s), -_wsdf_origin_w * s)
	if xf != _wsdf_xform:
		_wsdf_vp.canvas_transform = xf
		_wsdf_mat.set_shader_parameter("screen_to_world", texel)
		_wsdf_xform = xf

	if _poll_wsdf_content(occ_root):
		dirty = true

	if _wsdf_warmup > 0:
		_wsdf_warmup -= 1
		if _wsdf_vp.render_target_update_mode != SubViewport.UPDATE_ALWAYS:
			_wsdf_vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	elif dirty:
		_wsdf_vp.render_target_update_mode = SubViewport.UPDATE_ONCE
	elif _wsdf_vp.render_target_update_mode != SubViewport.UPDATE_DISABLED:
		# The scene-side property lags the server's ONCE -> DISABLED flip; re-park both.
		_wsdf_vp.render_target_update_mode = SubViewport.UPDATE_DISABLED

	# Fold screen px -> world -> world-SDF UV into one affine map for the shader;
	# publishes are gated on change.
	var to_uv := Transform2D(
			Vector2(s / float(WORLD_SDF_SIZE), 0.0),
			Vector2(0.0, s / float(WORLD_SDF_SIZE)),
			-_wsdf_origin_w * s / float(WORLD_SDF_SIZE))
	var m := to_uv * canvas_xform.affine_inverse()
	var basis := Vector4(m.x.x, m.x.y, m.y.x, m.y.y)
	if basis != _wsdf_basis_last:
		_wsdf_basis_last = basis
		RenderingServer.global_shader_parameter_set("lit_wsdf_basis", basis)
	if m.origin != _wsdf_origin_last:
		_wsdf_origin_last = m.origin
		RenderingServer.global_shader_parameter_set("lit_wsdf_origin", m.origin)
	# Source binding: the raw RT while content settles (fresh same-frame for movers);
	# two clean frames later, a packed R16F copy of it - same f16 values, a quarter of
	# the per-sample bandwidth. Without a RenderingDevice the raw RT stays bound.
	if _wsdf_rd_init == 0:
		_wsdf_rd_setup()
	elif _wsdf_rd_init == 2 and _wsdf_pack.texture == null:
		_wsdf_pack.make_texture(_wsdf_vp)
		if not _wsdf_vp.tree_exiting.is_connected(_wsdf_rd_free):
			_wsdf_vp.tree_exiting.connect(_wsdf_rd_free)
	if _wsdf_warmup > 0 or dirty or _wsdf_rd_init != 2 or _wsdf_pack.texture == null:
		_wsdf_pack_age = 0
		if not _wsdf_tex_published:
			_wsdf_tex_published = true
			RenderingServer.global_shader_parameter_set("lit_world_sdf", _wsdf_vp.get_texture())
	else:
		_wsdf_pack_age = mini(_wsdf_pack_age + 1, 3)
		if _wsdf_pack_age == 1:
			RenderingServer.call_on_render_thread(_wsdf_pack.copy)
		elif _wsdf_pack_age == 2 and _wsdf_tex_published:
			_wsdf_tex_published = false
			RenderingServer.global_shader_parameter_set("lit_world_sdf", _wsdf_pack.texture)

## Start (or recover after a script reload) the R16F pack where the renderer supports it.
func _wsdf_rd_setup() -> void:
	if not RenderingServer.has_method("get_rendering_device") \
			or RenderingServer.call("get_rendering_device") == null:
		_wsdf_pack_missing = true
		return
	if _wsdf_pack == null:
		_wsdf_pack = load(WORLD_SDF_PACK_PATH).new()
	_wsdf_pack.setup(_wsdf_vp, WORLD_SDF_SIZE)
	if _wsdf_pack.texture != null and not _wsdf_vp.tree_exiting.is_connected(_wsdf_rd_free):
		_wsdf_vp.tree_exiting.connect(_wsdf_rd_free)

## Free the pack's RD resources when their SubViewport leaves the tree (game quit, plugin
## disable) - the moment they can no longer be recovered from its metadata.
func _wsdf_rd_free() -> void:
	if _wsdf_rd_init != 2:
		return
	_wsdf_pack.release(_wsdf_vp)
	_wsdf_tex_published = false

## True when SDF content changed: an occluder or tilemap moved, toggled visibility or
## SDF flags, swapped its polygon resource, a tilemap's TileSet changed, or the cached
## list went stale.
const WSDF_SLOW_POLL := 30
var _wsdf_vis_dirty := true
var _wsdf_slow_age := 0

func _on_wsdf_visibility() -> void:
	_wsdf_vis_dirty = true

func _poll_wsdf_content(root: Node) -> bool:
	var changed := _wsdf_layer_changed
	_wsdf_layer_changed = false
	if _wsdf_occ_dirty or root != _wsdf_occ_root:
		_wsdf_occ_root = root
		_wsdf_occ_dirty = false
		_wsdf_occ.clear()
		if root != null:
			for occ in root.find_children("*", "LightOccluder2D", true, false):
				_wsdf_occ.append([occ, occ.global_transform, occ.is_visible_in_tree(),
						true, occ.occluder, occ.sdf_collision, _wsdf_poly_hash(occ)])
				if not occ.visibility_changed.is_connected(_on_wsdf_visibility):
					occ.visibility_changed.connect(_on_wsdf_visibility)
			for layer in root.find_children("*", "TileMapLayer", true, false):
				if _on_changed.is_valid() and not layer.changed.is_connected(_on_changed):
					layer.changed.connect(_on_changed)
				if not layer.visibility_changed.is_connected(_on_wsdf_visibility):
					layer.visibility_changed.connect(_on_wsdf_visibility)
				_wsdf_occ.append([layer, layer.global_transform, layer.is_visible_in_tree(),
						false, null, false, 0])
		return true
	# is_visible_in_tree() climbs to the root for every occluder: re-read visibility only
	# after a visibility_changed signal (it also fires when an ancestor is hidden or shown),
	# plus a full re-check every WSDF_SLOW_POLL frames as a safety net. Transforms, the
	# occluder resource and sdf_collision (the registry's SDF cull flips it) stay per frame.
	_wsdf_slow_age += 1
	var slow := _wsdf_vis_dirty or _wsdf_slow_age >= WSDF_SLOW_POLL or Engine.is_editor_hint()
	if slow:
		_wsdf_vis_dirty = false
		_wsdf_slow_age = 0
	for entry in _wsdf_occ:
		var node = entry[0]
		if not is_instance_valid(node) or not node.is_inside_tree():
			_wsdf_occ_dirty = true
			return true
		var vis: bool = node.is_visible_in_tree() if slow else entry[2]
		if node.global_transform != entry[1] or vis != entry[2]:
			entry[1] = node.global_transform
			entry[2] = vis
			changed = true
		if entry[3]:
			var h := _wsdf_poly_hash(node)
			if node.occluder != entry[4] or node.sdf_collision != entry[5] or h != entry[6]:
				entry[4] = node.occluder
				entry[5] = node.sdf_collision
				entry[6] = h
				changed = true
	return changed

## Editor-only polygon content probe; point edits keep the same resource instance.
func _wsdf_poly_hash(occ) -> int:
	if not Engine.is_editor_hint() or occ.occluder == null:
		return 0
	return hash(occ.occluder.polygon)
