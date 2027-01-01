extends SceneTree


func _initialize() -> void:
	run.call_deferred()


func run() -> void:
	var host := Node2D.new()
	host.set_script(load("res://addons/lit/csharp/LitPointLightNode2D.cs"))
	root.add_child(host)
	await process_frame
	var packed := PackedScene.new()
	packed.pack(host)
	var state := packed.get_state()
	var saved := ""
	for i in state.get_node_property_count(0):
		if state.get_node_property_name(0, i) == &"lit_version":
			saved = state.get_node_property_value(0, i)
	var hidden := false
	for p in host.get_property_list():
		if p.name == "lit_version":
			hidden = p.usage & PROPERTY_USAGE_STORAGE and not p.usage & PROPERTY_USAGE_EDITOR
	var ok := saved == LitShaderLibrary._get_version() and hidden
	print("%s a C# light saves its Lit version out of sight: saved=%s hidden=%s" % ["PASS" if ok else "FAIL", saved, hidden])
	host.free()
	quit(0 if ok else 1)
