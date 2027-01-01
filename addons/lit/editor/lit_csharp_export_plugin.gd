@tool
extends EditorExportPlugin

var _skip_csharp := false


func _get_name() -> String:
	return "0LitCSharp"


func _export_begin(_features: PackedStringArray, _is_debug: bool, _path: String, _flags: int) -> void:
	_skip_csharp = not _has_solution()


func _export_file(path: String, _type: String, _features: PackedStringArray) -> void:
	if _skip_csharp and path.begins_with("res://addons/lit/csharp/"):
		skip()


func _has_solution() -> bool:
	var folder: String = ProjectSettings.get_setting("dotnet/project/solution_directory", "")
	if not folder.begins_with("res://"):
		folder = "res://".path_join(folder)
	folder = ProjectSettings.globalize_path(folder).simplify_path()
	var project := "%s.csproj" % ProjectSettings.get_setting("dotnet/project/assembly_name", "")
	for file in DirAccess.get_files_at(folder):
		if file.get_extension() in ["sln", "slnx"]:
			var text := FileAccess.get_file_as_string(folder.path_join(file))
			for before in ["\"", "/", "\\"]:
				if text.contains(before + project):
					return true
	return false
