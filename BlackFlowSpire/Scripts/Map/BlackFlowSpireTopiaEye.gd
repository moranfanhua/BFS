extends Control

var _elapsed := 0.0
@onready var _main: TextureRect = $Main
@onready var _main_red: TextureRect = $MainRed

func _process(delta: float) -> void:
	_elapsed += delta
	# Mirror rl06_zone_bad_weather_eye_loop (4.05s cycle): gentle pulse + slight offset breathing.
	var phase := (_elapsed / 4.05) * TAU
	var pulse := 0.5 + 0.5 * sin(phase)
	var s := lerpf(0.95, 1.06, pulse)
	scale = Vector2.ONE * s
	_main.modulate.a = lerpf(0.78, 1.0, pulse)
	_main_red.modulate.a = lerpf(0.28, 0.58, 1.0 - pulse)
