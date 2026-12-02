shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back;

uniform float flow_speed = 0.65;
uniform float pixel_steps = 28.0;
uniform float is_waterfall = 0.0;
uniform vec4 shallow_color : source_color = vec4(0.32, 0.78, 0.86, 0.90);
uniform vec4 deep_color : source_color = vec4(0.14, 0.42, 0.58, 0.95);
uniform vec4 foam_color : source_color = vec4(0.92, 0.98, 1.0, 1.0);

void fragment() {
	vec2 puv = floor(UV * pixel_steps) / pixel_steps;
	float t = TIME * flow_speed;
	float wave = sin((puv.y - t) * 26.0 + sin(puv.x * 18.0) * 1.4);
	float streak = step(0.68, sin((puv.x * 22.0) + sin((puv.y - t * 1.3) * 14.0)));
	float foam = mix(smoothstep(0.75, 0.95, wave), streak, is_waterfall);
	float rim_foam = smoothstep(0.88, 1.0, puv.y) * is_waterfall;

	vec3 base = mix(deep_color.rgb, shallow_color.rgb, 0.5 + 0.4 * wave);
	vec3 col = mix(base, foam_color.rgb, clamp(foam * 0.55 + rim_foam * 0.75, 0.0, 1.0));
	ALBEDO = col;
	ALPHA = mix(deep_color.a, foam_color.a, clamp(foam * 0.4, 0.0, 0.5));
	ROUGHNESS = 0.22;
	SPECULAR = 0.65;
	EMISSION = foam_color.rgb * (foam * 0.08 + rim_foam * 0.15);
}
