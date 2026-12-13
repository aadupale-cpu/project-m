shader_type canvas_item;
// Living eyes: pupil drift, blink squash, soft highlight pulse. Driven by uniforms from code.
uniform float blink : hint_range(0.0, 1.0) = 0.0;
uniform vec2 look = vec2(0.0, 0.0);
uniform float pulse_speed = 2.2;
uniform float pulse_amount : hint_range(0.0, 0.5) = 0.12;
uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	vec2 uv = UV;
	// Blink: squash vertically toward the center.
	float squash = max(1.0 - blink, 0.02);
	uv.y = (uv.y - 0.5) / squash + 0.5;
	// Gaze drift in UV space (px-scale offset).
	uv += look * TEXTURE_PIXEL_SIZE;
	vec4 c = texture(TEXTURE, uv);
	if (uv.y < 0.0 || uv.y > 1.0) c = vec4(0.0);
	float lum = dot(c.rgb, vec3(0.299, 0.587, 0.114));
	float hi = smoothstep(0.75, 1.0, lum);
	c.rgb += hi * pulse_amount * (0.5 + 0.5 * sin(TIME * pulse_speed));
	c.rgb = mix(c.rgb, vec3(1.0), flash_amount);
	COLOR = c;
}
