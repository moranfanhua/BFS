shader_type canvas_item;
render_mode unshaded, blend_add;

// Polar-coordinate UI-Fx-Common translation for rl06_node_cursor_polar_light / polar_wave.
uniform sampler2D base_texture : source_color, repeat_enable, filter_linear;
uniform sampler2D distortion_texture : repeat_enable, filter_linear;
uniform sampler2D dissolve_one_texture : repeat_enable, filter_linear;
uniform sampler2D dissolve_two_texture : repeat_enable, filter_linear;

uniform vec4 base_st = vec4(1.0, 1.0, 0.0, 0.0);
uniform vec4 distortion_st = vec4(2.0, 1.0, 0.0, 0.0);
uniform vec4 dissolve_one_st = vec4(1.0, 1.0, 0.0, 0.0);
uniform vec4 dissolve_two_st = vec4(1.0, 1.0, 0.0, 0.0);

uniform vec2 base_speed = vec2(0.0, 0.0);
uniform vec2 distortion_speed = vec2(0.0, 0.0);
uniform vec2 distortion_strength = vec2(0.12, 0.22);
uniform vec2 dissolve_one_speed = vec2(0.0, 0.0);
uniform vec2 dissolve_two_speed = vec2(0.0, 0.0);

uniform float dissolve_one_smoothness = 0.673;
uniform float dissolve_two_smoothness = 0.615;
uniform vec4 tint : source_color = vec4(1.0, 0.96, 0.92, 1.0);
uniform float intensity = 1.0;
uniform bool animate = true;
uniform float preview_time = 0.0;

varying vec4 ctrl_color;

void vertex() {
    ctrl_color = COLOR;
}

vec4 sample_polar(vec2 puv, float t, float th1, float th2) {
    float noise = texture(distortion_texture, puv * distortion_st.xy + distortion_st.zw + distortion_speed * t).r;
    vec2 distorted = puv + noise * distortion_strength;

    vec4 col = texture(base_texture, distorted * base_st.xy + base_st.zw + base_speed * t);
    float d1 = texture(dissolve_one_texture, puv * dissolve_one_st.xy + dissolve_one_st.zw + dissolve_one_speed * t).r;
    float d2 = texture(dissolve_two_texture, puv * dissolve_two_st.xy + dissolve_two_st.zw + dissolve_two_speed * t).r;

    float half_s1 = max(dissolve_one_smoothness, 0.0001) * 0.5;
    float half_s2 = max(dissolve_two_smoothness, 0.0001) * 0.5;
    col.a *= smoothstep(th1 - half_s1, th1 + half_s1, d1);
    col.a *= smoothstep(th2 - half_s2, th2 + half_s2, d2);
    return col;
}

void fragment() {
    vec2 centered = (UV - vec2(0.5)) * 2.0;
    float radius = length(centered);
    if (radius > 1.0) {
        discard;
    }

    float angle = atan(centered.y, centered.x) / (2.0 * PI) + 0.5;
    vec2 puv = vec2(angle, radius);
    float t = animate ? TIME + preview_time : preview_time;

    // _RgbCtrl=1: ctrl_color.g drives dissolve1 threshold, ctrl_color.b drives dissolve2 threshold.
    float th1 = ctrl_color.g;
    float th2 = ctrl_color.b;
    vec4 res = sample_polar(puv, t, th1, th2);

    float edge = min(angle, 1.0 - angle);
    if (edge < 0.08) {
        vec2 adj = puv + vec2(angle < 0.5 ? 1.0 : -1.0, 0.0);
        res = mix(res, sample_polar(adj, t, th1, th2), 0.5 * (1.0 - smoothstep(0.0, 0.08, edge)));
    }

    // Soft radial ring mask to match the original polar ring mesh bounds.
    float ring_fade = smoothstep(0.08, 0.28, radius) * (1.0 - smoothstep(0.76, 1.0, radius));
    res.rgb *= tint.rgb * ctrl_color.r * intensity;
    res.a = clamp(res.a * ring_fade * tint.a * ctrl_color.a, 0.0, 1.0);
    COLOR = res;
}
