extends Control

const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")
const HIGHLIGHT_DURATION := 1.0

@export var marker_scale := 0.8
var _show: Dictionary
var _loop: Dictionary
var _highlight: Dictionary
var _time := 0.0
var _highlight_time := 0.0
var _highlight_active := true
var _tip_center: Vector2

func _ready() -> void:
	_show = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/MapMarkers/cursor_show.json"))
	_loop = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/MapMarkers/cursor_loop.json"))
	_highlight = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/MapMarkers/cursor_highlight.json"))
	$Artwork.scale = Vector2.ONE * marker_scale
	var person := $Artwork/panel_cursor/person_ctrl
	for name in ["body_drop", "body"]:
		var body := person.get_node("group_body/" + name) as ColorRect
		body.material = body.material.duplicate()
		body.material.set_shader_parameter("dark_body", body.get_meta("dark_body", false))
	for name in ["polar_light", "polar_wave"]:
		var polar := $Artwork/panel_cursor/group_highlight.get_node_or_null(name) as ColorRect
		if polar and polar.material:
			polar.material = polar.material.duplicate()
	_tip_center = $Artwork/panel_cursor/tip_ctrl/you_are_here.position
	play_show()

func play_show() -> void:
	_time = 0.0
	_highlight_time = 0.0
	_highlight_active = true
	_trigger_bubbles()
	seek_marker(0.0)

func play_highlight() -> void:
	_highlight_time = 0.0
	_highlight_active = true
	if not _highlight.is_empty():
		Curves.apply($Artwork, _highlight, 0.017)

func _trigger_bubbles() -> void:
	var fx := $Artwork/panel_cursor.get_node_or_null("ui_fx_show")
	if fx == null:
		return
	for child in fx.get_children():
		if child is CPUParticles2D:
			child.restart()
			child.emitting = true

func _process(delta: float) -> void:
	if _highlight_active:
		_highlight_time += delta
		if _highlight_time >= HIGHLIGHT_DURATION:
			_highlight_time = HIGHLIGHT_DURATION
			_highlight_active = false
	seek_marker(_time + delta)

func seek_marker(at: float) -> void:
	_time = at
	if not _show.is_empty():
		Curves.apply($Artwork, _show, minf(at, 1.5))
	if not _loop.is_empty():
		Curves.apply($Artwork/panel_cursor/person_ctrl, _loop, fmod(at, 5.0))
	if not _highlight.is_empty():
		Curves.apply($Artwork, _highlight, minf(_highlight_time, HIGHLIGHT_DURATION))
	# The source has a separate 2.5s yoyo tween from Unity Y=-4 to Y=4.
	var phase := fmod(at, 5.0) / 2.5
	var ratio := phase if phase <= 1.0 else 2.0 - phase
	var offset := lerpf(-4.0, 4.0, sin(ratio * PI / 2.0))
	$Artwork/panel_cursor/tip_ctrl/you_are_here.position = _tip_center + Vector2(0.0, -offset)

func freeze_preview(at: float, highlight_at: float = -1.0) -> void:
	set_process(false)
	_highlight_active = false
	_highlight_time = highlight_at if highlight_at >= 0.0 else minf(at, HIGHLIGHT_DURATION)
	seek_marker(at)
	for name in ["body_drop", "body"]:
		var body := get_node("Artwork/panel_cursor/person_ctrl/group_body/" + name) as ColorRect
		body.material.set_shader_parameter("animate", false)
		body.material.set_shader_parameter("preview_time", at)
	for name in ["polar_light", "polar_wave"]:
		var polar := $Artwork/panel_cursor/group_highlight.get_node_or_null(name) as ColorRect
		if polar and polar.material is ShaderMaterial:
			polar.material.set_shader_parameter("animate", false)
			polar.material.set_shader_parameter("preview_time", _highlight_time)
