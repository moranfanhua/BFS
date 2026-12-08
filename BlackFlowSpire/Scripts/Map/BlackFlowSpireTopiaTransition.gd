extends Control

func play_bad(main_tex: Texture2D, sub_tex: Texture2D, desc: String) -> void:
	_hide_all()
	var group: Control = $GroupWeatherBad
	group.visible = true
	var main_group: Control = $GroupWeatherBad/GroupMain
	var icon: TextureRect = $GroupWeatherBad/GroupMain/ImageIcon
	var fx_front: TextureRect = $GroupWeatherBad/GroupMain/FxFront
	var climate: Control = $GroupWeatherBad/GroupClimate
	var climate_icon: TextureRect = $GroupWeatherBad/GroupClimate/ImageClimate
	var text_desc: Label = $GroupWeatherBad/TextDesc

	icon.texture = main_tex
	icon.visible = main_tex != null
	climate_icon.texture = sub_tex
	climate.visible = sub_tex != null
	text_desc.text = desc

	main_group.visible = false
	main_group.scale = Vector2(0.49, 0.49)
	icon.modulate.a = 0.0
	icon.scale = Vector2(0.59, 0.59)
	fx_front.modulate.a = 0.0
	fx_front.scale = Vector2(0.23, 0.23)
	climate.modulate.a = 0.0
	text_desc.modulate.a = 0.0

	if not is_inside_tree():
		main_group.visible = true
		main_group.scale = Vector2.ONE
		icon.modulate.a = 1.0
		icon.scale = Vector2.ONE
		climate.modulate.a = 1.0
		text_desc.modulate.a = 1.0
		return

	# rl6_trans_weather_bad (1.583s)
	var t_main := create_tween().set_ignore_time_scale()
	t_main.tween_interval(0.25)
	t_main.tween_callback(func() -> void: main_group.visible = true)
	t_main.tween_property(main_group, "scale", Vector2(0.79, 0.79), 0.167).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	t_main.tween_property(main_group, "scale", Vector2(0.95, 0.95), 0.333).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_main.tween_property(main_group, "scale", Vector2.ONE, 0.833).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)

	var t_icon := create_tween().set_ignore_time_scale()
	t_icon.tween_interval(0.417)
	t_icon.set_parallel(true)
	t_icon.tween_property(icon, "modulate:a", 1.0, 0.333).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_icon.tween_property(icon, "scale", Vector2.ONE, 1.083).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)

	var t_text := create_tween().set_ignore_time_scale()
	t_text.tween_interval(0.5)
	t_text.set_parallel(true)
	t_text.tween_property(text_desc, "modulate:a", 1.0, 0.667).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	if sub_tex != null:
		t_text.tween_property(climate, "modulate:a", 1.0, 0.667).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)

	var t_fx := create_tween().set_ignore_time_scale()
	t_fx.tween_interval(0.517)
	t_fx.set_parallel(true)
	t_fx.tween_property(fx_front, "modulate:a", 0.614, 0.1)
	t_fx.tween_property(fx_front, "scale", Vector2(1.14, 1.14), 0.2).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	t_fx.set_parallel(false)
	t_fx.set_parallel(true)
	t_fx.tween_property(fx_front, "modulate:a", 0.0, 0.733).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_fx.tween_property(fx_front, "scale", Vector2(1.48, 1.48), 0.733).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)

func play_good(main_tex: Texture2D, sub_tex: Texture2D, desc: String) -> void:
	_hide_all()
	var group: Control = $GroupWeatherGood
	group.visible = true
	var main_group: Control = $GroupWeatherGood/GroupMain
	var icon: TextureRect = $GroupWeatherGood/GroupMain/ImageIcon
	var fx_front: TextureRect = $GroupWeatherGood/GroupMain/FxFront
	var climate: Control = $GroupWeatherGood/GroupClimate
	var climate_icon: TextureRect = $GroupWeatherGood/GroupClimate/ImageClimate
	var text_desc: Label = $GroupWeatherGood/TextDesc

	icon.texture = main_tex
	icon.visible = main_tex != null
	climate_icon.texture = sub_tex
	climate.visible = sub_tex != null
	text_desc.text = desc

	main_group.visible = false
	main_group.scale = Vector2(0.49, 0.49)
	icon.modulate.a = 0.0
	icon.scale = Vector2(0.16, 0.16)
	fx_front.modulate.a = 0.0
	fx_front.scale = Vector2(0.23, 0.23)
	climate.modulate.a = 0.0
	text_desc.modulate.a = 0.0

	if not is_inside_tree():
		main_group.visible = true
		main_group.scale = Vector2.ONE
		icon.modulate.a = 1.0
		icon.scale = Vector2.ONE
		climate.modulate.a = 1.0
		text_desc.modulate.a = 1.0
		return

	# rl6_trans_weather_good (2.25s)
	var t_main := create_tween().set_ignore_time_scale()
	t_main.tween_interval(0.25)
	t_main.tween_callback(func() -> void: main_group.visible = true)
	t_main.tween_property(main_group, "scale", Vector2(0.79, 0.79), 0.167).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	t_main.tween_property(main_group, "scale", Vector2(0.95, 0.95), 0.333).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_main.tween_property(main_group, "scale", Vector2.ONE, 0.833).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)

	var t_icon := create_tween().set_ignore_time_scale()
	t_icon.tween_interval(0.417)
	t_icon.set_parallel(true)
	t_icon.tween_property(icon, "modulate:a", 1.0, 0.333).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_icon.tween_property(icon, "scale", Vector2.ONE, 0.666).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)

	var t_text := create_tween().set_ignore_time_scale()
	t_text.tween_interval(0.5)
	t_text.set_parallel(true)
	t_text.tween_property(text_desc, "modulate:a", 1.0, 0.667).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	if sub_tex != null:
		t_text.tween_property(climate, "modulate:a", 1.0, 0.667).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)

	var t_fx := create_tween().set_ignore_time_scale()
	t_fx.tween_interval(0.517)
	t_fx.set_parallel(true)
	t_fx.tween_property(fx_front, "modulate:a", 0.42, 0.1)
	t_fx.tween_property(fx_front, "scale", Vector2(1.14, 1.14), 0.2).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	t_fx.set_parallel(false)
	t_fx.set_parallel(true)
	t_fx.tween_property(fx_front, "modulate:a", 0.0, 0.733).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_fx.tween_property(fx_front, "scale", Vector2(1.48, 1.48), 0.733).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)

func play_treehole(variation_tex: Texture2D, desc: String) -> void:
	_hide_all()
	var group: Control = $GroupTreehole
	group.visible = true
	var matte_bg: TextureRect = $GroupTreehole/RootBg/MatteBg
	var matte_red: TextureRect = $GroupTreehole/RootBg/MatteRed
	var root_icon: Control = $GroupTreehole/RootIcon
	var icon: TextureRect = $GroupTreehole/RootIcon/ImageIcon
	var fx_front: TextureRect = $GroupTreehole/FxFront
	var text_desc: Label = $GroupTreehole/TextDesc

	icon.texture = variation_tex
	icon.visible = variation_tex != null
	text_desc.text = desc

	matte_bg.modulate.a = 0.0
	matte_red.scale = Vector2(0.37, 0.37)
	root_icon.modulate.a = 0.0
	root_icon.scale = Vector2(0.14, 0.14)
	fx_front.modulate.a = 0.0
	fx_front.scale = Vector2(0.5, 0.5)
	text_desc.modulate.a = 0.0
	var base_top := text_desc.offset_top
	text_desc.offset_top = base_top + 14.0

	if not is_inside_tree():
		matte_red.scale = Vector2.ONE
		root_icon.modulate.a = 1.0
		root_icon.scale = Vector2.ONE
		text_desc.modulate.a = 1.0
		text_desc.offset_top = base_top
		return

	# rl6_trans_treehole (2.00s)
	var t_matte := create_tween().set_ignore_time_scale()
	t_matte.tween_interval(0.25)
	t_matte.set_parallel(true)
	t_matte.tween_property(matte_red, "scale", Vector2(0.75, 0.75), 0.167).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	t_matte.tween_property($GroupTreehole/RootBg/Mid/MidGlow, "modulate", Color(0.55, 0.72, 0.61, 0.55), 0.317)
	t_matte.set_parallel(false)
	t_matte.set_parallel(true)
	t_matte.tween_property(matte_red, "scale", Vector2.ONE, 0.333).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_matte.tween_property($GroupTreehole/RootBg/Mid/MidGlow, "modulate", Color(0.45, 0.50, 0.97, 0.42), 0.516)
	t_matte.tween_property($GroupTreehole/RootBg/Down/DownGlow, "modulate", Color(0.45, 0.47, 0.94, 0.42), 0.75)

	var t_icon := create_tween().set_ignore_time_scale()
	t_icon.tween_interval(0.6)
	t_icon.set_parallel(true)
	t_icon.tween_property(root_icon, "modulate:a", 1.0, 0.617).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_icon.tween_property(root_icon, "scale", Vector2.ONE, 1.4).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	t_icon.tween_property(text_desc, "modulate:a", 1.0, 0.617).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_icon.tween_property(text_desc, "offset_top", base_top, 0.9).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)

	var t_fx := create_tween().set_ignore_time_scale()
	t_fx.tween_interval(0.6)
	t_fx.set_parallel(true)
	t_fx.tween_property(matte_bg, "modulate:a", 0.353, 0.2)
	t_fx.tween_property(fx_front, "modulate:a", 0.58, 0.2)
	t_fx.tween_property(fx_front, "scale", Vector2(1.16, 1.16), 0.2).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	t_fx.set_parallel(false)
	t_fx.set_parallel(true)
	t_fx.tween_property(matte_bg, "modulate:a", 0.0, 1.2).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_fx.tween_property(fx_front, "modulate:a", 0.0, 1.2).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	t_fx.tween_property(fx_front, "scale", Vector2(1.5, 1.5), 1.2).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)

func _hide_all() -> void:
	$GroupWeatherBad.visible = false
	$GroupWeatherGood.visible = false
	$GroupTreehole.visible = false
