shader_type spatial;
render_mode cull_disabled;

uniform vec4 dark_leaf : source_color = vec4(0.22, 0.46, 0.24, 1.0);
uniform vec4 lit_leaf : source_color = vec4(0.56, 0.80, 0.36, 1.0);
uniform float sway_amp = 0.06;
uniform float sway_speed = 2.0;

void vertex() {
	float tip = clamp(1.0 - UV.y, 0.0, 1.0);
	float phase = TIME * sway_speed + NODE_POSITION_WORLD.x * 1.7 + NODE_POSITION_WORLD.z * 1.3;
	VERTEX.x += sin(phase) * sway_amp * tip;
	VERTEX.z += cos(phase * 0.8) * sway_amp * 0.6 * tip;
}

void fragment() {
	vec2 puv = floor(UV * 16.0) / 16.0;
	float tip_lit = clamp(1.0 - puv.y, 0.0, 1.0);
	float speck = step(0.5, fract(sin(dot(puv, vec2(12.9898, 78.233))) * 43758.5453));
	ALBEDO = mix(dark_leaf.rgb, lit_leaf.rgb, clamp(tip_lit * 0.85 + speck * 0.15, 0.0, 1.0));
	ROUGHNESS = 0.85;
}
