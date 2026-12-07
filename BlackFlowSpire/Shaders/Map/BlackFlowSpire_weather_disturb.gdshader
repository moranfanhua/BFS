shader_type canvas_item;
render_mode unshaded;

uniform sampler2D disturb_texture : repeat_enable, filter_linear;
uniform vec2 scroll_speed = vec2(0.14, -0.18);
uniform float strength = 0.025;
uniform vec4 tint : source_color = vec4(0.95, 0.28, 0.34, 0.32);

void fragment() {
	vec2 uv_flow = UV + scroll_speed * TIME;
	vec2 noise = texture(disturb_texture, uv_flow).rg;
	vec4 base = texture(TEXTURE, clamp(UV + (noise - 0.5) * strength, vec2(0.0), vec2(1.0)));
	float rim = smoothstep(0.15, 0.85, noise.r) * base.a;
	vec3 col = mix(base.rgb, tint.rgb, rim * tint.a);
	COLOR = vec4(col, base.a) * COLOR;
}
