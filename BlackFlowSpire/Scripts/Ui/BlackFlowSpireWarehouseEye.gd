extends Control

const ART := "res://BlackFlowSpire/Images/Ui/Warehouse/eye-%s.png"
const LAYERS := ["bg", "ball", "iris", "frame"]
const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")
var _phase := 0.0
var _overloaded := false
var _recovery: Tween
var _old_layers: Array[TextureRect] = []
@onready var _layers: Array[TextureRect] = [$Background, $Ball, $Iris, $Frame]

func bind_box(icon: String, overloaded: bool) -> void:
	if _overloaded != overloaded:
		_finish_recovery()
		if _overloaded: _play_recovery()
		_overloaded = overloaded
		for index in _layers.size():
			_layers[index].texture = load(ART % (LAYERS[index] + ("-overflow" if overloaded else "")))
	var has_item := not icon.is_empty()
	$Item.visible = has_item
	if has_item:
		$Item.texture = load("res://BlackFlowSpire/Images/Parts/%s.png" % icon)
		if not $AnimationPlayer.is_playing(): $AnimationPlayer.play("item_float")
	else:
		$AnimationPlayer.stop()

func _play_recovery() -> void:
	var clips: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/Presentation/warehouse.json"))
	var clip: Dictionary = clips.warehouse_eye_overtonormal
	for layer in _layers:
		var previous := layer.duplicate() as TextureRect
		add_child(previous)
		move_child(previous, layer.get_index() + 1)
		_old_layers.append(previous)
	$RecoveryFlash.show()
	_sample_recovery(0.0, clip)
	_recovery = create_tween()
	_recovery.tween_method(_sample_recovery.bind(clip), 0.0, clip.last_key_time, clip.last_key_time)
	_recovery.tween_callback(_clear_previous_layers)

func _sample_recovery(time: float, clip: Dictionary) -> void:
	var flash := Color.WHITE
	for track: Dictionary in clip.tracks:
		var value := float(Curves.sample(track, time))
		match track.path:
			"part_overflow/group_eyes":
				for index in range(1, _old_layers.size()):
					_old_layers[index].self_modulate.a = value
			"part_overflow/group_bg": _old_layers[0].self_modulate.a = value
			"part_normal/group_eyes":
				for index in range(1, _layers.size()):
					_layers[index].self_modulate.a = value
			"part_normal/group_bg/dot": $Specks.self_modulate.a = value
			"eye_change":
				var channel := "rgba".find(track.attribute.right(1))
				if channel >= 0: flash[channel] = value
				elif track.attribute == "m_IsActive": $RecoveryFlash.visible = value > 0.5
	$RecoveryFlash.modulate = flash

func _clear_previous_layers() -> void:
	for layer in _old_layers:
		layer.hide()
		layer.queue_free()
	_old_layers.clear()
	$RecoveryFlash.hide()

func _finish_recovery() -> void:
	if _recovery: _recovery.kill()
	_clear_previous_layers()
	for layer in _layers:
		layer.self_modulate.a = 1.0
	$Specks.self_modulate.a = 1.0

func _process(delta: float) -> void:
	if not is_visible_in_tree(): return
	_phase = fmod(_phase + delta, TAU)
	$Iris.modulate.a = 0.85 + 0.15 * sin(_phase)
	$Specks.modulate.a = 0.25 + 0.12 * sin(_phase * 0.7)
	$SpecksNear.modulate.a = 0.32 + 0.1 * cos(_phase * 0.65)
	$DownGlow.modulate.a = 0.35 + 0.1 * sin(_phase * 0.55)
