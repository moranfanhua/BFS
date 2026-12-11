// CanvasItem translation of rl6_dungeon_path_finding_line_* weather branches.
uniform sampler2D dissolve_one_texture : repeat_disable, filter_linear;
uniform sampler2D dissolve_two_texture : repeat_enable, filter_linear;
uniform sampler2D distortion_texture : repeat_enable, filter_linear;

uniform bool has_dissolve_one = true;
uniform bool has_dissolve_two = false;
uniform bool has_distortion = false;
uniform bool distortion_signed = true;

uniform vec4 dissolve_two_st = vec4(1.0, 1.0, 0.0, 0.0);
uniform vec4 distortion_st = vec4(1.0, 1.0, 0.0, 0.0);
uniform vec2 dissolve_two_speed = vec2(0.0, 0.0);
uniform vec2 distortion_speed = vec2(0.0, 0.0);
uniform vec2 distortion_strength = vec2(0.0, 0.0);

uniform float threshold_one = 1.0;
uniform float smoothness_one = 0.54;
uniform float threshold_two = 0.291;
uniform float smoothness_two = 0.664;

uniform float opacity = 0.0;
uniform vec4 tint : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform bool animate = true;
uniform float preview_time = 0.0;

void fragment() {
    float t = animate ? TIME + preview_time : preview_time;
    vec2 uv = UV;
    vec2 sample_uv = uv;
    if (has_distortion) {
        vec2 dist_uv = uv * distortion_st.xy + distortion_st.zw + distortion_speed * t;
        float noise = texture(distortion_texture, dist_uv).r;
        if (distortion_signed) {
            noise = noise * 2.0 - 1.0;
        }
        sample_uv += noise * distortion_strength;
    }

    vec4 color = texture(TEXTURE, sample_uv) * tint;
    float alpha = color.a;

    if (has_dissolve_one) {
        float m1 = texture(dissolve_one_texture, uv).r;
        alpha *= smoothstep(threshold_one, threshold_one + max(smoothness_one, 0.0001), m1);
    }

    if (has_dissolve_two) {
        vec2 d2_uv = uv * dissolve_two_st.xy + dissolve_two_st.zw + dissolve_two_speed * t;
        float m2 = texture(dissolve_two_texture, d2_uv).r;
        float half_s = max(smoothness_two, 0.0001) * 0.5;
        alpha *= smoothstep(threshold_two - half_s, threshold_two + half_s, m2);
    }

    color.a = clamp(alpha * opacity, 0.0, 1.0);
    COLOR = color;
}
