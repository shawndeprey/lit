@tool
@abstract
@icon("res://addons/lit/icons/lit_light_2d.svg")
extends Node2D
class_name LitLight2D

## Base of every Lit light: shared properties, registry wiring and Godot's Light2D
## method names.
##
## Lights draw nothing; the registry packs the `lit_lights` group each frame.[br][br]
##
## `light_mask` is the inherited CanvasItem property (Visibility > Light Mask in the
## inspector): a receiver is lit by this light only if its `receiver_mask` shares a bit
## with it.[br][br]
##
## The set_/get_/is_ methods carry Light2D's names so ported scripts keep working; each
## reads or writes the matching property. set_item_cull_mask() writes `light_mask` and
## set_item_shadow_cull_mask() writes `shadow_mask`.

# Definitions live in LitShaderLibrary.
const BlendMode = LitShaderLibrary.BlendMode
const ShadowAlgorithm = LitShaderLibrary.ShadowAlgorithm

# See LitVersionStamp.
@export_storage var lit_version := ""

@export var enabled: bool = true:
	set(value):
		enabled = value
		LitLightRegistry.light_state_changed(self)
@export var color: Color = Color.WHITE
@export var energy: float = 1.0

@export_group("Shading")
## Height of the light above the surface; drives the normal-mapped shading direction.
## Lower values graze the surface (direction reads strongly), higher values face it
## head-on. Not affected by node scale (as in Godot).
@export var height: float = 16.0:
	set(value):
		if value == height:
			return
		height = value
		_pack_version += 1

@export_group("Shadow")
@export var shadow_enabled: bool = false:
	set(value):
		if value == shadow_enabled:
			return
		shadow_enabled = value
		_pack_version += 1
		LitLightRegistry.light_state_changed(self)
## Occluders cast this light's shadows only if their Occluder Light Mask (tileset
## occlusion layers: Light Mask) shares a bit with this mask.
@export_flags_2d_render var shadow_mask: int = 1:
	set(value):
		if value == shadow_mask:
			return
		shadow_mask = value
		_pack_version += 1
		if value != 1:
			LitLightRegistry.light_masks_seen = true
		LitLightRegistry.light_state_changed(self)
## Occluders in this light's own scene (its owner's subtree) never cast its shadows.
@export var exclude_scene_occluders: bool = false:
	set(value):
		exclude_scene_occluders = value
		if value:
			LitLightRegistry.light_masks_seen = true
		LitLightRegistry.light_state_changed(self)
## How this light marches its shadows; the penumbra shape follows `source_radius`
## (`source_angle` on a directional light). Every Lit receiver in the scene is swapped
## to a shader variant compiled for the algorithms in use automatically (by the
## registry each frame).
@export var shadow_algorithm: ShadowAlgorithm = ShadowAlgorithm.CONE_TRACED:
	set(value):
		if value == shadow_algorithm:
			return
		shadow_algorithm = value
		_pack_version += 1
		notify_property_list_changed()
		LitLightRegistry.light_state_changed(self)
@export var shadow_color: Color = Color.BLACK:
	set(value):
		if value == shadow_color:
			return
		shadow_color = value
		_pack_version += 1
## RAYMARCHED: 0 = very soft, 1 = hard. CONE_TRACED / STOCHASTIC: penumbra contrast -
## 0.5 is physically neutral, lower flattens the gradient, higher sharpens it.
@export_range(0.0, 1.0) var shadow_hardness: float = 0.5:
	set(value):
		if value == shadow_hardness:
			return
		shadow_hardness = value
		_pack_version += 1
## Length of cast shadows as a fraction; each shadow closes there through a natural
## penumbral tip. Point/spot lights: a fraction of the fragment's distance to the light,
## so shadows stretch with an occluder's distance from it, reading like a light hung
## above the ground (values below 0.01 act as 0.01). Directional lights: a fraction of
## `shadow_reach`, so a low sun reads as long evening shadows and a high sun as short
## noon ones (0 = none at all); animate it alongside the node's rotation for day/night
## cycles. 1 = full length (the default).
@export_range(0.0, 1.0, 0.001) var shadow_length: float = 1.0:
	set(value):
		if value == shadow_length:
			return
		shadow_length = value
		_pack_version += 1
## Shadow marches per fragment across the source (STOCHASTIC, a line light's
## CONE_TRACED, and a curved line light on any algorithm): more is smoother and slower.
## Clamped by lit/quality/shadow_samples_max.
@export_range(1, 32) var shadow_samples: int = 8:
	set(value):
		if value == shadow_samples:
			return
		shadow_samples = value
		_pack_version += 1
## STOCHASTIC dither inside each stratum. Samples are fractional sub-cone coverages,
## so any setting is smooth (no binary noise); the default is just enough dither to
## erase the faint per-stratum wedges a very wide/near source can show. 0 = fully
## deterministic, 1 = maximum per-pixel dither (fine grain).
@export_range(0.0, 1.0) var shadow_jitter: float = 0.35:
	set(value):
		if value == shadow_jitter:
			return
		shadow_jitter = value
		_pack_version += 1

@export_group("Advanced")
@export var blend_mode: BlendMode = BlendMode.ADD:
	set(value):
		if value == blend_mode:
			return
		blend_mode = value
		_pack_version += 1
## Lowest z_index this light reaches. A receiver is lit only while its final z_index
## (z_as_relative offsets summed up its parents) lies between Range Z Min and Range Z
## Max. The default spans the whole canvas range (Godot's Light2D defaults to
## -1024..1024). Lit receiver nodes read their z when they enter the tree; after
## changing z_index at runtime call refresh_light_ranges() on the receiver, or
## LitLightRegistry.refresh_light_ranges() on a subtree.
@export_range(-4096, 4096) var range_z_min: int = -4096:
	set(value):
		range_z_min = value
		_update_ranged()
## Highest z_index this light reaches (see Range Z Min).
@export_range(-4096, 4096) var range_z_max: int = 4096:
	set(value):
		range_z_max = value
		_update_ranged()
## Lowest CanvasLayer this light reaches. A receiver is lit only while the index of its
## CanvasLayer (0 on the base canvas) lies between Range Layer Min and Range Layer Max.
## The default spans every layer, which is how Lit has always behaved; 0..0 lights the
## base canvas only, as Godot's Light2D does by default.
@export_range(-4096, 4096) var range_layer_min: int = -4096:
	set(value):
		range_layer_min = value
		_update_ranged()
## Highest CanvasLayer this light reaches (see Range Layer Min).
@export_range(-4096, 4096) var range_layer_max: int = 4096:
	set(value):
		range_layer_max = value
		_update_ranged()
# Narrower than pass-all; the packer reads the ranges only then.
var ranged: bool = false
var range_pack := Vector3.ZERO
# Bumped by every setter of a packed property; the packer reuses _pack_row while
# _pack_seen still matches it.
var _pack_version := 0
var _pack_seen := -1
var _pack_row := PackedFloat32Array()
# What the cached row's cookie texels were packed against (LightPacker._cookie_sig); empty without a cookie.
var _pack_cookie_sig: Array = []
var _mask_node: Node2D = self
var _csharp_host: Node2D:
	set(value):
		_csharp_host = value
		_mask_node = value
		_bind_csharp_host()

func _bind_csharp_host() -> void:
	_csharp_host.script_changed.connect(_on_csharp_host_script_changed, CONNECT_DEFERRED)

func _on_csharp_host_script_changed() -> void:
	if _csharp_host.get("LitNode") != self:
		queue_free()

func _scope_root() -> Node:
	var node: Node = self if _csharp_host == null else _csharp_host
	return node.owner if node.owner != null else node.get_parent()

func _update_ranged() -> void:
	range_pack = LitLightRegistry.LightPackerScript.range_pack(range_z_min, range_z_max,
			range_layer_min, range_layer_max)
	ranged = range_pack.z != 0.0
	_pack_version += 1
	if ranged:
		LitLightRegistry.light_ranges_seen = true

func _enter_tree() -> void:
	add_to_group("lit_lights")
	LitVersionStamp.stamp(self)

func _exit_tree() -> void:
	remove_from_group("lit_lights")

func _notification(what: int) -> void:
	if what == NOTIFICATION_VISIBILITY_CHANGED:
		LitLightRegistry.light_state_changed(self)

# Godot runs only the most-derived _validate_property(), so subclasses supply their
# source property through _shadow_source_property() rather than overriding this.
func _validate_property(property: Dictionary) -> void:
	LitShaderLibrary.validate_light_property(property, shadow_algorithm, _shadow_source_property())

# The property sizing the shadow source, hidden under RAYMARCHED.
@abstract func _shadow_source_property() -> StringName

# Light2D method names.
func set_enabled(value: bool) -> void:
	enabled = value

func is_enabled() -> bool:
	return enabled

func set_color(value: Color) -> void:
	color = value

func get_color() -> Color:
	return color

func set_energy(value: float) -> void:
	energy = value

func get_energy() -> float:
	return energy

func set_height(value: float) -> void:
	height = value

func get_height() -> float:
	return height

func set_blend_mode(value: BlendMode) -> void:
	blend_mode = value

func get_blend_mode() -> BlendMode:
	return blend_mode

func set_shadow_enabled(value: bool) -> void:
	shadow_enabled = value

func is_shadow_enabled() -> bool:
	return shadow_enabled

func set_shadow_color(value: Color) -> void:
	shadow_color = value

func get_shadow_color() -> Color:
	return shadow_color

func set_item_cull_mask(value: int) -> void:
	_mask_node.light_mask = value

func get_item_cull_mask() -> int:
	return _mask_node.light_mask

func set_item_shadow_cull_mask(value: int) -> void:
	shadow_mask = value

func get_item_shadow_cull_mask() -> int:
	return shadow_mask

func set_z_range_min(value: int) -> void:
	range_z_min = value

func get_z_range_min() -> int:
	return range_z_min

func set_z_range_max(value: int) -> void:
	range_z_max = value

func get_z_range_max() -> int:
	return range_z_max

func set_layer_range_min(value: int) -> void:
	range_layer_min = value

func get_layer_range_min() -> int:
	return range_layer_min

func set_layer_range_max(value: int) -> void:
	range_layer_max = value

func get_layer_range_max() -> int:
	return range_layer_max
