extends Node3D

# Independent scene builder keeps the main game logic small and the rendering setup reusable.
const CATEGORY_COLOR = [Color("#b84739"), Color("#e2b743"), Color("#e47738"), Color("#608956")]
var camera: Camera3D
var ambience: WorldEnvironment
var sun_light: DirectionalLight3D


func _ready() -> void:
	_build_world()


func _build_world() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := PanoramaSkyMaterial.new()
	sky_mat.panorama = load("res://assets/orchard_dawn.jpg")
	sky_mat.energy_multiplier = .82
	sky.sky_material = sky_mat
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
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
	_make_box(
		"table top", Vector3(0, 1.03, 0), Vector3(14.9, .32, 7.7), _mat("#98734b", .72), false
	)
	for x in [-6.7, 6.7]:
		for z in [-3.1, 3.1]:
			_make_box(
				"table leg", Vector3(x, .48, z), Vector3(.32, 1.0, .32), _mat("#634930"), false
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
	_make_box("wood crate bottom", pos, Vector3(width, .13, width), material, false)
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
