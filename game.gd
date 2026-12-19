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
const CAMPAIGN_ORDERS = 120
const ORDERS_PER_REGION = 20
const REGION_NAMES = [
	"Старый яблоневый сад",
	"Стеклянная теплица",
	"Долина цитрусов",
	"Высокогорные террасы",
	"Осенние сады",
	"Ночное цветение"
]
var rng = RandomNumberGenerator.new()
var camera: Camera3D
var fruit_root: Node3D
var ui: CanvasLayer
var fruit_slots: Array[Dictionary] = []
var saved_remaining: Array[int] = []
var selected_id := -1
var misses_this_order := 0
var perfect_orders := 0
var campaign_complete := false
var endless_mode := false
var completion_panel: PanelContainer
var score := 0
var coins := 50
var combo := 0
var best_combo := 0
var level := 1
var sorted_total := 0
var size_upgrade := 0
var quality_upgrade := 0
var automation_level := 0
var expansion_level := 0
var harvest_upgrade := 0
var fruit_scale := 1.0
var upgrade_panel: PanelContainer
var upgrade_buttons: Array[Button] = []
var skin_textures: Array[Texture2D] = []
var sun_light: DirectionalLight3D
var score_label: Label
var order_label: Label
var feedback_label: Label
var card_grid: GridContainer
var bins: Array[Button] = []
var selected_card := -1
var feedback_timer := 0.0
var ambience_clock := 0.0
var ambience: WorldEnvironment


func _ready() -> void:
	rng.randomize()
	_load()
	_build_world()
	_build_ui()
	_set_region()
	if campaign_complete:
		_show_completion()
	else:
		_spawn_batch()
	_refresh_ui()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func _process(delta: float) -> void:
	ambience_clock += delta
	feedback_timer = maxf(0.0, feedback_timer - delta)
	if feedback_timer == 0.0 and is_instance_valid(feedback_label):
		feedback_label.text = ""
	# Tiny low-cost idle motion keeps the display of fruit from feeling like a static menu.
	var blend := minf(1.0, delta * 8.0)
	for i in range(fruit_slots.size()):
		var node: Node3D = fruit_slots[i].node
		var base: Vector3 = fruit_slots[i].position
		var float_y := sin(ambience_clock * 1.1 + i * .83) * .018
		var selected_lift := .14 if i == selected_id else 0.0
		node.position = node.position.lerp(base + Vector3(0, float_y + selected_lift, 0), blend)
		node.scale = node.scale.lerp(Vector3.ONE * (1.1 if i == selected_id else 1.0), blend)
		node.rotation.z = sin(ambience_clock * .7 + i) * .018


func _build_world() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := PanoramaSkyMaterial.new()
	sky_mat.panorama = load("res://assets/orchard_dawn.jpg")
	sky_mat.energy_multiplier = .82
	sky.sky_material = sky_mat
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("#b9b29e")
	env.ambient_light_energy = 0.65
	env.ssao_enabled = true
	env.ssao_radius = 1.2
	env.ssao_intensity = 1.1
	env.ssil_enabled = false
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.tonemap_exposure = 1.08
	env.tonemap_white = 5.0
	env.ssr_enabled = false
	env.glow_enabled = false
	ambience = WorldEnvironment.new()
	ambience.environment = env
	add_child(ambience)
	sun_light = DirectionalLight3D.new()
	var sun := sun_light
	sun.rotation_degrees = Vector3(-48, -28, 0)
	sun.light_color = Color("#ffe2b5")
	sun.light_energy = 1.25
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 35
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
	add_child(sun)
	camera = Camera3D.new()
	camera.position = Vector3(0, 12, 19)
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 20.0
	add_child(camera)
	camera.look_at(Vector3(0, 1.1, 0), Vector3.UP)
	camera.current = true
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
	# Crates under the sorting surface and four painted baskets for the destination bins.
	for x in [-5.6, 0, 5.6]:
		_make_crate(Vector3(x, .15, 4.0), _mat("#876340", .9), 1.65)
	for i in range(4):
		var side_x := -6.72 if i % 2 == 0 else 6.72
		var side_z := -2.45 if i < 2 else 2.45
		var bin_mat := _mat(CATEGORY_COLOR[i].darkened(.38).to_html(), .82)
		_make_crate(Vector3(side_x, 1.43, side_z), bin_mat, 1.12)
		_make_box(
			"painted bin badge",
			Vector3(side_x, 2.07, side_z),
			Vector3(.72, .12, .1),
			_mat(CATEGORY_COLOR[i].to_html()),
			false
		)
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
	shop.pressed.connect(_open_shop)
	root.add_child(shop)
	upgrade_panel = PanelContainer.new()
	upgrade_panel.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	upgrade_panel.position = Vector2(-270, -250)
	upgrade_panel.custom_minimum_size = Vector2(540, 500)
	upgrade_panel.add_theme_stylebox_override("panel", _panel(Color(0.055, 0.075, 0.06, .99), 20))
	root.add_child(upgrade_panel)
	var shop_box := VBoxContainer.new()
	shop_box.add_theme_constant_override("separation", 10)
	upgrade_panel.add_child(shop_box)
	var shop_heading := Label.new()
	shop_heading.text = "МАСТЕРСКАЯ   /   ИНВЕСТИЦИИ"
	shop_heading.add_theme_font_size_override("font_size", 18)
	shop_heading.add_theme_color_override("font_color", Color("#ead6ae"))
	shop_box.add_child(shop_heading)
	for upgrade_id in ["quality", "automation", "expansion", "harvest"]:
		var upgrade_button := Button.new()
		upgrade_button.custom_minimum_size.y = 78
		upgrade_button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		upgrade_button.add_theme_font_size_override("font_size", 13)
		upgrade_button.add_theme_color_override("font_color", Color("#f0e8d6"))
		upgrade_button.add_theme_stylebox_override("normal", _panel(Color("#25352b"), 11))
		upgrade_button.add_theme_stylebox_override("hover", _panel(Color("#40533b"), 11))
		upgrade_button.pressed.connect(_buy_upgrade.bind(upgrade_id))
		shop_box.add_child(upgrade_button)
		upgrade_buttons.append(upgrade_button)
	var close_shop := Button.new()
	close_shop.text = "ЗАКРЫТЬ   ·   продолжить смену"
	close_shop.custom_minimum_size.y = 42
	close_shop.add_theme_stylebox_override("normal", _panel(Color("#573b31"), 9))
	close_shop.pressed.connect(func(): upgrade_panel.visible = false)
	shop_box.add_child(close_shop)
	upgrade_panel.visible = false
	completion_panel = PanelContainer.new()
	completion_panel.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	completion_panel.position = Vector2(-300, -180)
	completion_panel.custom_minimum_size = Vector2(600, 360)
	completion_panel.add_theme_stylebox_override(
		"panel", _panel(Color(0.055, 0.075, 0.06, .99), 24)
	)
	root.add_child(completion_panel)
	var finish_box := VBoxContainer.new()
	finish_box.add_theme_constant_override("separation", 18)
	completion_panel.add_child(finish_box)
	var finish_title := Label.new()
	finish_title.text = "СЕЗОН ЗАВЕРШЁН"
	finish_title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	finish_title.add_theme_font_size_override("font_size", 27)
	finish_title.add_theme_color_override("font_color", Color("#f0d7a8"))
	finish_box.add_child(finish_title)
	var finish_copy := Label.new()
	finish_copy.text = "120 поставок. Шесть регионов. Один невероятный урожай."
	finish_copy.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	finish_copy.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	finish_copy.add_theme_font_size_override("font_size", 15)
	finish_copy.add_theme_color_override("font_color", Color("#d3d5c5"))
	finish_box.add_child(finish_copy)
	var endless_button := Button.new()
	endless_button.text = "ПРОДОЛЖИТЬ БЕЗ ОГРАНИЧЕНИЙ"
	endless_button.custom_minimum_size.y = 58
	endless_button.add_theme_stylebox_override("normal", _panel(Color("#405c3a"), 12))
	endless_button.pressed.connect(_continue_endless)
	finish_box.add_child(endless_button)
	completion_panel.visible = false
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


func _set_region() -> void:
	var index := mini(int((level - 1) / ORDERS_PER_REGION), REGION_NAMES.size() - 1)
	var sky_mat := ambience.environment.sky.sky_material as PanoramaSkyMaterial
	var panoramas := [
		"res://assets/orchard_dawn.jpg",
		"res://assets/greenhouse_morning.jpg",
		"res://assets/citrus_coast.jpg",
		"res://assets/citrus_coast.jpg",
		"res://assets/orchard_dawn.jpg",
		"res://assets/greenhouse_morning.jpg"
	]
	var energies := [0.78, 0.88, 0.84, 0.76, 0.70, 0.58]
	var sun_tints := ["#ffe2b5", "#f6ecc7", "#ffe8bd", "#eff0e6", "#ffc894", "#9db3d8"]
	sky_mat.panorama = load(panoramas[index])
	sky_mat.energy_multiplier = energies[index]
	sun_light.light_color = Color(sun_tints[index])


func _spawn_batch() -> void:
	if is_instance_valid(fruit_root):
		fruit_root.queue_free()
	fruit_root = Node3D.new()
	fruit_root.name = "Produce"
	add_child(fruit_root)
	fruit_slots.clear()
	selected_id = -1
	var cols := COLS + expansion_level * 2
	var tray_count := ROWS * cols
	var unlocked_kinds := mini(FRUIT_NAMES.size(), 5 + int((level - 1) / 5) * 2)
	var kinds: Array[int] = []
	if not saved_remaining.is_empty():
		kinds = saved_remaining.duplicate()
		tray_count = kinds.size()
		saved_remaining.clear()
	else:
		for i in range(tray_count):
			kinds.append(rng.randi_range(0, unlocked_kinds - 1))
		# Every new crop appears in every fresh shipment.
		for i in range(unlocked_kinds):
			kinds[i] = i
		kinds.shuffle()
	for i in range(tray_count):
		var kind: int = kinds[i % kinds.size()]
		var col := i % cols
		var row := int(i / cols)
		var spacing := 12.8 / cols
		var pos := Vector3(
			(col - (cols - 1) * .5) * spacing, 1.72 + sin(i * 2.3) * .025, (row - 1.5) * 1.55
		)
		var fruit := _fruit_model(kind, pos)
		fruit_root.add_child(fruit)
		fruit_slots.append({"kind": kind, "node": fruit, "position": pos})


func _fruit_model(kind: int, pos: Vector3) -> Node3D:
	var root := Node3D.new()
	root.position = pos
	root.set_meta("fruit_id", fruit_slots.size())
	var colour: Color = FRUIT_TINT[kind]
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color.WHITE
	mat.albedo_texture = _fruit_skin_texture(kind, colour)
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	mat.roughness = .28 if kind in [0, 4, 8, 9, 11] else .42
	mat.metallic = 0.0
	mat.subsurface_scattering_enabled = true
	mat.subsurface_scattering_strength = .12
	var shape := SphereMesh.new()
	shape.radius = .48
	shape.height = .95
	shape.radial_segments = 24
	shape.rings = 16
	if kind == 9:
		# Individual berries form a recognisable grape bunch instead of a single ball.
		var grape_mesh := SphereMesh.new()
		grape_mesh.radius = .25
		grape_mesh.height = .5
		grape_mesh.radial_segments = 18
		grape_mesh.rings = 12
		for offset in [
			Vector3(0, .25, 0),
			Vector3(-.21, .08, 0),
			Vector3(.21, .08, 0),
			Vector3(0, -.08, .16),
			Vector3(-.15, -.27, .12),
			Vector3(.15, -.27, .12),
			Vector3(0, -.42, -.05)
		]:
			var grape := MeshInstance3D.new()
			grape.mesh = grape_mesh
			grape.material_override = mat
			grape.position = offset
			root.add_child(grape)
	else:
		var body := MeshInstance3D.new()
		body.mesh = shape
		body.material_override = mat
		body.scale = _fruit_shape_scale(kind)
		root.add_child(body)
		if kind == 10:
			var seed_mesh := SphereMesh.new()
			seed_mesh.radius = .035
			seed_mesh.height = .07
			seed_mesh.radial_segments = 8
			seed_mesh.rings = 5
			var seed_material := _mat("#f2d889", .62)
			for offset in [
				Vector3(-.16, .19, .30),
				Vector3(.10, .23, .31),
				Vector3(.20, .04, .30),
				Vector3(-.18, -.03, .31),
				Vector3(0, -.10, .32),
				Vector3(-.10, -.26, .27),
				Vector3(.12, -.24, .28)
			]:
				var seed := MeshInstance3D.new()
				seed.mesh = seed_mesh
				seed.material_override = seed_material
				seed.position = offset
				root.add_child(seed)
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


func _fruit_skin_texture(kind: int, base: Color) -> Texture2D:
	while skin_textures.size() <= kind:
		skin_textures.append(null)
	if skin_textures[kind] != null:
		return skin_textures[kind]
	var image := Image.create(128, 64, false, Image.FORMAT_RGBA8)
	var local_rng := RandomNumberGenerator.new()
	local_rng.seed = 7900 + kind * 917
	for y in range(64):
		for x in range(128):
			var grain := sin(x * .21 + sin(y * .13 + kind) * 2.2) * .045
			grain += cos(y * .38 + x * .04) * .035
			grain += local_rng.randf_range(-.09, .09)
			if kind in [3, 4, 7] and local_rng.randf() < .06:
				grain -= .12
			var light := clampf(.91 + grain, .62, 1.12)
			image.set_pixel(x, y, Color(base.r * light, base.g * light, base.b * light, 1.0))
	skin_textures[kind] = ImageTexture.create_from_image(image)
	return skin_textures[kind]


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
		_:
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
		node.position = fruit_slots[i].position + Vector3(0, .12 if i == id else 0, 0)
	_refresh_ui()


func _collect_fruit(index: int) -> int:
	var node: Node3D = fruit_slots[index].node
	fruit_slots.remove_at(index)
	node.queue_free()
	sorted_total += 1
	# Collider IDs are compacted along with the array after every removal.
	for i in range(fruit_slots.size()):
		var hit_body: StaticBody3D = fruit_slots[i].node.get_node("Hit")
		hit_body.set_meta("fruit_id", i)
	return 1


func _sort_selected(category: int) -> void:
	if selected_id < 0 or selected_id >= fruit_slots.size():
		_show_feedback("Сначала выберите плод на столе", false)
		return
	var item: Dictionary = fruit_slots[selected_id]
	var kind: int = item.kind
	if FRUIT_CATEGORY[kind] == category:
		var sorted_now := 0
		var combo_gain := _collect_fruit(selected_id)
		sorted_now += 1
		combo += combo_gain
		best_combo = maxi(best_combo, combo)
		# Powerful conveyor upgrade: a correct pick also sweeps matching nearby fruit.
		for _sweep in range(automation_level):
			var found := -1
			for candidate in range(fruit_slots.size()):
				if FRUIT_CATEGORY[fruit_slots[candidate].kind] == category:
					found = candidate
					break
			if found < 0:
				break
			sorted_now += 1
			combo += _collect_fruit(found)
			best_combo = maxi(best_combo, combo)
		var reward := (
			ceili((2 + mini(combo, 12)) * (1.0 + quality_upgrade * .5))
			+ sorted_now * harvest_upgrade * 18
		)
		coins += reward
		score += sorted_now * (10 + combo * 2)
		_show_feedback(
			"Отлично!   %d плодов в ящик   +%d   ·   серия ×%d" % [sorted_now, reward, combo], true
		)
		selected_id = -1
		if fruit_slots.is_empty():
			if misses_this_order == 0:
				perfect_orders += 1
				var perfect_bonus := 25 + level * 3
				coins += perfect_bonus
				_show_feedback(
					(
						"Идеальная поставка!   +%d премии   ·   %d безошибочных заказов"
						% [perfect_bonus, perfect_orders]
					),
					true
				)
				if perfect_orders % 10 == 0:
					coins += 150
					_show_feedback(
						"Мастерская получила награду за 10 идеальных поставок: +150 ◈", true
					)
			else:
				_show_feedback("Поставка закрыта. Безошибочных заказов: %d" % perfect_orders, true)
			coins += harvest_upgrade * 18
			misses_this_order = 0
			if level >= CAMPAIGN_ORDERS and not endless_mode:
				campaign_complete = true
				_show_completion()
			else:
				level += 1
				if (level - 1) % ORDERS_PER_REGION == 0:
					_set_region()
					var region_bonus := 300 + int((level - 1) / ORDERS_PER_REGION) * 120
					coins += region_bonus
					_show_feedback(
						(
							"Новый регион открыт!   %s   ·   инвестиционная премия +%d ◈"
							% [
								REGION_NAMES[mini(int((level - 1) / ORDERS_PER_REGION), 5)],
								region_bonus
							]
						),
						true
					)
				elif (level - 1) % 5 == 0:
					_show_feedback(
						(
							"В питомнике созрела новая культура.   Смена %d / %d"
							% [level, CAMPAIGN_ORDERS]
						),
						true
					)
				_spawn_batch()
	else:
		misses_this_order += 1
		combo = 0
		coins = maxi(0, coins - 1)
		_show_feedback(
			(
				"Не тот ящик! %s относится к категории «%s». Серия сброшена."
				% [FRUIT_NAMES[kind], CATEGORIES[FRUIT_CATEGORY[kind]]]
			),
			false
		)
		var rejected: Node3D = item.node
		rejected.position = item.position
		rejected.scale = Vector3.ONE
		selected_id = -1
	_refresh_ui()
	_save()


func _show_feedback(text: String, good: bool) -> void:
	feedback_label.text = text
	feedback_label.add_theme_color_override(
		"font_color", Color("#e9d5a9") if good else Color("#ed9b83")
	)
	feedback_timer = 2.6


func _show_completion() -> void:
	completion_panel.visible = true
	upgrade_panel.visible = false
	_refresh_ui()
	_save()


func _continue_endless() -> void:
	endless_mode = true
	campaign_complete = false
	level = CAMPAIGN_ORDERS + 1
	completion_panel.visible = false
	_set_region()
	_spawn_batch()
	_refresh_ui()
	_save()


func _open_shop() -> void:
	upgrade_panel.visible = not upgrade_panel.visible
	_refresh_upgrades()


func _refresh_upgrades() -> void:
	var costs := [
		65 + quality_upgrade * 80,
		140 + automation_level * 220,
		260 + expansion_level * 380,
		110 + harvest_upgrade * 150
	]
	var titles := [
		"Премиальные перчатки  ·  Ур. %d\n+50%% монет за каждый предмет" % quality_upgrade,
		(
			"Умный сортировщик  ·  Ур. %d\nСам раскладывает %d дополнительных плодов за выбор"
			% [automation_level, automation_level]
		),
		(
			"Расширение стола  ·  Ур. %d\n+8 фруктов в каждой поставке — больше объём, больше награда"
			% expansion_level
		),
		(
			"Договор с питомником  ·  Ур. %d\n+%d монет бонусом за каждый заполненный заказ"
			% [harvest_upgrade, harvest_upgrade * 18]
		)
	]
	for i in range(upgrade_buttons.size()):
		upgrade_buttons[i].text = "%s\nКупить / улучшить   ·   ◈ %d" % [titles[i], costs[i]]
		upgrade_buttons[i].disabled = (
			(i == 1 and automation_level >= 12) or (i == 2 and expansion_level >= 2)
		)


func _buy_upgrade(upgrade_id: String) -> void:
	var cost := 0
	match upgrade_id:
		"quality":
			cost = 65 + quality_upgrade * 80
		"automation":
			cost = 140 + automation_level * 220
		"expansion":
			cost = 260 + expansion_level * 380
		"harvest":
			cost = 110 + harvest_upgrade * 150
	if coins < cost:
		_show_feedback("В кассе %d монет, нужно %d — продолжайте сортировку" % [coins, cost], false)
		return
	coins -= cost
	match upgrade_id:
		"quality":
			quality_upgrade += 1
		"automation":
			automation_level += 1
		"expansion":
			expansion_level += 1
		"harvest":
			harvest_upgrade += 1
	_show_feedback("Апгрейд куплен! Производительность мастерской выросла.", true)
	_save()
	_refresh_ui()
	_refresh_upgrades()


func _refresh_ui() -> void:
	if not is_instance_valid(score_label):
		return
	var tray_size := ROWS * (COLS + expansion_level * 2)
	var region: String = REGION_NAMES[mini(
		int((level - 1) / ORDERS_PER_REGION), REGION_NAMES.size() - 1
	)]
	score_label.text = (
		"  %s  ·  %d очков  ·  ◈ %d монет  ·  серия ×%d" % [region, score, coins, combo]
	)
	var campaign_status := (
		"∞" if endless_mode else str(mini(level, CAMPAIGN_ORDERS)) + "/" + str(CAMPAIGN_ORDERS)
	)
	order_label.text = (
		"СЕЗОН  %s   ·   %s\nПОСТАВКА  %d%%   ·   без ошибок: %d\n%d плодов   ·   лучший комбо ×%d"
		% [
			campaign_status,
			region,
			int((tray_size - fruit_slots.size()) * 100.0 / tray_size),
			perfect_orders,
			fruit_slots.size(),
			best_combo
		]
	)
	if upgrade_panel and upgrade_panel.visible:
		_refresh_upgrades()
	if is_instance_valid(card_grid):
		for i in range(bins.size()):
			bins[i].text = "  %s урожай" % CATEGORIES[i]


func _save() -> void:
	var f := FileAccess.open("user://orchard_shift.save", FileAccess.WRITE)
	if f:
		var remaining: Array[int] = []
		for item in fruit_slots:
			remaining.append(int(item.kind))
		f.store_var(
			{
				"coins": coins,
				"score": score,
				"combo": combo,
				"best": best_combo,
				"level": level,
				"total": sorted_total,
				"quality": quality_upgrade,
				"automation": automation_level,
				"expansion": expansion_level,
				"harvest": harvest_upgrade,
				"misses": misses_this_order,
				"perfect": perfect_orders,
				"campaign_complete": campaign_complete,
				"endless": endless_mode,
				"remaining": remaining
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
		automation_level = int(d.get("automation", 0))
		expansion_level = int(d.get("expansion", 0))
		harvest_upgrade = int(d.get("harvest", 0))
		misses_this_order = int(d.get("misses", 0))
		perfect_orders = int(d.get("perfect", 0))
		campaign_complete = bool(d.get("campaign_complete", false))
		endless_mode = bool(d.get("endless", false))
		for saved_kind in d.get("remaining", []):
			saved_remaining.append(int(saved_kind))
