@tool
extends Control

const PANEL_SIZE := Vector2(961, 574)
const Curves = preload("res://BlackFlowSpire/Scripts/Map/BlackFlowSpireMarkerAnimation.gd")
const INFO_NODES := ["Background", "Roots", "Light", "Plants", "Specks", "Evolve", "Dust", "CategoryDust",
	"Icon", "Category", "CategoryIcon", "CategoryGlow", "Title", "NameBackdrop", "Description",
	"DescriptionBackdrop", "Price", "Uses", "LeafLeft", "LeafRight"]
var _entrance: Tween
var _switch: Tween
var _actions: Tween
var _clips: Dictionary
var _info_positions: Dictionary
var _button_positions: Dictionary

func _ready() -> void:
	resized.connect(_layout)
	visibility_changed.connect(_reset_when_hidden)
	_clips = JSON.parse_string(FileAccess.get_file_as_string("res://BlackFlowSpire/Data/Presentation/warehouse.json"))
	for path in INFO_NODES:
		var item: Variant = $Panel.get_node(path)
		_info_positions[item] = [item.position, item.scale, item.modulate]
	for item in [$Panel/Actions, $Panel/Previous, $Panel/Next]:
		_button_positions[item] = item.position
	_layout()

func _layout() -> void:
	var factor := minf(size.x / 1422.222222, size.y / 800.0)
	$Panel.scale = Vector2.ONE * factor
	$Panel.position = (size - PANEL_SIZE * factor) / 2.0
	$Backdrop.position = Vector2.ZERO
	$Backdrop.size = Vector2(size.x, maxf(1, size.y - 84 * factor))

func bind_part(title: String, description: String, icon: String, category: String, uses: int, maximum: int,
		loaded: bool, value: int, category_title: String = "", uses_text: String = "", flavor: String = "") -> void:
	$Panel/Title.text = title
	$Panel/Category.text = category_title
	$Panel/Description.text = description if flavor.is_empty() else description + "\n\n[color=#a6a6a6][i]" + flavor + "[/i][/color]"
	$Panel/Price/Amount.text = str(value)
	$Panel/Icon.bind_part(icon, category, uses, maximum, loaded)
	$Panel/CategoryIcon.texture = $Panel/Icon/Type.texture
	$Panel/Icon/Type.hide()
	$Panel/Icon/Uses.hide()
	$Panel/Uses.visible = maximum > 0
	$Panel/Uses/Text.text = uses_text
	$Panel/CategoryGlow.visible = category == "processed"
	$Panel/Actions/Equip/Background.texture = load("res://BlackFlowSpire/Images/Ui/Warehouse/unequip.png" if loaded else "res://BlackFlowSpire/Images/Ui/Warehouse/equip.png")

func enter() -> void:
	_restore_animation_state()
	var clip: Dictionary = _clips.rl06_module_detail_in
	var bg := "panel_info/detail_card_container/group_bg/"
	var paths := {
		"": [$Panel], "img_black_bkg": [$Backdrop],
		bg + "bg": [$Panel/Background], bg + "root": [$Panel/Roots],
		bg + "bg_show_color": [$Panel/Light], bg + "evolve": [$Panel/Evolve],
		bg + "ui_particle": [$Panel/Dust, $Panel/CategoryDust, $Panel/Specks],
		bg + "right_doc": [$Panel/Plants],
		bg + "group_leaf/left": [$Panel/LeafLeft], bg + "group_leaf/right": [$Panel/LeafRight],
		"panel_info/detail_card_container/module_detail_container":
			[$Panel/Icon, $Panel/Category, $Panel/CategoryIcon, $Panel/CategoryGlow, $Panel/Title,
			 $Panel/NameBackdrop, $Panel/Description, $Panel/DescriptionBackdrop, $Panel/Price, $Panel/Uses],
		"panel_btn": [$Panel/Actions], "panel_next_btn": [$Panel/Next], "panel_prev_btn": [$Panel/Previous],
	}
	var bindings: Array = []
	for track: Dictionary in clip.tracks:
		for node: Variant in paths.get(track.path, []):
			bindings.append([node, track, node.position, node.self_modulate])
	_entrance = create_tween()
	_entrance.tween_method(_sample_entrance.bind(bindings), 0.0, clip.last_key_time, clip.last_key_time)
	_sample_entrance(0.0, bindings)

func _sample_entrance(time: float, bindings: Array) -> void:
	for binding in bindings:
		var node: Variant = binding[0]
		var track: Dictionary = binding[1]
		var value: Variant = Curves.sample(track, time)
		match track.attribute:
			"m_ScaleCurves": node.scale = Vector2(value.x, value.y)
			"m_Alpha": node.modulate.a = float(value)
			"m_Color.a": node.self_modulate.a = float(binding[3].a) * float(value)
			"m_AnchoredPosition.x": node.position.x = binding[2].x + float(value) - float(track.keys[-1].value)
			"m_AnchoredPosition.y": node.position.y = binding[2].y - float(value) + float(track.keys[-1].value)

func is_switching() -> bool:
	return _switch != null and _switch.is_running()

func switch_part(direction: int, update: Callable) -> void:
	if is_switching(): return
	_restore_animation_state()
	var prefix := "rl06_module_detail_info_%s_" % ("next" if direction > 0 else "prev")
	var leave: Dictionary = _clips[prefix + "hide"]
	var enter_clip: Dictionary = _clips[prefix + "show"]
	_switch = create_tween()
	_switch.tween_method(_sample_switch.bind(leave), 0.0, leave.last_key_time, leave.last_key_time)
	_switch.tween_callback(update)
	_switch.tween_method(_sample_switch.bind(enter_clip), 0.0, enter_clip.last_key_time, enter_clip.last_key_time)

func _sample_switch(time: float, clip: Dictionary) -> void:
	var shift := 0.0
	var zoom := 1.0
	var alpha := 1.0
	for track: Dictionary in clip.tracks:
		var value: Variant = Curves.sample(track, time)
		match track.attribute:
			"m_AnchoredPosition.x": shift = float(value)
			"m_ScaleCurves": zoom = float(value.x)
			"m_Alpha": alpha = float(value)
	for item: Variant in _info_positions:
		var origin: Array = _info_positions[item]
		item.position = PANEL_SIZE / 2.0 + (Vector2(origin[0]) - PANEL_SIZE / 2.0) * zoom + Vector2(shift, 0.0)
		item.scale = Vector2(origin[1]) * zoom
		item.modulate.a = alpha * float(origin[2].a)

func layout_actions(animate: bool) -> void:
	var discard := $Panel/Actions/Discard as Button
	var target := 227.0 if $Panel/Actions/Equip.visible else (PANEL_SIZE.x - discard.size.x) / 2.0
	if _actions: _actions.kill()
	if animate and not is_equal_approx(discard.position.x, target):
		var equip := $Panel/Actions/Equip as Button
		var clip: Dictionary = _clips.rl06_module_detail_use_btn_switchtween
		var from := discard.position.x
		var flip := equip.visible
		var length := float(clip.last_key_time)
		_actions = create_tween()
		_actions.tween_method(func(time: float) -> void:
			var alpha := float(Curves.sample(clip.tracks[1], time))
			var x := float(Curves.sample(clip.tracks[2], time))
			var shift := clampf(inverse_lerp(128.875, 305.25, x), 0.0, 1.0)
			discard.modulate.a = alpha
			discard.position.x = lerpf(from, target, 1.0 - shift if flip else shift)
			equip.modulate.a = float(Curves.sample(clip.tracks[0], time))
		, length if flip else 0.0, 0.0 if flip else length, length)
	else:
		discard.position.x = target
		discard.modulate.a = 1.0
		$Panel/Actions/Equip.modulate.a = 1.0

func _reset_when_hidden() -> void:
	if not is_visible_in_tree():
		_restore_animation_state()

func _restore_animation_state() -> void:
	if _entrance: _entrance.kill()
	if _switch: _switch.kill()
	if _actions: _actions.kill()
	for item: Variant in _info_positions:
		var origin: Array = _info_positions[item]
		item.position = origin[0]
		item.scale = origin[1]
		item.modulate = origin[2]
	for item: Control in _button_positions:
		item.position = _button_positions[item]
	$Backdrop.modulate.a = 1.0
	$Panel.modulate.a = 1.0
	for item in $Panel.get_children():
		if item is CanvasItem:
			item.self_modulate.a = 1.0
			if not item is TextureRect: item.modulate.a = 1.0
	$Panel/Actions.position.y = 384.0
	$Panel/LeafLeft.scale = Vector2.ONE
	$Panel/LeafRight.scale = Vector2.ONE
