shader_type canvas_item;

uniform sampler2D wipe_mask : filter_linear, repeat_disable;
uniform float progress : hint_range(0, 1) = 0.304;

void fragment() {
	float mask = texture(wipe_mask, UV * 0.7 + vec2(0.15)).r;
	float threshold = progress * 2.0 - 1.0;
	COLOR = vec4(0.0, 0.0, 0.0, smoothstep(threshold, threshold + 0.5, mask));
}
