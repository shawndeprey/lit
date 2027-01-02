extends Node

var folder := ""


func frames(count: int) -> void:
	for i in count:
		await get_tree().process_frame


func point_at(spot: Vector2) -> void:
	get_viewport().warp_mouse(get_viewport().get_visible_rect().size * spot)


func shot(name: String) -> void:
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png(folder.path_join(name + ".png"))
	print("SHOT ", name)


func _input(event: InputEvent) -> void:
	if event is InputEventMouseButton or event is InputEventKey:
		get_viewport().set_input_as_handled()


func _ready() -> void:
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("shots="):
			folder = arg.trim_prefix("shots=")
		elif arg.begins_with("compare="):
			compare(arg.trim_prefix("compare=").split("|"))
			return
	await frames(5)
	var harness: Node = load("res://Test/integration_test_harness/integration_test_harness.tscn").instantiate()
	get_tree().root.add_child(harness)
	get_tree().root.move_child(self, -1)
	var back: Button = harness.get_node("BackLayer/Back")
	harness.get_node("BackLayer/Stats").hide()
	for frame in 40:
		point_at(Vector2(0.9, 0.9))
		await frames(1)
	await shot("menu")
	var total := harness.find_child("Grid", true, false).get_child_count()
	for i in total:
		var tile: Button = harness.find_child("Grid", true, false).get_child(i)
		var title: String = tile.get_node("Name").text
		seed(1)
		tile.pressed.emit()
		for frame in 30:
			point_at(Vector2(0.45, 0.4))
			await frames(1)
		await shot("scene " + title)
		back.pressed.emit()
		await frames(5)
	get_tree().quit()


func compare(folders: PackedStringArray) -> void:
	for file in DirAccess.get_files_at(folders[0]):
		var a := Image.load_from_file(folders[0].path_join(file))
		var b := Image.load_from_file(folders[1].path_join(file))
		if b == null or a.get_size() != b.get_size():
			print("DIFF %s|255|255" % file.get_basename())
			continue
		a.convert(Image.FORMAT_RGB8)
		b.convert(Image.FORMAT_RGB8)
		var metrics := a.compute_image_metrics(b, false)
		print("DIFF %s|%f|%f" % [file.get_basename(), metrics.max, metrics.mean])
	get_tree().quit()
