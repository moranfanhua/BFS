shader_type canvas_item;

uniform float amount : hint_range(0, 1) = 1.0;
uniform bool from_top = false;

void fragment() {
	float coordinate = from_top ? UV.y : UV.x;
	COLOR.a *= float(coordinate < amount);
}
