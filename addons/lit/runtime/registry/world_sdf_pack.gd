extends RefCounted

## The world SDF's packed R16F copy, made by a compute pass (see world_sdf.gd). Everything
## that names a RenderingDevice class lives here: Godot 4.8's web builds have none of them,
## so world_sdf.gd loads this script only where they exist. Never preload it.

var state := 0                   # 0 untried, 1 pending, 2 ready, -1 unavailable
var texture: Texture2DRD
var _size := 0
var _tex := RID()
var _shader := RID()
var _pipe := RID()
var _sampler := RID()
var _set := RID()


## Create (or recover from viewport metadata after a script reload) the R16F pack
## texture and compute pipeline; RD resource creation runs on the render thread.
func setup(vp: SubViewport, size: int) -> void:
	_size = size
	if vp.has_meta("lit_wsdf_pack"):
		var ids: Array = vp.get_meta("lit_wsdf_pack")
		_tex = ids[0]
		_shader = ids[1]
		_pipe = ids[2]
		_sampler = ids[3]
		_set = ids[4]
		make_texture(vp)
		state = 2
		return
	var sf: RDShaderFile = load("res://addons/lit/shaders/sdf/lit_world_sdf_pack.glsl")
	var spirv: RDShaderSPIRV = sf.get_spirv() if sf != null else null
	if spirv == null or spirv.compile_error_compute != "":
		state = -1
		return
	state = 1
	RenderingServer.call_on_render_thread(_create.bind(spirv, vp.get_texture().get_rid()))


func make_texture(vp: SubViewport) -> void:
	texture = Texture2DRD.new()
	texture.texture_rd_rid = _tex
	if not vp.has_meta("lit_wsdf_pack"):
		vp.set_meta("lit_wsdf_pack", [_tex, _shader, _pipe, _sampler, _set])


## Render thread: copy the viewport's SDF into the pack texture.
func copy() -> void:
	var rd := RenderingServer.get_rendering_device()
	if rd == null or not _pipe.is_valid() or not _set.is_valid():
		return
	var cl := rd.compute_list_begin()
	rd.compute_list_bind_compute_pipeline(cl, _pipe)
	rd.compute_list_bind_uniform_set(cl, _set, 0)
	rd.compute_list_dispatch(cl, _size >> 3, _size >> 3, 1)
	rd.compute_list_end()


## Drop the texture and free the RD resources; setup() may run again afterwards.
func release(vp: SubViewport) -> void:
	state = 0
	if texture != null:
		texture.texture_rd_rid = RID()
	texture = null
	if is_instance_valid(vp) and vp.has_meta("lit_wsdf_pack"):
		vp.remove_meta("lit_wsdf_pack")
	RenderingServer.call_on_render_thread(_free_rids.bind([_set, _pipe, _shader, _sampler, _tex]))
	_set = RID()
	_pipe = RID()
	_shader = RID()
	_sampler = RID()
	_tex = RID()


func _create(spirv: RDShaderSPIRV, vp_tex: RID) -> void:
	var rd := RenderingServer.get_rendering_device()
	_shader = rd.shader_create_from_spirv(spirv)
	if not _shader.is_valid():
		state = -1
		return
	_pipe = rd.compute_pipeline_create(_shader)
	var tf := RDTextureFormat.new()
	tf.format = RenderingDevice.DATA_FORMAT_R16_SFLOAT
	tf.width = _size
	tf.height = _size
	tf.usage_bits = RenderingDevice.TEXTURE_USAGE_STORAGE_BIT \
			| RenderingDevice.TEXTURE_USAGE_SAMPLING_BIT
	_tex = rd.texture_create(tf, RDTextureView.new())
	_sampler = rd.sampler_create(RDSamplerState.new())
	var u0 := RDUniform.new()
	u0.uniform_type = RenderingDevice.UNIFORM_TYPE_SAMPLER_WITH_TEXTURE
	u0.binding = 0
	u0.add_id(_sampler)
	u0.add_id(RenderingServer.texture_get_rd_texture(vp_tex))
	var u1 := RDUniform.new()
	u1.uniform_type = RenderingDevice.UNIFORM_TYPE_IMAGE
	u1.binding = 1
	u1.add_id(_tex)
	_set = rd.uniform_set_create([u0, u1], _shader, 0)
	state = 2


func _free_rids(rids: Array) -> void:
	var rd := RenderingServer.get_rendering_device()
	if rd == null:
		return
	for rid in rids:
		if rid.is_valid():
			rd.free_rid(rid)
