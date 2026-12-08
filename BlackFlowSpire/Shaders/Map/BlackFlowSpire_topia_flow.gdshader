shader_type canvas_item;
render_mode unshaded;

uniform sampler2D flow_texture : repeat_enable, filter_linear;
uniform sampler2D dissolve_mask : repeat_enable, filter_linear;
uniform vec2 flow_speed = vec2(0.08, -0.12);
uniform float disturb_strength = 0.035;
uniform float dissolve_amount = 0.18;
uniform float dissolve_softness = 0.35;
uniform float edge_boost = 0.25;
uniform bool animate = true;

void fragment() {
	float t = animate ? TIME : 0.45;
	vec2 flow_uv = UV + flow_speed * t;
	vec2 flow = texture(flow_texture, flow_uv).rg * 2.0 - 1.0;
	vec2 distorted_uv = clamp(UV + flow * disturb_strength, vec2(0.001), vec2(0.999));
	vec4 base = texture(TEXTURE, distorted_uv) * COLOR;
	float mask = texture(dissolve_mask, UV + flow_speed * t * 0.5).r;
	float fade = smoothstep(dissolve_amount, dissolve_amount + dissolve_softness, mask);
	float edge = (1.0 - fade) * smoothstep(dissolve_amount * 0.6, dissolve_amount + 0.08, mask);
	base.rgb += COLOR.rgb * edge * edge_boost;
	base.a *= mix(0.65, 1.0, fade);
	COLOR = base;
}
