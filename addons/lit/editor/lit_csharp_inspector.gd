@tool
extends EditorInspectorPlugin


static func light_of(object: Object) -> LitLight2D:
	if object is LitLight2D:
		return object
	var light: Variant = object.get("LitNode")
	return light if light is LitLight2D and light._csharp_host == object else null


func _can_handle(object: Object) -> bool:
	return not object is LitLight2D and light_of(object) != null


func _parse_end(object: Object) -> void:
	_link_tooltips.call_deferred(object.get_instance_id())


func _link_tooltips(id: int) -> void:
	var host := instance_from_id(id)
	if host == null:
		return
	var light := light_of(host)
	if light == null:
		return
	var tooltips := {}
	var type := ""
	for p in light.get_script().get_script_property_list():
		if p.usage & PROPERTY_USAGE_CATEGORY:
			type = load(p.hint_string).get_global_name()
		elif p.usage & PROPERTY_USAGE_STORAGE:
			tooltips[p.name.to_pascal_case()] = "property|%s|%s" % [type, p.name]
	for editor: EditorProperty in EditorInterface.get_inspector().find_children("*", "EditorProperty", true, false):
		if editor.get_edited_object() == host and tooltips.has(editor.get_edited_property()):
			editor.tooltip_text = tooltips[editor.get_edited_property()]
