extends Control

func bind_weather(main_texture: Texture2D, sub_texture: Texture2D, is_positive: bool, is_eye: bool) -> void:
	$WeatherIcon.visible = true
	$VariationIcon.visible = false
	$WeatherIcon/WeatherBg/GoodBg.visible = is_positive
	$WeatherIcon/WeatherBg/BadBg.visible = not is_positive
	$WeatherIcon/WeatherBg/BadBg/PanelBadCommon.visible = not is_positive and not is_eye
	$WeatherIcon/WeatherBg/BadBg/PanelBadEye.visible = not is_positive and is_eye
	$WeatherIcon/MainWeatherIcon.texture = main_texture
	$WeatherIcon/MainWeatherIcon.visible = main_texture != null
	$WeatherIcon/SubWeatherIcon.texture = sub_texture
	$WeatherIcon/SubWeatherIcon.visible = sub_texture != null

func bind_variation(variation_texture: Texture2D) -> void:
	$WeatherIcon.visible = false
	$VariationIcon.visible = true
	$VariationIcon/Icon.texture = variation_texture
	$VariationIcon/Icon.visible = variation_texture != null
