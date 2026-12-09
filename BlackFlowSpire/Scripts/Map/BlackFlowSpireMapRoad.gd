extends ColorRect

var _grow_tween: Tween
var _route_tween: Tween
var _selected := false
var _weather_kind := 0
var _active_branch: Node = null

func _ready() -> void:
	material = material.duplicate()
	$Route.material = $Route.material.duplicate()
	for branch in _weather_branches():
		for child in branch.get_children():
			if child is CanvasItem and child.material != null:
				child.material = child.material.duplicate()
	material.set_shader_parameter("grow_b", 1.0)
	_grow_tween = create_tween()
	_grow_tween.tween_method(_grow, 0.0, 0.5, 0.5)

func _weather_branches() -> Array[Control]:
	return [$BadWeather, $GoodWeatherVertical, $GoodWeatherHorizon]

func _branch_for(weather_kind: int) -> Control:
	if weather_kind == 2:
		return $BadWeather
	if weather_kind == 1:
		return $GoodWeatherHorizon if absf(sin(rotation)) > absf(cos(rotation)) else $GoodWeatherVertical
	return $Route

func configure(is_passable: bool, shape_index: int, phase: float) -> void:
	set_passable(is_passable)
	material.set_shader_parameter("flow_phase", phase)
	material.set_shader_parameter("shape_texture", load("res://BlackFlowSpire/Images/Map/Roads/lava_line_%d.png" % shape_index))

func set_passable(is_passable: bool) -> void:
	material.set_shader_parameter("passable", is_passable)

# Original blue control-channel keys and Hermite slopes from grid_zone_line_grow_anim.
func _grow(time: float) -> void:
	var a := Vector3(0.0, 1.0, 0.0)
	var b := Vector3(0.16666667, 0.87577337, -0.99381304)
	var c := Vector3(0.5, 0.43921569, 0.0)
	if time > b.x: a = b; b = c
	var duration := b.x - a.x
	var f := clampf((time - a.x) / duration, 0.0, 1.0)
	var value := (2 * f * f * f - 3 * f * f + 1) * a.y + (f * f * f - 2 * f * f + f) * duration * a.z + (-2 * f * f * f + 3 * f * f) * b.y + (f * f * f - f * f) * duration * b.z
	material.set_shader_parameter("grow_b", value)

func _reset_branch(branch: Control) -> void:
	if branch == $Route:
		branch.material.set_shader_parameter("opacity", 0.0)
		branch.material.set_shader_parameter("threshold", 1.0)
		return
	branch.visible = false
	for child in branch.get_children():
		if child is CanvasItem and child.material is ShaderMaterial:
			child.material.set_shader_parameter("opacity", 0.0)
			child.material.set_shader_parameter("threshold_one", 1.0)

func set_selected(selected: bool, weather_kind: int = 0) -> void:
	if selected == _selected and weather_kind == _weather_kind:
		return
	_selected = selected
	_weather_kind = weather_kind
	if _route_tween:
		_route_tween.kill()

	var target := _branch_for(weather_kind) if selected else (_active_branch as Control)
	if target == null:
		target = $Route

	if selected:
		for other in [$Route, $BadWeather, $GoodWeatherVertical, $GoodWeatherHorizon]:
			if other != target:
				_reset_branch(other)
		_active_branch = target
		target.visible = true

	_route_tween = create_tween().set_parallel(true)
	if target == $Route:
		$Route.material.set_shader_parameter("weather_tint", Color(1.0, 1.0, 1.0, 1.0))
		_route_tween.tween_property($Route.material, "shader_parameter/opacity", 1.0 if selected else 0.0, 0.15 if selected else 0.2)
		_route_tween.tween_property($Route.material, "shader_parameter/threshold", 0.348 if selected else 1.0, 0.5 if selected else 0.2).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	else:
		var is_good_vert := target == $GoodWeatherVertical
		for child in target.get_children():
			if not (child is CanvasItem and child.material is ShaderMaterial):
				continue
			var mat := child.material as ShaderMaterial
			var is_add := child.name == "Add" or child.name == "ArrowAdd" or (target == $GoodWeatherHorizon and child.name == "Bg")
			if selected:
				mat.set_shader_parameter("opacity", 0.0)
				mat.set_shader_parameter("threshold_one", 1.0)
				var opacity_delay := 0.133 if is_add else 0.0
				var opacity_dur := 0.367 if is_add else 0.15
				_route_tween.tween_property(mat, "shader_parameter/opacity", 1.0, opacity_dur).set_delay(opacity_delay)
				_route_tween.tween_property(mat, "shader_parameter/threshold_one", 0.348, 0.333).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
				if is_good_vert and child.name == "Bg":
					mat.set_shader_parameter("threshold_two", 0.156)
					_route_tween.tween_property(mat, "shader_parameter/threshold_two", 0.621, 0.5)
			else:
				_route_tween.tween_property(mat, "shader_parameter/opacity", 0.0, 0.2)
				_route_tween.tween_property(mat, "shader_parameter/threshold_one", 1.0, 0.2).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
		if not selected:
			_route_tween.chain().tween_callback(func():
				if not _selected:
					target.visible = false
					_active_branch = null
			)

func freeze_preview(time: float, selected: bool, weather_kind: int = 0) -> void:
	if _grow_tween: _grow_tween.kill()
	if _route_tween: _route_tween.kill()
	material.set_shader_parameter("animate", false)
	material.set_shader_parameter("preview_time", time)
	material.set_shader_parameter("grow_b", 0.43921569)
	for other in [$Route, $BadWeather, $GoodWeatherVertical, $GoodWeatherHorizon]:
		_reset_branch(other)
	var target := _branch_for(weather_kind)
	if target == $Route:
		$Route.visible = true
		$Route.material.set_shader_parameter("opacity", 1.0 if selected else 0.0)
		$Route.material.set_shader_parameter("threshold", 0.348 if selected else 1.0)
	else:
		target.visible = selected
		for child in target.get_children():
			if child is CanvasItem and child.material is ShaderMaterial:
				var mat := child.material as ShaderMaterial
				mat.set_shader_parameter("animate", false)
				mat.set_shader_parameter("preview_time", time)
				mat.set_shader_parameter("opacity", 1.0 if selected else 0.0)
				mat.set_shader_parameter("threshold_one", 0.348 if selected else 1.0)
				if target == $GoodWeatherVertical and child.name == "Bg":
					mat.set_shader_parameter("threshold_two", 0.621)
