extends Node3D

# Orchard Shift — low-cost 3D sorting game. All geometry is built from primitive meshes.
const FRUIT_NAMES = [
	"Яблоко",
	"Груша",
	"Персик",
	"Лимон",
	"Апельсин",
	"Манго",
	"Авокадо",
	"Лайм",
	"Слива",
	"Виноград",
	"Клубника",
	"Черника"
]
const CATEGORIES = ["Красные", "Жёлтые", "Оранжевые", "Зелёные"]
const CATEGORY_COLOR = [Color("#b84739"), Color("#e2b743"), Color("#e47738"), Color("#608956")]
const FRUIT_CATEGORY = [0, 3, 0, 1, 2, 1, 3, 3, 0, 2, 0, 0]
const FRUIT_TINT = [
	Color("#bd4437"),
	Color("#9cad4b"),
	Color("#e4a15d"),
	Color("#e6c846"),
	Color("#e78332"),
	Color("#d69b38"),
	Color("#64874a"),
	Color("#70a253"),
	Color("#6e3d69"),
	Color("#755286"),
	Color("#d64b50"),
	Color("#4d598e")
]
const ROWS = 4
const COLS = 6
var rng = RandomNumberGenerator.new()
var camera: Camera3D
var fruit_root: Node3D
var ui: CanvasLayer
var fruit_slots: Array[Dictionary] = []
var selected_id := -1
var score := 0
var coins := 50
var combo := 0
var best_combo := 0
var level := 1
var sorted_total := 0
var size_upgrade := 0
var quality_upgrade := 0
var fruit_scale := 1.0
var score_label: Label
var order_label: Label
var feedback_label: Label
var card_grid: GridContainer
var bins: Array[Button] = []
var selected_card := -1
var feedback_timer := 0.0
var ambience: WorldEnvironment


func _ready() -> void:
	rng.randomize()
	_load()
	_build_world()
	_build_ui()
	_spawn_batch()
	_refresh_ui()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func _process(delta: float) -> void:
	feedback_timer = maxf(0.0, feedback_timer - delta)
	if feedback_timer == 0.0 and is_instance_valid(feedback_label):
		feedback_label.text = ""


func _build_world() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color("#718b96")
	sky_mat.sky_horizon_color = Color("#d4c8a5")
	sky_mat.ground_bottom_color = Color("#303b35")
	sky_mat.ground_horizon_color = Color("#a69c7c")
	sky.sky_material = sky_mat
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("#b9b29e")
	env.ambient_light_energy = 0.65
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.tonemap_exposure = 1.08
	env.tonemap_white = 5.0
	env.ssr_enabled = false
	env.glow_enabled = false
	ambience = WorldEnvironment.new()
	ambience.environment = env
	add_child(ambience)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -28, 0)
	sun.light_color = Color("#ffe2b5")
	sun.light_energy = 1.25
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 35
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
	add_child(sun)
	camera = Camera3D.new()
	camera.position = Vector3(0, 12, 19)
	camera.look_at(Vector3(0, 1.1, 0), Vector3.UP)
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 20.0
	camera.current = true
	add_child(camera)
	_make_box("ground", Vector3(0, -0.28, 0), Vector3(200, 0.5, 200), _mat("#6c715e", 0.95), true)
	# Sunlit orchard backdrop: rows of distant trees, hills and a timber packing shed.
	for i in range(9):
		var x := -23.0 + i * 5.8
		_make_box(
			"orchard trunk", Vector3(x, 1, -17), Vector3(.42, 3.8, .45), _mat("#62503b"), false
		)
		for j in range(3):
			_make_sphere(
				"orchard canopy",
				Vector3(x + (j - 1) * .72, 3.1 + (j % 2) * .75, -17),
				Vector3(1.55, 1.45, 1.35),
				_mat(["#57724d", "#657b51", "#738258"][j], .92),
				false
			)
	_make_box("packing shed", Vector3(0, 3.5, -12), Vector3(28, 7, 1), _mat("#806b4d"), false)
	for i in range(13):
		_make_box(
			"shed board",
			Vector3(-12.5 + i * 2.08, 3.5, -11.42),
			Vector3(.09, 6.75, .04),
			_mat("#a4875b"),
			false
		)
	_make_box("shed roof", Vector3(0, 7.2, -12), Vector3(30, .35, 2.8), _mat("#4f594e"), false)
	# Wide, beautifully lit timber sorting table.
	_make_box("table top", Vector3(0, 1.03, 0), Vector3(14.9, .32, 7.7), _mat("#98734b", .72), true)
	for x in [-6.7, 6.7]:
		for z in [-3.1, 3.1]:
			_make_box(
				"table leg", Vector3(x, .48, z), Vector3(.32, 1.0, .32), _mat("#634930"), true
			)
	for i in range(17):
		_make_box(
			"table grain",
			Vector3(-6.8 + i * .85, 1.205, 0),
			Vector3(.018, .008, 7.48),
			_mat("#c09a69", .87),
			false
		)
	# Crates under the sorting surface and little details sell the handcrafted packing shed.
	for x in [-5.6, 0, 5.6]:
		_make_crate(Vector3(x, .15, 4.0), _mat("#876340", .9), 1.65)
	# A hand-painted sign at the back wall.
	_make_box(
		"sign", Vector3(0, 5.25, -11.33), Vector3(5.7, 1.25, .12), _mat("#35443a", .85), false
	)
	fruit_root = Node3D.new()
	fruit_root.name = "Produce"
	add_child(fruit_root)


func _mat(hex: String, roughness := 0.78) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = Color(hex)
	m.roughness = roughness
	m.metallic = 0.0
	return m


func _make_box(
	label: String, pos: Vector3, size: Vector3, material: Material, collision := false
) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	var node := MeshInstance3D.new()
	node.name = label
	node.mesh = mesh
	node.material_override = material
	node.position = pos
	add_child(node)
	if collision:
		var body := StaticBody3D.new()
		body.position = pos
		var shape := CollisionShape3D.new()
		var box := BoxShape3D.new()
		box.size = size
		shape.shape = box
		body.add_child(shape)
		add_child(body)
	return node


func _make_sphere(
	label: String, pos: Vector3, size: Vector3, material: Material, collision := false
) -> MeshInstance3D:
	var mesh := SphereMesh.new()
	mesh.radius = 0.5
	mesh.height = 1.0
	mesh.radial_segments = 16
	mesh.rings = 10
	var node := MeshInstance3D.new()
	node.name = label
	node.mesh = mesh
	node.material_override = material
	node.position = pos
	node.scale = size
	add_child(node)
	if collision:
		var body := StaticBody3D.new()
		body.position = pos
		body.scale = size
		var shape := CollisionShape3D.new()
		var sphere := SphereShape3D.new()
		sphere.radius = .5
		shape.shape = sphere
		body.add_child(shape)
		add_child(body)
	return node


func _make_crate(pos: Vector3, material: Material, width: float) -> void:
	_make_box("wood crate bottom", pos, Vector3(width, .13, width), material, true)
	for side in [-1, 1]:
		for i in range(4):
			_make_box(
				"crate slat",
				pos + Vector3(0, .18 + i * .19, side * width * .48),
				Vector3(width, .12, .10),
				material,
				false
			)
			_make_box(
				"crate slat",
				pos + Vector3(side * width * .48, .18 + i * .19, 0),
				Vector3(.10, .12, width),
				material,
				false
			)


func _build_ui() -> void:
	ui = CanvasLayer.new()
	ui.layer = 2
	add_child(ui)
	var root := Control.new()
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(root)
	var header := PanelContainer.new()
	header.position = Vector2(24, 22)
	header.custom_minimum_size = Vector2(490, 90)
	header.add_theme_stylebox_override("panel", _panel(Color(0.075, 0.09, 0.075, .94), 18))
	root.add_child(header)
	var headbox := VBoxContainer.new()
	headbox.add_theme_constant_override("separation", 2)
	header.add_child(headbox)
	var title := Label.new()
	title.text = "  САД  /  УРОЖАЙ"
	title.add_theme_font_size_override("font_size", 17)
	title.add_theme_color_override("font_color", Color("#ead6ae"))
	headbox.add_child(title)
	score_label = Label.new()
	score_label.add_theme_font_size_override("font_size", 14)
	score_label.add_theme_color_override("font_color", Color("#c5c6ad"))
	headbox.add_child(score_label)
	var instruction := Label.new()
	instruction.text = "Коснитесь плода на столе, затем выберите ящик по цвету"
	instruction.position = Vector2(24, 126)
	instruction.add_theme_font_size_override("font_size", 14)
	instruction.add_theme_color_override("font_color", Color("#fff0cf"))
	root.add_child(instruction)
	var shop := Button.new()
	shop.text = "МАСТЕРСКАЯ   ·   улучшить сортировку"
	shop.position = Vector2(24, 164)
	shop.custom_minimum_size = Vector2(325, 42)
	shop.add_theme_font_size_override("font_size", 12)
	shop.add_theme_stylebox_override("normal", _panel(Color("#26362b", .95), 10))
	shop.add_theme_stylebox_override("hover", _panel(Color("#3a503b", .98), 10))
	shop.pressed.connect(_upgrade)
	root.add_child(shop)
	var order_panel := PanelContainer.new()
	order_panel.set_anchors_and_offsets_preset(Control.PRESET_TOP_RIGHT)
	order_panel.position = Vector2(-330, 22)
	order_panel.custom_minimum_size = Vector2(305, 106)
	order_panel.add_theme_stylebox_override("panel", _panel(Color(0.075, 0.09, 0.075, .94), 16))
	root.add_child(order_panel)
	order_label = Label.new()
	order_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	order_label.add_theme_font_size_override("font_size", 14)
	order_label.add_theme_color_override("font_color", Color("#ead6ae"))
	order_panel.add_child(order_label)
	var bottom := PanelContainer.new()
	bottom.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	bottom.position.y = -150
	bottom.custom_minimum_size.y = 138
	bottom.add_theme_stylebox_override("panel", _panel(Color(0.055, 0.07, 0.06, .97), 20))
	root.add_child(bottom)
	var inner := VBoxContainer.new()
	inner.add_theme_constant_override("separation", 7)
	bottom.add_child(inner)
	var bin_title := Label.new()
	bin_title.text = "   ЦВЕТОВЫЕ ЯЩИКИ     ·     выберите подходящую корзину"
	bin_title.add_theme_font_size_override("font_size", 11)
	bin_title.add_theme_color_override("font_color", Color("#b8b6a1"))
	inner.add_child(bin_title)
	var binrow := HBoxContainer.new()
	binrow.add_theme_constant_override("separation", 11)
	inner.add_child(binrow)
	for i in range(4):
		var b := Button.new()
		b.text = "  %s урожай" % CATEGORIES[i]
		b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		b.custom_minimum_size.y = 65
		b.add_theme_font_size_override("font_size", 16)
		b.add_theme_color_override("font_color", Color("#fff4dc"))
		b.add_theme_stylebox_override("normal", _panel(CATEGORY_COLOR[i].darkened(.50), 12))
		b.add_theme_stylebox_override("hover", _panel(CATEGORY_COLOR[i].darkened(.28), 12))
		b.pressed.connect(_sort_selected.bind(i))
		binrow.add_child(b)
		bins.append(b)
	feedback_label = Label.new()
	feedback_label.set_anchors_and_offsets_preset(Control.PRESET_CENTER_BOTTOM)
	feedback_label.position = Vector2(-320, -185)
	feedback_label.custom_minimum_size = Vector2(640, 38)
	feedback_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	feedback_label.add_theme_font_size_override("font_size", 18)
	feedback_label.add_theme_color_override("font_color", Color("#fff0ca"))
	root.add_child(feedback_label)
	var save := Button.new()
	save.text = "СОХРАНИТЬ"
	save.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_RIGHT)
	save.position = Vector2(-150, -205)
	save.custom_minimum_size = Vector2(126, 38)
	save.add_theme_stylebox_override("normal", _panel(Color("#333e32", .95), 8))
	save.pressed.connect(_save)
	root.add_child(save)


func _panel(color: Color, radius: int) -> StyleBoxFlat:
	var s := StyleBoxFlat.new()
	s.bg_color = color
	s.corner_radius_top_left = radius
	s.corner_radius_top_right = radius
	s.corner_radius_bottom_left = radius
	s.corner_radius_bottom_right = radius
	s.content_margin_left = 13
	s.content_margin_right = 13
	s.content_margin_top = 8
	s.content_margin_bottom = 8
	return s


func _spawn_batch() -> void:
	if is_instance_valid(fruit_root):
		fruit_root.queue_free()
	fruit_root = Node3D.new()
	fruit_root.name = "Produce"
	add_child(fruit_root)
	fruit_slots.clear()
	selected_id = -1
	var kinds: Array[int] = []
	for i in range(ROWS * COLS):
		kinds.append(rng.randi_range(0, FRUIT_NAMES.size() - 1))
	# Each wave includes a varied mix of every produce type; no rare item starves a colour bin.
	for i in range(FRUIT_NAMES.size()):
		kinds[i] = i
	kinds.shuffle()
	for i in range(ROWS * COLS):
		var kind: int = kinds[i % kinds.size()]
		var col := i % COLS
		var row := int(i / COLS)
		var pos := Vector3((col - 2.5) * 2.04, 1.52 + sin(i * 2.3) * .07, (row - 1.5) * 1.55)
		var fruit := _fruit_model(kind, pos)
		fruit_root.add_child(fruit)
		fruit_slots.append({"kind": kind, "node": fruit, "position": pos})


func _fruit_model(kind: int, pos: Vector3) -> Node3D:
	var root := Node3D.new()
	root.position = pos
	root.set_meta("fruit_id", fruit_slots.size())
	var colour: Color = FRUIT_TINT[kind]
	var mat := StandardMaterial3D.new()
	mat.albedo_color = colour
	mat.roughness = .28 if kind in [0, 4, 8, 9, 11] else .42
	mat.metallic = 0.0
	mat.subsurface_scattering_enabled = true
	mat.subsurface_scattering_strength = .12
	var shape := SphereMesh.new()
	shape.radius = .48
	shape.height = .95
	shape.radial_segments = 24
	shape.rings = 16
	var body := MeshInstance3D.new()
	body.mesh = shape
	body.material_override = mat
	body.scale = _fruit_shape_scale(kind)
	root.add_child(body)
	var stemmat := _mat("#665039", .7)
	var stemmesh := CylinderMesh.new()
	stemmesh.top_radius = .035
	stemmesh.bottom_radius = .055
	stemmesh.height = .18
	var stem := MeshInstance3D.new()
	stem.mesh = stemmesh
	stem.material_override = stemmat
	stem.position.y = .48
	root.add_child(stem)
	var leafmesh := SphereMesh.new()
	leafmesh.radius = .5
	leafmesh.height = .1
	leafmesh.radial_segments = 12
	leafmesh.rings = 6
	var leaf := MeshInstance3D.new()
	leaf.mesh = leafmesh
	leaf.material_override = _mat("#67824a", .65)
	leaf.scale = Vector3(.32, .08, .15)
	leaf.position = Vector3(.12, .53, .04)
	leaf.rotation.y = .55
	root.add_child(leaf)
	var hit := StaticBody3D.new()
	hit.name = "Hit"
	hit.set_meta("fruit_id", fruit_slots.size())
	var coll := CollisionShape3D.new()
	var sphere := SphereShape3D.new()
	sphere.radius = .67
	coll.shape = sphere
	hit.add_child(coll)
	root.add_child(hit)
	return root


func _fruit_shape_scale(kind: int) -> Vector3:
	match kind:
		1:
			return Vector3(.75, 1.2, .75)
		4:
			return Vector3(.9, .85, .9)
		6:
			return Vector3(.88, 1.05, .82)
		9:
			return Vector3(.85, .65, .8)
		10:
			return Vector3(.62, .83, .62)
		default:
			return Vector3(1, 1, .94)


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
		var point := get_viewport().get_mouse_position()
		var ray_from := camera.project_ray_origin(point)
		var ray_to := ray_from + camera.project_ray_normal(point) * 100.0
		var query := PhysicsRayQueryParameters3D.create(ray_from, ray_to)
		query.collide_with_areas = true
		var hit := get_world_3d().direct_space_state.intersect_ray(query)
		if not hit.is_empty():
			var collider: Object = hit.get("collider")
			if collider and collider.has_meta("fruit_id"):
				_select_fruit(int(collider.get_meta("fruit_id")))


func _select_fruit(id: int) -> void:
	if id < 0 or id >= fruit_slots.size():
		return
	selected_id = id
	var item: Dictionary = fruit_slots[id]
	feedback_label.text = "%s  ·  выберите цветной ящик" % FRUIT_NAMES[item.kind]
	feedback_timer = 5.0
	for i in range(fruit_slots.size()):
		var node: Node3D = fruit_slots[i].node
		node.scale = Vector3.ONE * (1.11 if i == id else 1.0)
		if i == id:
			node.position.y += .12
	_refresh_ui()


func _sort_selected(category: int) -> void:
	if selected_id < 0 or selected_id >= fruit_slots.size():
		_show_feedback("Сначала выберите плод на столе", false)
		return
	var item: Dictionary = fruit_slots[selected_id]
	var kind: int = item.kind
	if FRUIT_CATEGORY[kind] == category:
		combo += 1
		best_combo = maxi(best_combo, combo)
		sorted_total += 1
		var reward := 2 + mini(combo, 12) + quality_upgrade
		coins += reward
		score += 10 + combo * 2
		_show_feedback(
			"Верно!   %s   +%d   ·   серия ×%d" % [FRUIT_NAMES[kind], reward, combo], true
		)
		var node: Node3D = item.node
		fruit_slots.remove_at(selected_id)
		node.queue_free()
		selected_id = -1
		if fruit_slots.is_empty():
			level += 1
			_show_feedback("Ящик полный!   Новый урожай уже на столе  ·  смена %d" % level, true)
			_spawn_batch()
	else:
		combo = 0
		coins = maxi(0, coins - 1)
		_show_feedback(
			(
				"Не тот цвет.   %s отправляется в ящик «%s»"
				% [FRUIT_NAMES[kind], CATEGORIES[FRUIT_CATEGORY[kind]]]
			),
			false
		)
		selected_id = -1
	_refresh_ui()
	_save()


func _show_feedback(text: String, good: bool) -> void:
	feedback_label.text = text
	feedback_label.add_theme_color_override(
		"font_color", Color("#e9d5a9") if good else Color("#ed9b83")
	)
	feedback_timer = 2.6


func _upgrade() -> void:
	var cost := 45 + (size_upgrade + quality_upgrade) * 40
	if coins < cost:
		_show_feedback("Нужно ещё немного монет: апгрейд стоит %d" % cost, false)
		return
	coins -= cost
	quality_upgrade += 1
	if quality_upgrade % 2 == 0:
		size_upgrade += 1
	_show_feedback("Новые перчатки! Серии приносят больше монет", true)
	_save()
	_refresh_ui()


func _refresh_ui() -> void:
	if not is_instance_valid(score_label):
		return
	score_label.text = (
		"  УРОЖАЙ %d    ·    %d очков    ·    ◈ %d монет    ·    серия ×%d"
		% [level, score, coins, combo]
	)
	order_label.text = (
		"СМЕНА  %02d   /   ЯЩИКИ  %d/24\n\n%02d плодов   ·   лучший комбо ×%d"
		% [level, 24 - fruit_slots.size(), fruit_slots.size(), best_combo]
	)
	if is_instance_valid(card_grid):
		for i in range(bins.size()):
			bins[i].text = "  %s урожай" % CATEGORIES[i]


func _save() -> void:
	var f := FileAccess.open("user://orchard_shift.save", FileAccess.WRITE)
	if f:
		f.store_var(
			{
				"coins": coins,
				"score": score,
				"combo": combo,
				"best": best_combo,
				"level": level,
				"total": sorted_total,
				"quality": quality_upgrade,
				"size": size_upgrade
			}
		)


func _load() -> void:
	if not FileAccess.file_exists("user://orchard_shift.save"):
		return
	var f := FileAccess.open("user://orchard_shift.save", FileAccess.READ)
	if f:
		var d: Dictionary = f.get_var()
		coins = int(d.get("coins", coins))
		score = int(d.get("score", 0))
		combo = int(d.get("combo", 0))
		best_combo = int(d.get("best", 0))
		level = int(d.get("level", 1))
		sorted_total = int(d.get("total", 0))
		quality_upgrade = int(d.get("quality", 0))
		size_upgrade = int(d.get("size", 0))
