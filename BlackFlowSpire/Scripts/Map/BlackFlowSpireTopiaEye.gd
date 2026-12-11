extends Control

const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")
var _elapsed := 0.0
var _clip: Dictionary
@onready var _main: TextureRect = $Main
@onready var _main_red: TextureRect = $MainRed

func _ready() -> void:
	var clips: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/Presentation/map.json"))
	_clip = clips.rl06_zone_bad_weather_eye_loop
	_main.material = _main.material.duplicate()
	_main_red.material = _main_red.material.duplicate()

func _process(delta: float) -> void:
	if not is_visible_in_tree(): return
	_elapsed = fmod(_elapsed + delta, float(_clip.last_key_time))
	for track: Dictionary in _clip.tracks:
		var graphic := _main if track.path == "main" else _main_red
		var value := float(Curves.sample(track, _elapsed))
		if track.attribute == "m_Color.b":
			graphic.material.set_shader_parameter("dissolve_amount", 1.0 - value)
		elif track.attribute == "m_Color.a":
			graphic.modulate.a = value
