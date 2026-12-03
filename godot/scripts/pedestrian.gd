extends CharacterBody3D

func _physics_process(delta: float) -> void:
	var route: Array = get_meta("route")
	if route.size() < 2:
		return
	var index := int(get_meta("target_index"))
	var target: Vector3 = route[index]
	var direction := target - global_position
	direction.y = 0.0
	if direction.length() < 0.6:
		index = 0 if index == 1 else 1
		set_meta("target_index", index)
		return
	velocity = direction.normalized() * float(get_meta("speed"))
	move_and_slide()
	look_at(global_position + direction.normalized(), Vector3.UP)
