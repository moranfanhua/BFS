extends Control

const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")
const WEATHER_NODES := {
	"group_main": "GroupMain",
	"group_main/image_icon": "GroupMain/ImageIcon",
	"group_main/fx_front": "GroupMain/FxFront",
	"group_main/bg": "GroupMain/Bg",
	"group_main/glow": "GroupMain/Glow",
	"group_climate": "GroupClimate",
	"text_desc": "TextDesc",
}
const TREEHOLE_NODES := {
	"root_icon": "RootIcon",
	"root_icon/icon_glow": "RootIcon/IconGlow",
	"root_bg/matte_red": "RootBg/MatteRed",
	"root_bg/matte_bg": "RootBg/MatteBg",
	"root_bg/down": "RootBg/Down",
	"root_bg/down/down_glow": "RootBg/Down/DownGlow",
	"root_bg/mid": "RootBg/Mid",
	"root_bg/mid/mid_glow": "RootBg/Mid/MidGlow",
	"fx_front": "FxFront",
	"text_desc": "TextDesc",
}

var _playback: Tween

func play_bad(main_tex: Texture2D, sub_tex: Texture2D, desc: String) -> Tween:
	return _play_weather($GroupWeatherBad, "rl6_trans_weather_bad", main_tex, sub_tex, desc)

func play_good(main_tex: Texture2D, sub_tex: Texture2D, desc: String) -> Tween:
	return _play_weather($GroupWeatherGood, "rl6_trans_weather_good", main_tex, sub_tex, desc)

func _play_weather(group: Control, clip: String, main_tex: Texture2D, sub_tex: Texture2D, desc: String) -> Tween:
	group.get_node("GroupMain/ImageIcon").texture = main_tex
	group.get_node("GroupClimate/ImageClimate").texture = sub_tex
	group.get_node("GroupClimate").visible = sub_tex != null
	group.get_node("TextDesc").text = desc
	return _play(group, clip, WEATHER_NODES)

func play_treehole(variation_tex: Texture2D, desc: String) -> Tween:
	$GroupTreehole/RootIcon/ImageIcon.texture = variation_tex
	$GroupTreehole/TextDesc.text = desc
	return _play($GroupTreehole, "rl6_trans_treehole", TREEHOLE_NODES)

func _play(group: Control, name: String, paths: Dictionary) -> Tween:
	if _playback: _playback.kill()
	for panel in [$GroupWeatherBad, $GroupWeatherGood, $GroupTreehole]:
		panel.visible = panel == group
	var clips: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/Presentation/zone-transition.json"))
	var clip: Dictionary = clips[name]
	var bindings: Array = []
	for track: Dictionary in clip.tracks:
		# The port combines the separate weather-level label into TextDesc.
		if not paths.has(track.path): continue
		var node := group.get_node(paths[track.path]) as Control
		bindings.append([node, track, node.position.y, node.modulate])
	var length := float(clip.last_key_time)
	if not is_inside_tree():
		_sample(length, bindings)
		return null
	_sample(0.0, bindings)
	_playback = create_tween().set_ignore_time_scale()
	_playback.tween_method(_sample.bind(bindings), 0.0, length, length)
	return _playback

func _sample(at: float, bindings: Array) -> void:
	for binding in bindings:
		var node: Control = binding[0]
		var track: Dictionary = binding[1]
		var value: Variant = Curves.sample(track, at)
		match track.attribute:
			"m_ScaleCurves": node.scale = Vector2(value.x, value.y)
			"m_Alpha", "m_Color.a": node.modulate.a = clampf(float(value), 0.0, 1.0)
			"m_IsActive": node.visible = at >= float(track.keys[0].time) and float(value) > 0.5
			"m_AnchoredPosition.y":
				node.position.y = float(binding[2]) - float(value) + float(track.keys[-1].value)
			_:
				var color := node.modulate
				var base: Color = binding[3]
				var channel := "rgb".find(track.attribute.right(1))
				if channel < 0: continue
				color[channel] = clampf(base[channel] * float(value) / maxf(float(track.keys[0].value), 0.01), 0.0, 1.0)
				node.modulate = color
