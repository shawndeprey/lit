extends SceneTree

const NODES := "res://addons/lit/nodes/"
const LIGHTS: Array[String] = ["lit_light_2d", "lit_positional_light_2d", "lit_point_light_2d",
		"lit_spot_light_2d", "lit_directional_light_2d", "lit_line_light_2d"]
const WRAPPERS: Array[String] = ["lit_sprite_2d", "lit_animated_sprite_2d", "lit_tile_map_layer",
		"lit_canvas_modulate", "lit_post_process"]
const POST_EFFECT := "post/lit_post_effect"
const MANAGER := "res://addons/lit/runtime/lit_manager.gd"

var _names: Array[String] = []
var _light_names: Array[String] = []
var _enums := {}
var _files := {}
var _failed := false


func _init() -> void:
	var out := ""
	var check := false
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("out="):
			out = arg.trim_prefix("out=")
		elif arg == "check":
			check = true
	if out.is_empty():
		_fail("Pass out=<folder>.")
		quit(1)
		return
	var handles: Array[String] = []
	for light in LIGHTS:
		var props := _own_properties(light)
		if props.is_empty():
			continue
		var type := light.trim_suffix("_2d").to_pascal_case()
		_files[type + "Node2D.g.cs"] = _node_source(type, props)
		handles.append(_handle_source(type, props))
	_files["LitLight.g.cs"] = "using Godot;\n\nnamespace Lit;\n\n" + "\n".join(handles)
	_light_names = _names.duplicate()
	var wrappers: Array[String] = []
	for wrapper in WRAPPERS:
		wrappers.append(_wrapper_source(wrapper))
	wrappers.append(_wrapper_source(POST_EFFECT))
	for file in DirAccess.get_files_at(NODES + POST_EFFECT.get_base_dir()):
		var effect := POST_EFFECT.get_base_dir().path_join(file.get_basename())
		if file.get_extension() == "gd" and effect != POST_EFFECT:
			wrappers.append(_wrapper_source(effect))
	_files["LitWrappers.g.cs"] = "using Godot;\n\nnamespace Lit;\n\n" + "\n".join(wrappers)
	_add_manager_enum("LightingModel")
	_files["LitTypes.g.cs"] = _types_source()
	if not _failed:
		_emit(out, check)
	print("GENERATE %s" % ("failed" if _failed else "ok"))
	quit(1 if _failed else 0)


func _fail(message: String) -> void:
	_failed = true
	printerr("GENERATE ", message)


func _emit(out: String, check: bool) -> void:
	for file in DirAccess.get_files_at(out):
		if file.ends_with(".g.cs") and not _files.has(file):
			_fail("%s is no longer generated; delete it." % file)
	for file: String in _files:
		var path := out.path_join(file)
		var old := FileAccess.get_file_as_string(path) if FileAccess.file_exists(path) else ""
		if old.replace("\r\n", "\n") == _files[file]:
			continue
		if check:
			_fail("%s is out of date." % file)
			continue
		var f := FileAccess.open(path, FileAccess.WRITE)
		if f == null:
			_fail("Cannot write %s." % path)
			continue
		f.store_string(_files[file])
		print("GENERATE wrote ", file)


func _own_properties(light: String) -> Array[Dictionary]:
	var script: GDScript = load(NODES + light + ".gd")
	var out: Array[Dictionary] = []
	var own := false
	var group := ""
	for p in script.get_script_property_list():
		if p.usage & PROPERTY_USAGE_CATEGORY:
			own = p.hint_string == script.resource_path
			group = ""
		elif not own:
			continue
		elif p.usage & PROPERTY_USAGE_SUBGROUP:
			_fail("%s: subgroups are not supported." % light)
		elif p.usage & PROPERTY_USAGE_GROUP:
			group = p.name
		elif p.usage & PROPERTY_USAGE_STORAGE and p.usage & PROPERTY_USAGE_EDITOR:
			p.group = group
			p.default = script.get_property_default_value(p.name)
			p.cs = _cs_type(p)
			if p.name not in _names:
				_names.append(p.name)
			out.append(p)
	return out


func _cs_type(p: Dictionary) -> String:
	if p.usage & PROPERTY_USAGE_CLASS_IS_ENUM:
		var type: String = p.class_name.get_slice(".", p.class_name.get_slice_count(".") - 1)
		if _enums.get(type, p.hint_string) != p.hint_string:
			_fail("Two enums are named %s." % type)
		_enums[type] = p.hint_string
		return type
	match p.type:
		TYPE_BOOL: return "bool"
		TYPE_INT: return "int"
		TYPE_FLOAT: return "float"
		TYPE_VECTOR2: return "Vector2"
		TYPE_COLOR: return "Color"
		TYPE_OBJECT: return p.class_name
	_fail("%s: no C# type for %s." % [p.name, type_string(p.type)])
	return "Variant"


func _enum_members(hint: String) -> Array[PackedStringArray]:
	var out: Array[PackedStringArray] = []
	for item in hint.split(","):
		out.append(PackedStringArray([item.get_slice(":", 0).to_pascal_case(), item.get_slice(":", 1)]))
	return out


func _literal(p: Dictionary) -> String:
	if p.usage & PROPERTY_USAGE_CLASS_IS_ENUM:
		for member in _enum_members(p.hint_string):
			if member[1].to_int() == p.default:
				return "%s.%s" % [p.cs, member[0]]
	match p.type:
		TYPE_BOOL, TYPE_INT: return str(p.default)
		TYPE_FLOAT: return _float(p.default)
		TYPE_VECTOR2: return "new(%s, %s)" % [_float(p.default.x), _float(p.default.y)]
		TYPE_COLOR: return "new(%s, %s, %s, %s)" % [_float(p.default.r), _float(p.default.g),
				_float(p.default.b), _float(p.default.a)]
	if p.default != null:
		_fail("%s: unsupported default." % p.name)
	return "null"


func _float(value: float) -> String:
	return String.num(value) + ("f" if "." in String.num(value) else ".0f")


func _export(p: Dictionary) -> String:
	if p.hint == PROPERTY_HINT_RANGE:
		return "[Export(PropertyHint.Range, \"%s\")]" % p.hint_string
	if p.hint == PROPERTY_HINT_LAYERS_2D_RENDER:
		return "[Export(PropertyHint.Layers2DRender)]"
	if p.hint not in [PROPERTY_HINT_NONE, PROPERTY_HINT_ENUM, PROPERTY_HINT_RESOURCE_TYPE]:
		_fail("%s: unsupported hint %d." % [p.name, p.hint])
	return "[Export]"


func _read(p: Dictionary) -> String:
	var get_call := "LitNode.Get(LitNames.%s)" % p.name.to_pascal_case()
	if p.usage & PROPERTY_USAGE_CLASS_IS_ENUM:
		return "(%s)%s.AsInt32()" % [p.cs, get_call]
	match p.type:
		TYPE_BOOL: return get_call + ".AsBool()"
		TYPE_INT: return get_call + ".AsInt32()"
		TYPE_FLOAT: return get_call + ".AsSingle()"
		TYPE_VECTOR2: return get_call + ".AsVector2()"
		TYPE_COLOR: return get_call + ".AsColor()"
	return "%s.As<%s>()" % [get_call, p.cs]


func _write(p: Dictionary) -> String:
	var value := "(int)value" if p.usage & PROPERTY_USAGE_CLASS_IS_ENUM else "value"
	return "LitNode.Set(LitNames.%s, %s);" % [p.name.to_pascal_case(), value]


func _node_source(type: String, props: Array[Dictionary]) -> String:
	var blocks: Array[String] = []
	var group := ""
	for p in props:
		var field: String = "_" + p.name.to_camel_case()
		var lines: Array[String] = []
		if p.group != group:
			group = p.group
			lines.append("[ExportGroup(\"%s\")]" % group)
		lines.append_array([_export(p), "public %s %s" % [p.cs, p.name.to_pascal_case()], "{",
				"    get { %s = %s; return %s; }" % [field, _read(p), field], "    set => %s" % _write(p), "}",
				"private %s %s = %s;" % [p.cs, field, _literal(p)]])
		blocks.append("    " + "\n    ".join(lines) + "\n")
	return "using Godot;\n\nnamespace Lit;\n\npublic partial class %sNode2D\n{\n%s}\n" \
			% [type, "\n".join(blocks)]


func _handle_source(type: String, props: Array[Dictionary]) -> String:
	return "public partial class %s\n{\n%s}\n" % [type, "\n".join(_accessors(props))]


func _wrapper_source(node: String) -> String:
	var script: GDScript = load(NODES + node + ".gd")
	var type := node.get_file().trim_suffix("_2d").to_pascal_case()
	var base := script.get_base_script()
	if base != null and base.resource_path != NODES + POST_EFFECT + ".gd":
		_fail("%s: unsupported base script." % node)
	var open := node == POST_EFFECT
	var head: Array[String] = ["private const string ScriptPath = \"%s\";\n" % script.resource_path,
			"private %s(Node node) : base(node, ScriptPath) { }\n" % type]
	if open:
		head.append("private protected %s(Node node, string scriptPath) : base(node, scriptPath) { }\n" % type)
	head.append("public static %s%s From(Node node) => new(node);\n" % ["" if base == null else "new ", type])
	if not open:
		head.append("public static %s Create() => new(New(ScriptPath));\n" % type)
	var blocks: Array[String] = []
	for line in head:
		blocks.append("    " + line)
	blocks.append_array(_accessors(_own_properties(node)))
	return "public %spartial class %s : %s\n{\n%s}\n" % ["" if open else "sealed ", type,
			"LitHandle<%s>" % script.get_instance_base_type() if base == null else "LitPostEffect",
			"\n".join(blocks)]


func _add_manager_enum(type: String) -> void:
	var values: Dictionary = load(MANAGER).get_script_constant_map()[type]
	var members: Array[String] = []
	for member: String in values:
		members.append("%s:%d" % [member, values[member]])
	_enums[type] = ",".join(members)


func _accessors(props: Array[Dictionary]) -> Array[String]:
	var blocks: Array[String] = []
	for p in props:
		blocks.append("    public %s %s\n    {\n        get => %s;\n        set => %s\n    }\n"
				% [p.cs, p.name.to_pascal_case(), _read(p), _write(p)])
	return blocks


func _types_source() -> String:
	var out := "using System.Collections.Generic;\nusing Godot;\n\nnamespace Lit;\n"
	for type: String in _enums:
		var members: Array[String] = []
		for member in _enum_members(_enums[type]):
			members.append("%s = %s" % [member[0], member[1]])
		out += "\npublic enum %s { %s }\n" % [type, ", ".join(members)]
	out += "\ninternal static class LitNames\n{\n"
	for n in _names:
		out += "    public static readonly StringName %s = \"%s\";\n" % [n.to_pascal_case(), n]
	out += "\n    public static readonly Dictionary<string, StringName> ByProperty = new()\n    {\n"
	for n in _light_names:
		out += "        [\"%s\"] = %s,\n" % [n.to_pascal_case(), n.to_pascal_case()]
	return out + "    };\n}\n"
