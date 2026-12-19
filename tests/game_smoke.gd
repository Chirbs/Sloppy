extends SceneTree


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var packed: PackedScene = load("res://main.tscn")
	var game = packed.instantiate()
	root.add_child(game)
	await process_frame
	assert(game.fruit_slots.size() == 24, "A fresh orchard order should contain 24 items")
	assert(game.camera.current, "The world camera must be active")
	assert(game.player is CharacterBody3D, "A controllable field worker must spawn")
	var field_count: int = game.fruit_slots.size()
	game.player.position = game.fruit_slots[0].position + Vector3(0, 0, 1)
	game._field_action()
	assert(game.basket_count == 1, "E near a crop must put it in the basket")
	assert(
		game.fruit_slots.size() == field_count - 1, "Harvesting must remove the crop from the field"
	)
	game.player.position = Vector3(0, 0, 8)
	game._field_action()
	assert(game.basket_count == 0, "E at the barn must unload the basket")
	game._spawn_batch()
	await process_frame
	var perf_key := InputEventKey.new()
	perf_key.keycode = KEY_F3
	perf_key.pressed = true
	game._unhandled_input(perf_key)
	assert(game.perf_panel.visible, "F3 should open the performance overlay")
	game._unhandled_input(perf_key)
	assert(not game.perf_panel.visible, "F3 should close the performance overlay")
	assert(
		game.ambience.environment.sky.sky_material is PanoramaSkyMaterial,
		"The panorama should be active"
	)
	var view_direction: Vector3 = -game.camera.global_transform.basis.z
	var target_direction: Vector3 = (
		(game.player.global_position + Vector3(0, 0.4, 2) - game.camera.global_position)
		. normalized()
	)
	assert(view_direction.dot(target_direction) > .99, "The camera must face the sorting table")
	for region_order in [1, 31, 61, 91, 121, 151]:
		game.level = region_order
		game._set_region()
		assert(
			game.ambience.environment.sky.sky_material.panorama != null,
			"Every region needs a panorama"
		)
	game.level = 1

	var initial_count: int = game.fruit_slots.size()
	var first_kind: int = game.fruit_slots[0].kind
	game._select_fruit(0)
	game._sort_selected(game.FRUIT_CATEGORY[first_kind])
	assert(
		game.fruit_slots.size() == initial_count - 1,
		"A correctly sorted fruit must leave the table"
	)
	assert(game.sorted_total == 1, "The lifetime sorted count should increase")

	# Exercise the full final delivery, save path, victory state and post-campaign mode.
	game.level = game.CAMPAIGN_ORDERS
	for _item in range(game.fruit_slots.size()):
		var remaining_before: int = game.fruit_slots.size()
		var kind: int = game.fruit_slots[0].kind
		game._select_fruit(0)
		game._sort_selected(game.FRUIT_CATEGORY[kind])
		if game.fruit_slots.size() >= remaining_before and not game.campaign_complete:
			push_error("Sorting did not remove the selected field crop")
			quit(1)
			return
	assert(game.campaign_complete, "The 180th shipment must complete the season")
	assert(game.completion_panel.visible, "The season-complete panel should be visible")
	game._continue_endless()
	assert(
		game.endless_mode and game.level == game.CAMPAIGN_ORDERS + 1,
		"Endless mode should begin after the final season"
	)
	game.coins = 10000
	game._buy_upgrade("automation")
	assert(game.automation_level == 1, "The conveyor upgrade should take effect")
	var starting_capacity: int = game.basket_capacity
	game._buy_upgrade("quality")
	assert(game.basket_capacity == starting_capacity + 4, "Basket upgrades must add four slots")
	game._buy_upgrade("combine")
	assert(game.combine_level == 1, "The combine upgrade should be purchasable")
	game._save()
	print("GAMEPLAY_SMOKE_OK: sorting, campaign, upgrades, persistence")
	quit(0)
