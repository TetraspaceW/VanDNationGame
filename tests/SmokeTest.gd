extends SceneTree

func _initialize():
	run.call_deferred()

func click(position, button = MOUSE_BUTTON_LEFT):
	var motion = InputEventMouseMotion.new()
	motion.position = position
	root.push_input(motion, true)
	await process_frame
	for down in [true, false]:
		var event = InputEventMouseButton.new()
		event.position = position
		event.button_index = button
		event.pressed = down
		root.push_input(event, true)
	await process_frame

func run():
	root.size = Vector2i(940, 656)
	var view = load("res://src/MapView.tscn").instantiate()
	root.add_child(view)
	await process_frame
	await process_frame
	var layers = view.find_children("*", "TileMapLayer", false, false)
	var sidebar = view.find_child("SidePanelText", true, false)
	var scale_label = view.find_child("ScaleText", true, false)
	var button_list = view.find_child("AvailableBuildingsTable", true, false)
	var turn = view.find_child("NextTurnButton", true, false)
	if layers.size() != 3 or layers[0].get_used_cells().size() != 100 or layers[1].get_used_cells().size() != 3:
		return fail("Starting map or settlement missing")
	var scale = scale_label.get_parsed_text()
	if scale.is_empty() or not "TerrestrialPlanet" in sidebar.get_parsed_text():
		return fail("Missing planet information")
	if button_list.get_child_count() == 0 or not button_list.get_child(0).disabled:
		return fail("Buildings should be unaffordable on turn zero")
	for i in 10:
		await click(turn.get_global_rect().get_center())
	if button_list.get_child(0).disabled:
		return fail("Expected to afford a building after ten turns")
	var occupied = layers[1].get_used_cells()[0]
	await click(layers[0].get_global_transform_with_canvas() * layers[0].map_to_local(occupied))
	await click(Vector2(100, 5))
	if scale_label.get_parsed_text() != scale:
		return fail("Clicked through a building or the HUD")
	for cell in layers[0].get_used_cells():
		var source = layers[0].tile_set.get_source(layers[0].get_cell_source_id(cell))
		if source.resource_name != "land" or layers[1].get_cell_source_id(cell) >= 0:
			continue
		var pos = layers[0].get_global_transform_with_canvas() * layers[0].map_to_local(cell)
		await click(pos)
		if scale_label.get_parsed_text() == scale or not layers[1].get_used_cells().is_empty():
			return fail("Could not zoom into a free site")
		await click(pos, MOUSE_BUTTON_RIGHT)
		if scale_label.get_parsed_text() != scale or layers[1].get_used_cells().size() != 3:
			return fail("Could not return to the original settlement")
		var build = button_list.get_child(0)
		await click(build.get_global_rect().get_center())
		if not build.button_pressed:
			return fail("Could not select a building")
		await click(pos)
		if layers[1].get_cell_source_id(cell) < 0 or not button_list.get_child(0).disabled:
			return fail("Could not buy a building at the selected site")
		break
	if layers[1].get_used_cells().size() != 4:
		return fail("No free land to expand the settlement")
	for i in 22:
		var previous = scale_label.get_parsed_text()
		await click(Vector2(320, 320), MOUSE_BUTTON_RIGHT)
		if previous == scale_label.get_parsed_text() or layers[0].get_used_cells().size() != 100:
			return fail("Lost terrain while zooming out")
	print("Godot smoke test passed.")
	quit()

func fail(message):
	push_error(message)
	quit(1)
