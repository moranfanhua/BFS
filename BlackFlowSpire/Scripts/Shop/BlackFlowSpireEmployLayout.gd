@tool
extends Control

signal leave_transition_finished(show_confirm: bool)

const DESIGN_SIZE := Vector2(1280, 720)
const BACKGROUND_SIZE := Vector2(1560, 960)
const LEAVE_SLIDE := 96.0
const LEAVE_DURATION := 0.20

@onready var background: TextureRect = $Background
@onready var canvas: Control = $Canvas
@onready var leave: Button = $Canvas/Content/Leave
@onready var leave_layer: Control = $Canvas/LeaveLayer
@onready var confirm_leave: Button = $Canvas/LeaveLayer/Confirm
var _leave_tween: Tween
var _leave_position: Vector2

func _ready() -> void:
	_leave_position = confirm_leave.position
	resized.connect(_layout)
	_layout()

func _layout() -> void:
	var factor := minf(size.x / DESIGN_SIZE.x, size.y / DESIGN_SIZE.y)
	var background_factor := maxf(factor, maxf(size.x / BACKGROUND_SIZE.x, size.y / BACKGROUND_SIZE.y))
	background.size = BACKGROUND_SIZE * background_factor
	background.position = (size - background.size) * 0.5
	canvas.scale = Vector2.ONE * factor
	canvas.position = (size - DESIGN_SIZE * factor) * 0.5

func show_leave_confirmation(show_confirm: bool) -> void:
	if _leave_tween:
		_leave_tween.kill()
	if show_confirm and not leave_layer.visible:
		confirm_leave.position = _leave_position + Vector2(LEAVE_SLIDE, 0)
		confirm_leave.modulate.a = 0.0
	leave_layer.show()
	_leave_tween = create_tween().set_parallel(true)
	_leave_tween.tween_property(leave, "modulate:a", 0.0 if show_confirm else 1.0, LEAVE_DURATION)
	_leave_tween.tween_property(confirm_leave, "modulate:a", 1.0 if show_confirm else 0.0, LEAVE_DURATION)
	_leave_tween.tween_property(confirm_leave, "position:x",
		_leave_position.x if show_confirm else _leave_position.x + LEAVE_SLIDE,
		LEAVE_DURATION).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	_leave_tween.chain().tween_callback(_finish_leave_transition.bind(show_confirm))

func _finish_leave_transition(show_confirm: bool) -> void:
	_leave_tween = null
	if not show_confirm:
		leave_layer.hide()
	leave_transition_finished.emit(show_confirm)
