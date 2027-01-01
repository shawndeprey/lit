@tool
extends EditorExportPlugin

const FOLDERS: Array[String] = ["res://addons/lit/runtime", "res://addons/lit/nodes",
	"res://addons/lit/shaders", "res://addons/lit/luts"]

var _settings: Array[String] = []


func _get_name() -> String:
	return "LitSelectedExport"


func _export_begin(_features: PackedStringArray, _is_debug: bool, _path: String, _flags: int) -> void:
	_clear()
	var preset := get_export_preset()
	if preset == null or preset.get_export_filter() not in [
			EditorExportPreset.EXPORT_SELECTED_SCENES, EditorExportPreset.EXPORT_SELECTED_RESOURCES]:
		return
	for folder in FOLDERS:
		_list_folder(folder)


func _export_file(_path: String, _type: String, _features: PackedStringArray) -> void:
	_clear()


func _export_end() -> void:
	_clear()


func _list_folder(folder: String) -> void:
	for dir in DirAccess.get_directories_at(folder):
		_list_folder(folder.path_join(dir))
	for file in DirAccess.get_files_at(folder):
		if file.get_extension() in ["import", "uid"]:
			continue
		var setting := "autoload/_LitExport%d" % _settings.size()
		ProjectSettings.set_setting(setting, folder.path_join(file))
		_settings.append(setting)


func _clear() -> void:
	for setting in _settings:
		ProjectSettings.set_setting(setting, null)
	_settings.clear()
