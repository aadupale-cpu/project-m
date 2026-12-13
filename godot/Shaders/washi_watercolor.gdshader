shader_type canvas_item;
// Washi watercolor wash for 2D creature part sprites. Subtle paper grain + soft edge bleed.
uniform float strength : hint_range(0.0, 1.0) = 0.45;
uniform float grain_scale = 90.0;
uniform vec4 tint : source_color = vec4(1.0, 0.97, 0.9, 1.0);
uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
// Body colorization: remaps part luminance onto a shadow->mid->highlight ramp.
uniform float color_mix : hint_range(0.0, 1.0) = 0.0;
uniform vec4 ramp_shadow : source_color = vec4(0.16, 0.36, 0.54, 1.0);
uniform vec4 ramp_mid : source_color = vec4(0.30, 0.68, 0.85, 1.0);
uniform vec4 ramp_hi : source_color = vec4(0.58, 0.89, 0.96, 1.0);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	vec2 px = TEXTURE_PIXEL_SIZE;
	// Edge bleed: average alpha of neighbours darkens/softens the rim.
	float a = c.a;
	float n = (texture(TEXTURE, UV + vec2(px.x, 0)).a + texture(TEXTURE, UV - vec2(px.x, 0)).a
		+ texture(TEXTURE, UV + vec2(0, px.y)).a + texture(TEXTURE, UV - vec2(0, px.y)).a) * 0.25;
	float edge = clamp(a - n, 0.0, 1.0);
	float grain = vnoise(UV * grain_scale) * 0.6 + vnoise(UV * grain_scale * 2.7) * 0.4;
	float g = clamp((dot(c.rgb, vec3(0.299, 0.587, 0.114)) - 0.22) / 0.6, 0.0, 1.0);
	vec3 ramp = g < 0.5 ? mix(ramp_shadow.rgb, ramp_mid.rgb, g * 2.0) : mix(ramp_mid.rgb, ramp_hi.rgb, (g - 0.5) * 2.0);
	c.rgb = mix(c.rgb, ramp, color_mix);
	c.rgb = mix(c.rgb, c.rgb * 0.2, step(dot(texture(TEXTURE, UV).rgb, vec3(0.299, 0.587, 0.114)), 0.12) * color_mix);
	vec3 wash = c.rgb * tint.rgb * mix(1.0, 0.82 + 0.3 * grain, strength);
	wash *= 1.0 - edge * 0.25 * strength;
	wash = mix(wash, vec3(1.0), flash_amount);
	COLOR = vec4(wash, c.a);
}
