extends "res://addons/lit/editor/lit_update_tool/migrations/migration.gd"


func _init() -> void:
	to_version = "1.1.9"
	target_class = &"LitPointLight2D"
	renames = {&"old_jitter": &"shadow_jitter"}
	removes = [&"old_boost"]


func apply(node: Node, stored: Dictionary, _report: Array) -> bool:
	if not stored.has("old_boost"):
		return false
	node.energy = float(stored["old_boost"]) * 2.0
	return true
