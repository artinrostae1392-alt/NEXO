extends Node3D

const SAVE_PATH := "user://nexo_save.cfg"
const CAREER_NAMES := ["Fuel Producer", "Fuel Tanker Driver", "Miner", "Carpenter", "Fisher", "Farmer", "Mechanic", "Taxi Driver", "Construction Worker", "Recycler"]
const CAREER_COSTS := [420, 260, 220, 240, 180, 200, 350, 160, 280, 150]
const CAREER_REWARDS := [145, 115, 90, 105, 85, 95, 135, 80, 120, 75]

var money := 500
var hunger := 100.0
var thirst := 100.0
var rest := 100.0
var health := 100.0
var player: CharacterBody3D
var camera_pivot: Node3D
var active_vehicle: CharacterBody3D
var vehicles: Array[Dictionary] = []
var driving := false
var job_active := false
var job_target := Vector3(-48, 0, 48)
var job_reward := 0
var selected_career := -1
var owned_careers: Array[bool] = []
var work_cooldown := 0.0
var message_timer := 0.0
var move_axis := Vector2.ZERO
var look_axis := 0.0
var hud: Label
var status: Label
var cash_label: Label
var fuel_label: Label
var joystick_origin := Vector2.ZERO
var touch_move := Vector2.ZERO
var touch_look_id := -1
var save_timer := 0.0
var career_panel: PopupPanel
var career_status: Label
var beacon_node: MeshInstance3D
var saved_position := Vector3(4, 0, -14)
var saved_fuel_data: Dictionary = {}
var touch_move_id := -1
var last_touch := Vector2.ZERO

func _ready() -> void:
	_load_save()
	if owned_careers.size() != CAREER_NAMES.size():
		owned_careers.resize(CAREER_NAMES.size())
	_build_world()
	_build_player()
	player.global_position = saved_position
	_build_vehicles()
	_build_ui()
	_update_hud()
	_show_message("Welcome to NEXO City. Explore and take a delivery job.")

func _process(delta: float) -> void:
	if message_timer > 0.0:
		message_timer -= delta
		if message_timer <= 0.0:
			status.text = ""
	work_cooldown = maxf(0.0, work_cooldown - delta)
	if driving and is_instance_valid(active_vehicle):
		fuel_label.text = "FUEL  %.1f L" % float(active_vehicle.get_meta("fuel"))
	if job_active:
		var actor := active_vehicle if driving else player
		if actor.global_position.distance_to(job_target) < 4.5:
			job_active = false
			if is_instance_valid(beacon_node):
				beacon_node.queue_free()
			money += job_reward
			_save_game()
			_show_message("Delivery completed  +$%d" % job_reward)
			_update_hud()
	if player and not driving:
		hunger = maxf(0.0, hunger - delta * 0.025)
		thirst = maxf(0.0, thirst - delta * 0.04)
		rest = maxf(0.0, rest - delta * 0.018)
		if hunger <= 0.0 or thirst <= 0.0 or rest <= 0.0:
			health = maxf(0.0, health - delta * 0.08)
		save_timer += delta
		if save_timer >= 10.0:
			save_timer = 0.0
			_save_game()

func _physics_process(delta: float) -> void:
	if driving and is_instance_valid(active_vehicle):
		var throttle := move_axis.y
		var steer := move_axis.x
		var fuel := float(active_vehicle.get_meta("fuel"))
		if fuel > 0.0:
			active_vehicle.velocity.x = -sin(active_vehicle.rotation.y) * throttle * 12.0
			active_vehicle.velocity.z = -cos(active_vehicle.rotation.y) * throttle * 12.0
			active_vehicle.rotation.y -= steer * delta * 1.7 * signf(throttle if absf(throttle) > 0.05 else 1.0)
			var consumption := float(active_vehicle.get_meta("consumption", 0.025))
			active_vehicle.set_meta("fuel", maxf(0.0, fuel - absf(throttle) * delta * consumption))
		else:
			active_vehicle.velocity.x = move_toward(active_vehicle.velocity.x, 0.0, delta * 10.0)
			active_vehicle.velocity.z = move_toward(active_vehicle.velocity.z, 0.0, delta * 10.0)
		active_vehicle.move_and_slide()
		camera_pivot.global_position = active_vehicle.global_position + Vector3(0, 1.3, 0)
	else:
		var direction := Vector3(move_axis.x, 0, move_axis.y)
		direction = direction.rotated(Vector3.UP, camera_pivot.rotation.y).normalized()
		player.velocity.x = direction.x * 5.2
		player.velocity.z = direction.z * 5.2
		if not player.is_on_floor():
			player.velocity.y -= 9.8 * delta
		else:
			player.velocity.y = -0.2
		if direction.length() > 0.1:
			player.rotation.y = lerp_angle(player.rotation.y, atan2(-direction.x, -direction.z), delta * 9.0)
		player.move_and_slide()
		camera_pivot.global_position = player.global_position + Vector3(0, 1.35, 0)
	camera_pivot.rotation.y -= look_axis * delta * 1.8
	if camera_pivot.get_child_count() > 0:
		camera_pivot.get_child(0).rotation.x = clampf(camera_pivot.get_child(0).rotation.x, -0.65, 0.25)

func _build_world() -> void:
	var world_env := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	env.sky = Sky.new()
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.68, 0.74, 0.82)
	env.ambient_light_energy = 0.8
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	world_env.environment = env
	add_child(world_env)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -32, 0)
	sun.light_energy = 1.1
	add_child(sun)
	_box("Terrain", Vector3(0, -0.6, 0), Vector3(190, 1, 190), Color(0.24, 0.39, 0.27))
	_box("Main Avenue", Vector3(0, -0.03, 0), Vector3(12, 0.12, 180), Color(0.11, 0.13, 0.16))
	_box("Cross Avenue", Vector3(0, -0.02, 0), Vector3(180, 0.14, 12), Color(0.11, 0.13, 0.16))
	for i in range(-78, 79, 13):
		_box("Road Marking", Vector3(0, 0.06, i), Vector3(0.16, 0.025, 5), Color(0.91, 0.84, 0.64))
		_box("Road Marking", Vector3(i, 0.06, 0), Vector3(5, 0.025, 0.16), Color(0.91, 0.84, 0.64))
	_box("West Sidewalk", Vector3(-7, 0.08, 0), Vector3(2, 0.16, 180), Color(0.55, 0.57, 0.58))
	_box("East Sidewalk", Vector3(7, 0.08, 0), Vector3(2, 0.16, 180), Color(0.55, 0.57, 0.58))
	var palette := [Color(0.72,0.72,0.68), Color(0.62,0.71,0.76), Color(0.76,0.66,0.55), Color(0.55,0.63,0.66), Color(0.79,0.77,0.7)]
	var slots := [-62, -39, 39, 62]
	var n := 0
	for x in slots:
		for z in slots:
			var height := 12.0 + float((n * 7) % 5) * 3.0
			_build_building(Vector3(x, 0, z), height, palette[n % palette.size()], n)
			n += 1
	_build_park(Vector3(-28, 0, 30))
	_build_park(Vector3(28, 0, -30))
	_build_hotel()
	_build_fuel_station()
	_build_pedestrians()

func _build_building(pos: Vector3, height: float, color: Color, index: int) -> void:
	var width := 15.0 + float(index % 3) * 1.5
	var depth := 14.0 + float(index % 2) * 2.0
	_box("Building %d" % index, pos + Vector3.UP * height * 0.5, Vector3(width, height, depth), color)
	_box("Roof Edge", pos + Vector3.UP * (height + 0.2), Vector3(width + 0.4, 0.4, depth + 0.4), Color(0.86, 0.83, 0.75))
	for floor in range(int(height / 3.1)):
		for col in range(-1, 2):
			var y := 1.8 + floor * 3.05
			var x := col * 4.1
			var glass := Color(0.12, 0.29, 0.38)
			_box("Facade Window", pos + Vector3(x, y, -depth * 0.5 - 0.05), Vector3(2.5, 1.65, 0.1), glass)
			_box("Facade Window", pos + Vector3(x, y, depth * 0.5 + 0.05), Vector3(2.5, 1.65, 0.1), glass)
	_box("Storefront Sign", pos + Vector3(0, 3, -depth * 0.5 - 0.12), Vector3(6, 0.65, 0.16), Color(0.05, 0.4, 0.5))

func _build_park(pos: Vector3) -> void:
	_box("Park Lawn", pos + Vector3(0, 0.05, 0), Vector3(23, 0.1, 22), Color(0.3, 0.48, 0.3))
	_box("Park Walkway", pos + Vector3(0, 0.12, 0), Vector3(2.2, 0.12, 20), Color(0.68, 0.65, 0.57))
	for i in range(8):
		var tree_pos := pos + Vector3((i % 4 - 1.5) * 5, 0, -7 if i < 4 else 7)
		_box("Tree Trunk", tree_pos + Vector3.UP * 1.5, Vector3(0.4, 3, 0.4), Color(0.28, 0.19, 0.12))
		_sphere("Tree Crown", tree_pos + Vector3.UP * 3.8, Vector3(3.2, 3.5, 3.2), Color(0.16, 0.36, 0.2))

func _build_hotel() -> void:
	var p := Vector3(0, 0, 78)
	_box("NEXO Grand Hotel", p + Vector3.UP * 10, Vector3(25, 20, 20), Color(0.22, 0.29, 0.37))
	_box("Hotel Entrance", p + Vector3(0, 2, -10.2), Vector3(8, 4, 0.5), Color(0.12, 0.48, 0.58))
	_box("Hotel Canopy", p + Vector3(0, 4, -12), Vector3(13, 0.6, 4), Color(0.72, 0.55, 0.28))

func _build_fuel_station() -> void:
	var p := Vector3(18, 0, 36)
	_box("NEXO Fuel Station", p + Vector3(0, 2, 0), Vector3(17, 4, 13), Color(0.12, 0.34, 0.42))
	_box("Fuel Canopy", p + Vector3(0, 5, 0), Vector3(20, 0.5, 15), Color(0.9, 0.65, 0.16))
	for i in range(2):
		_box("Fuel Pump", p + Vector3(-4 + i * 8, 1.4, 0), Vector3(1.2, 2.8, 1.1), Color(0.85, 0.88, 0.9))

func _build_pedestrians() -> void:
	var routes := [[Vector3(-9,0,-32), Vector3(-9,0,-12)], [Vector3(9,0,18), Vector3(9,0,42)], [Vector3(-24,0,18), Vector3(-30,0,18)], [Vector3(22,0,-18), Vector3(34,0,-18)]]
	for i in range(routes.size()):
		var npc := CharacterBody3D.new()
		npc.name = "Pedestrian %d" % i
		add_child(npc)
		var mesh := CapsuleMesh.new()
		mesh.radius = 0.31
		mesh.height = 1.8
		var visual := MeshInstance3D.new()
		visual.mesh = mesh
		var mat := StandardMaterial3D.new()
		mat.albedo_color = [Color(0.75,0.25,0.2), Color(0.2,0.42,0.75), Color(0.8,0.62,0.22), Color(0.3,0.62,0.42)][i]
		visual.material_override = mat
		visual.position.y = 0.9
		npc.add_child(visual)
		var col := CollisionShape3D.new()
		var shape := CapsuleShape3D.new()
		shape.radius = 0.31
		shape.height = 1.8
		col.shape = shape
		col.position.y = 0.9
		npc.add_child(col)
		npc.global_position = routes[i][0]
		npc.set_meta("route", routes[i])
		npc.set_meta("target_index", 1)
		npc.set_meta("speed", 1.1 + i * 0.12)
		npc.set_script(load("res://scripts/pedestrian.gd"))

func _build_player() -> void:
	player = CharacterBody3D.new()
	player.name = "Player"
	add_child(player)
	var shape := CapsuleShape3D.new()
	shape.radius = 0.36
	shape.height = 1.9
	var collision := CollisionShape3D.new()
	collision.shape = shape
	collision.position.y = 0.95
	player.add_child(collision)
	var visual := MeshInstance3D.new()
	var mesh := CapsuleMesh.new()
	mesh.radius = 0.36
	mesh.height = 1.9
	visual.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.12, 0.48, 0.85)
	visual.material_override = mat
	visual.position.y = 0.95
	player.add_child(visual)
	player.global_position = Vector3(4, 0, -14)
	camera_pivot = Node3D.new()
	camera_pivot.position = player.global_position + Vector3(0, 1.35, 0)
	add_child(camera_pivot)
	var camera := Camera3D.new()
	camera.position = Vector3(0, 2.6, 6.5)
	camera.rotation_degrees.x = -12
	camera.fov = 62
	camera_pivot.add_child(camera)
	camera.current = true

func _build_vehicles() -> void:
	_create_vehicle("Saipa Pride 131", Vector3(10, 0.7, -14), Color(0.78,0.78,0.72), 42.0, 0.12, false)
	_create_vehicle("Peugeot 405", Vector3(16, 0.7, -14), Color(0.12,0.25,0.62), 70.0, 0.15, false)
	_create_vehicle("Samand LX", Vector3(22, 0.7, -14), Color(0.72,0.16,0.12), 66.0, 0.145, false)
	_create_vehicle("NEXO Fuel Tanker", Vector3(29, 0.9, -14), Color(0.9,0.62,0.12), 220.0, 0.26, true)

func _create_vehicle(title: String, pos: Vector3, paint: Color, capacity: float, consumption: float, tanker: bool) -> void:
	var body := CharacterBody3D.new()
	body.name = title
	add_child(body)
	var size := Vector3(2.5, 1.15, 5.8) if tanker else Vector3(2, 0.72, 4.2)
	var mesh := BoxMesh.new()
	mesh.size = size
	var visual := MeshInstance3D.new()
	visual.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = paint
	visual.material_override = mat
	body.add_child(visual)
	var collision := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = size
	collision.shape = box
	body.add_child(collision)
	body.global_position = pos
	body.set_meta("fuel", float(saved_fuel_data.get(title, capacity)))
	body.set_meta("capacity", capacity)
	body.set_meta("consumption", consumption)
	body.set_meta("title", title)
	body.set_meta("tanker", tanker)
	vehicles.append({"node": body, "name": title})

func _build_ui() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	var panel := ColorRect.new()
	panel.color = Color(0.015, 0.035, 0.055, 0.72)
	panel.position = Vector2(18, 16)
	panel.size = Vector2(340, 112)
	layer.add_child(panel)
	cash_label = Label.new()
	cash_label.position = Vector2(16, 10)
	cash_label.add_theme_font_size_override("font_size", 25)
	panel.add_child(cash_label)
	hud = Label.new()
	hud.position = Vector2(16, 48)
	hud.add_theme_font_size_override("font_size", 16)
	panel.add_child(hud)
	status = Label.new()
	status.position = Vector2(370, 28)
	status.size = Vector2(650, 54)
	status.add_theme_font_size_override("font_size", 19)
	layer.add_child(status)
	fuel_label = Label.new()
	fuel_label.position = Vector2(18, 140)
	fuel_label.add_theme_font_size_override("font_size", 17)
	layer.add_child(fuel_label)
	_add_button(layer, "MOVE ↑", Vector2(90, 520), Vector2(105, 62), func(): move_axis.y = -1.0, func(): move_axis.y = 0.0)
	_add_button(layer, "LEFT", Vector2(18, 585), Vector2(95, 62), func(): move_axis.x = -1.0, func(): move_axis.x = 0.0)
	_add_button(layer, "RIGHT", Vector2(172, 585), Vector2(95, 62), func(): move_axis.x = 1.0, func(): move_axis.x = 0.0)
	_add_button(layer, "BACK", Vector2(90, 650), Vector2(105, 54), func(): move_axis.y = 1.0, func(): move_axis.y = 0.0)
	_add_button(layer, "LOOK ◀", Vector2(1030, 585), Vector2(105, 62), func(): look_axis = -1.0, func(): look_axis = 0.0)
	_add_button(layer, "LOOK ▶", Vector2(1140, 585), Vector2(105, 62), func(): look_axis = 1.0, func(): look_axis = 0.0)
	_add_action_button(layer, "ENTER / EXIT", Vector2(1020, 16), Vector2(225, 58), _toggle_vehicle)
	_add_action_button(layer, "DELIVERY JOB", Vector2(1020, 84), Vector2(225, 58), _start_job)
	_add_action_button(layer, "CAREERS", Vector2(1020, 152), Vector2(225, 58), _open_careers)
	_add_action_button(layer, "REFUEL", Vector2(1020, 220), Vector2(225, 58), _refuel)
	_add_action_button(layer, "SAVE", Vector2(1020, 288), Vector2(225, 58), _save_game)
	_show_message("")

func _add_button(parent: Control, title: String, pos: Vector2, size: Vector2, down: Callable, up: Callable) -> void:
	var b := Button.new()
	b.text = title
	b.position = pos
	b.size = size
	b.button_down.connect(down)
	b.button_up.connect(up)
	parent.add_child(b)

func _add_action_button(parent: Control, title: String, pos: Vector2, size: Vector2, action: Callable) -> void:
	var b := Button.new()
	b.text = title
	b.position = pos
	b.size = size
	b.pressed.connect(action)
	parent.add_child(b)

func _toggle_vehicle() -> void:
	if not driving:
		var nearest: CharacterBody3D
		var best := 5.5
		for entry in vehicles:
			var v: CharacterBody3D = entry.node
			var d := player.global_position.distance_to(v.global_position)
			if d < best:
				best = d
				nearest = v
		if nearest == null:
			_show_message("Move closer to a vehicle.")
			return
		if float(nearest.get_meta("fuel")) <= 0.0:
			_show_message("This vehicle is out of fuel.")
			return
		active_vehicle = nearest
		driving = true
		player.visible = false
		_show_message("Driving: " + str(active_vehicle.get_meta("title")))
	else:
		driving = false
		player.global_position = active_vehicle.global_position + Vector3(2.2, 0.2, 0)
		player.visible = true
		active_vehicle = null
		_show_message("You left the vehicle.")

func _start_job() -> void:
	if job_active:
		_show_message("Finish your current delivery first.")
		return
	var actor := active_vehicle if driving else player
	job_reward = clampi(140 + int(actor.global_position.distance_to(job_target) * 2.1), 140, 850)
	job_active = true
	_show_message("Delivery accepted. Reach the blue beacon for $%d." % job_reward)
	if is_instance_valid(beacon_node):
		beacon_node.queue_free()
	beacon_node = _sphere("Delivery Beacon", job_target + Vector3.UP * 1.2, Vector3(2.2, 2.2, 2.2), Color(0.05, 0.72, 1.0))

func _open_careers() -> void:
	if is_instance_valid(career_panel):
		career_panel.queue_free()
	career_panel = PopupPanel.new()
	var frame := PanelContainer.new()
	frame.custom_minimum_size = Vector2(500, 560)
	career_panel.add_child(frame)
	var layout := VBoxContainer.new()
	layout.add_theme_constant_override("separation", 8)
	frame.add_child(layout)
	var heading := Label.new()
	heading.text = "NEXO CITY CAREERS  |  CASH: $%d" % money
	heading.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	heading.add_theme_font_size_override("font_size", 22)
	layout.add_child(heading)
	var hint := Label.new()
	hint.text = "Unlock a career, then select it again to complete a work order."
	hint.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	layout.add_child(hint)
	var scroll := ScrollContainer.new()
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	layout.add_child(scroll)
	var choices := VBoxContainer.new()
	choices.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(choices)
	for i in range(CAREER_NAMES.size()):
		var b := Button.new()
		var state := "OWNED" if owned_careers[i] else "UNLOCK"
		b.text = "%s  |  %s  |  $%d to unlock  |  +$%d per task" % [state, CAREER_NAMES[i], CAREER_COSTS[i], CAREER_REWARDS[i]]
		b.custom_minimum_size.y = 48
		b.pressed.connect(_select_career.bind(i))
		choices.add_child(b)
	var close := Button.new()
	close.text = "CLOSE"
	close.pressed.connect(career_panel.hide)
	layout.add_child(close)
	add_child(career_panel)
	career_panel.popup_centered(Vector2i(520, 580))

func _select_career(index: int) -> void:
	selected_career = index
	if not owned_careers[index]:
		if money < CAREER_COSTS[index]:
			_show_message("Not enough money to unlock this career.")
			return
		money -= CAREER_COSTS[index]
		owned_careers[index] = true
		_save_game()
		_update_hud()
		_show_message(CAREER_NAMES[index] + " unlocked. Press WORK to earn.")
		return
	if work_cooldown > 0.0:
		_show_message("Work order cooldown: %.0f sec" % work_cooldown)
		return
	money += CAREER_REWARDS[index]
	work_cooldown = 15.0
	_save_game()
	_update_hud()
	_show_message("%s task completed: +$%d" % [CAREER_NAMES[index], CAREER_REWARDS[index]])

func _refuel() -> void:
	var target := active_vehicle if driving else null
	if target == null:
		var best := 12.0
		for entry in vehicles:
			var v: CharacterBody3D = entry.node
			var d := player.global_position.distance_to(v.global_position)
			if d < best:
				best = d
				target = v
	if target == null or target.global_position.distance_to(Vector3(18,0,36)) > 16.0:
		_show_message("Bring a vehicle to the NEXO fuel station.")
		return
	var missing := float(target.get_meta("capacity")) - float(target.get_meta("fuel"))
	var cost := ceili(missing * 2.0)
	if missing < 0.5:
		_show_message("Tank is already full.")
	elif money < cost:
		_show_message("You need $%d to refuel." % cost)
	else:
		money -= cost
		target.set_meta("fuel", float(target.get_meta("capacity")))
		_save_game()
		_update_hud()
		_show_message("Refueled %s for $%d." % [target.get_meta("title"), cost])

func _update_hud() -> void:
	if cash_label:
		cash_label.text = "NEXO  |  $%d" % money
	if hud:
		hud.text = "Hunger %d%%   Water %d%%   Energy %d%%   Health %d%%" % [int(hunger), int(thirst), int(rest), int(health)]
	if fuel_label and not driving:
		fuel_label.text = "FUEL  Enter a vehicle"

func _show_message(value: String) -> void:
	if status:
		status.text = value
		message_timer = 5.0

func _box(title: String, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = size
	var node := MeshInstance3D.new()
	node.name = title
	node.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	node.material_override = mat
	node.position = pos
	add_child(node)
	var body := StaticBody3D.new()
	body.name = title + " Collider"
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	collision.shape = shape
	body.add_child(collision)
	body.position = pos
	add_child(body)
	return node

func _sphere(title: String, pos: Vector3, scale: Vector3, color: Color) -> MeshInstance3D:
	var mesh := SphereMesh.new()
	mesh.radius = 0.5
	mesh.height = 1.0
	var node := MeshInstance3D.new()
	node.name = title
	node.mesh = mesh
	node.scale = scale
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.emission_enabled = true
	mat.emission = color
	node.material_override = mat
	node.position = pos
	add_child(node)
	return node

func _save_game() -> void:
	var cfg := ConfigFile.new()
	cfg.set_value("player", "money", money)
	cfg.set_value("player", "hunger", hunger)
	cfg.set_value("player", "thirst", thirst)
	cfg.set_value("player", "rest", rest)
	cfg.set_value("player", "health", health)
	cfg.set_value("player", "position", (active_vehicle if driving else player).global_position)
	cfg.set_value("careers", "owned", owned_careers)
	var fuel_data := {}
	for entry in vehicles:
		var v: CharacterBody3D = entry.node
		fuel_data[str(v.get_meta("title"))] = v.get_meta("fuel")
	cfg.set_value("vehicles", "fuel_data", fuel_data)
	cfg.save(SAVE_PATH)

func _load_save() -> void:
	var cfg := ConfigFile.new()
	if cfg.load(SAVE_PATH) != OK:
		return
	money = int(cfg.get_value("player", "money", 500))
	hunger = float(cfg.get_value("player", "hunger", 100.0))
	thirst = float(cfg.get_value("player", "thirst", 100.0))
	rest = float(cfg.get_value("player", "rest", 100.0))
	health = float(cfg.get_value("player", "health", 100.0))
	var saved = cfg.get_value("player", "position", Vector3(4,0,-14))
	if saved is Vector3:
		saved_position = saved
	var saved_careers: Array = cfg.get_value("careers", "owned", [])
	owned_careers.clear()
	for i in range(CAREER_NAMES.size()):
		owned_careers.append(bool(saved_careers[i]) if i < saved_careers.size() else false)
	saved_fuel_data = cfg.get_value("vehicles", "fuel_data", {})

func _input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed:
		if event.keycode == KEY_E:
			_toggle_vehicle()
		elif event.keycode == KEY_J:
			_start_job()
		elif event.keycode == KEY_C:
			_open_careers()
		elif event.keycode == KEY_F:
			_refuel()
	if event is InputEventScreenTouch:
		if event.pressed:
			if event.position.x < get_viewport().get_visible_rect().size.x * 0.42:
				touch_move_id = event.index
				joystick_origin = event.position
				touch_move = Vector2.ZERO
			else:
				touch_look_id = event.index
				last_touch = event.position
		else:
			if event.index == touch_move_id:
				touch_move_id = -1
				touch_move = Vector2.ZERO
				move_axis = Vector2.ZERO
			if event.index == touch_look_id:
				touch_look_id = -1
				look_axis = 0.0
	if event is InputEventScreenDrag:
		if event.index == touch_move_id:
			touch_move = ((event.position - joystick_origin) / 78.0).limit_length(1.0)
			move_axis = touch_move
		elif event.index == touch_look_id:
			camera_pivot.rotation.y -= event.relative.x * 0.006
			if camera_pivot.get_child_count() > 0:
				var cam := camera_pivot.get_child(0) as Camera3D
				cam.rotation.x = clampf(cam.rotation.x - event.relative.y * 0.004, -0.65, 0.25)
