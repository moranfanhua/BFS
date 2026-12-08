extends Control

const DESIGN_SIZE := Vector2(1422.222222, 800.0)

func _ready() -> void:
	resized.connect(_layout)
	_layout()

func _layout() -> void:
	var factor := minf(size.x / DESIGN_SIZE.x, size.y / DESIGN_SIZE.y)
	if factor <= 0.0:
		return
	$Canvas.scale = Vector2.ONE * factor
	$Canvas.size = size / factor

func play_notice(main_texture: Texture2D, sub_texture: Texture2D, message: String) -> void:
	var banner: Control = $Canvas/Banner
	$Canvas/Banner/MainIcon.texture = main_texture
	$Canvas/Banner/MainIcon.visible = main_texture != null
	$Canvas/Banner/SubIcon.texture = sub_texture
	$Canvas/Banner/SubIcon.visible = sub_texture != null
	$Canvas/Banner/TextInfo.text = "[center]" + message + "[/center]"
	banner.modulate.a = 0.0
	var base_y := banner.offset_top
	banner.offset_top = base_y - 16.0
	if not is_inside_tree():
		return
	var tween := create_tween()
	tween.set_parallel(true)
	tween.tween_property(banner, "modulate:a", 1.0, 0.35).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	tween.tween_property(banner, "offset_top", base_y, 0.35).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	tween.set_parallel(false)
	tween.tween_interval(3.4)
	tween.tween_property(banner, "modulate:a", 0.0, 0.7).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN)
	tween.tween_callback(queue_free)
