shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never;

uniform vec4 beam_color : source_color = vec4(1.0, 0.88, 0.54, 0.14);
uniform float shimmer_speed = 0.7;

void fragment() {
	float edge_x = sin(clamp(UV.x, 0.0, 1.0) * 3.14159);
	float fade_y = smoothstep(0.0, 0.2, UV.y) * (1.0 - smoothstep(0.65, 1.0, UV.y));
	float band = 0.78 + 0.22 * sin(UV.x * 14.0 + TIME * shimmer_speed);
	ALBEDO = beam_color.rgb;
	ALPHA = beam_color.a * edge_x * fade_y * band;
}
