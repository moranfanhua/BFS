extends Control

func _ready() -> void:
	$PanelWeather/Hotspot.pressed.connect(_toggle_detail)
	$DetailBackdrop.pressed.connect(_close_detail)
	hide_weather()

func hide_weather() -> void:
	visible = false
	$PanelWeather.visible = false
	_close_detail()

func bind_node_weather(data: Dictionary) -> void:
	if not bool(data.get("affected", false)):
		hide_weather()
		return
	visible = true
	$PanelWeather.visible = true
	_close_detail()
	var is_positive := bool(data.get("is_positive", false))
	var is_eye := bool(data.get("is_eye", false))
	$PanelWeather/WeatherIconItem.call("bind_weather", data.get("main_icon"), data.get("sub_icon"), is_positive, is_eye)
	$PanelDetailWeather/Margin/VBox/TitleRow/TitleLabel.text = str(data.get("title", ""))
	$PanelDetailWeather/Margin/VBox/TitleRow/LevelBadge/LevelLabel.text = str(data.get("level", ""))
	$PanelDetailWeather/Margin/VBox/TagLabel.text = str(data.get("tag", ""))
	$PanelDetailWeather/Margin/VBox/EffectLabel.text = str(data.get("effect", ""))
	$PanelDetailWeather/Margin/VBox/RemoveHint.text = str(data.get("remove_hint", ""))
	$PanelDetailWeather/Margin/VBox/RemoveHint.visible = not is_positive and not is_eye
	$PanelDetailWeather/Margin/VBox/EyeBox.visible = is_eye
	$PanelDetailWeather/Margin/VBox/EyeBox/TextCol/NameBar/EyeName.text = str(data.get("eye_name", ""))
	$PanelDetailWeather/Margin/VBox/EyeBox/TextCol/EyeHint.text = str(data.get("eye_hint", ""))

func _toggle_detail() -> void:
	var open: bool = not $PanelDetailWeather.visible
	$PanelDetailWeather.visible = open
	$DetailBackdrop.visible = open

func _close_detail() -> void:
	$PanelDetailWeather.visible = false
	$DetailBackdrop.visible = false
