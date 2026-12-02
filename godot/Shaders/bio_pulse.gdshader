shader_type spatial;
render_mode cull_back;

uniform vec4 bark_color : source_color = vec4(0.22, 0.30, 0.23, 1.0);
uniform vec4 vein_color : source_color = vec4(0.78, 0.18, 0.24, 1.0);
uniform vec4 core_glow : source_color = vec4(0.98, 0.64, 0.24, 1.0);
uniform float pulse_speed = 2.1;

void fragment() {
	vec2 puv = floor(UV * 24.0) / 24.0;
	float pulse = 0.5 + 0.5 * sin(TIME * pulse_speed - puv.y * 8.0);
	float rib = smoothstep(0.62, 0.92, sin(puv.x * 22.0 + sin(puv.y * 12.0)));
	ALBEDO = mix(bark_color.rgb, vein_color.rgb, rib * 0.75);
	ROUGHNESS = 0.68;
	EMISSION = mix(vein_color.rgb, core_glow.rgb, pulse * 0.5) * rib * (0.28 + 0.42 * pulse);
}
