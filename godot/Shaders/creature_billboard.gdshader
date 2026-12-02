shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled;

uniform sampler2D sprite_tex : source_color, filter_nearest;
uniform vec4 uv_rect = vec4(0.0, 0.0, 1.0, 1.0);
uniform float flip_x = 0.0;
uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
uniform float rim_strength : hint_range(0.0, 1.0) = 0.42;
uniform float opacity : hint_range(0.0, 1.0) = 1.0;

void vertex() {
	vec3 cam_forward = normalize(vec3(INV_VIEW_MATRIX[2].x, 0.0, INV_VIEW_MATRIX[2].z));
	vec3 up = vec3(0.0, 1.0, 0.0);
	vec3 right = normalize(cross(up, cam_forward));
	vec3 scale_xyz = vec3(
		length(MODEL_MATRIX[0].xyz),
		length(MODEL_MATRIX[1].xyz),
		length(MODEL_MATRIX[2].xyz)
	);
	mat4 bb = mat4(
		vec4(right * scale_xyz.x, 0.0),
		vec4(up * scale_xyz.y, 0.0),
		vec4(cam_forward * scale_xyz.z, 0.0),
		MODEL_MATRIX[3]
	);
	MODELVIEW_MATRIX = VIEW_MATRIX * bb;
	NORMAL = vec3(0.0, 0.35, 0.94);
}

void fragment() {
	float lx = mix(UV.x, 1.0 - UV.x, flip_x);
	vec2 suv = vec2(lx, UV.y) * uv_rect.zw + uv_rect.xy;
	vec4 tex = texture(sprite_tex, suv);
	float alpha = tex.a * opacity;
	if (alpha < 0.45) {
		discard;
	}

	vec2 texel = 1.0 / max(vec2(1.0), vec2(textureSize(sprite_tex, 0)));
	float a_tl = texture(sprite_tex, suv + vec2(-texel.x, -texel.y)).a;
	float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
	float non_outline = smoothstep(0.10, 0.24, luma);
	float rim = (1.0 - a_tl) * rim_strength * non_outline;

	vec3 lit = mix(tex.rgb, vec3(1.0, 0.92, 0.64), clamp(rim * 0.55, 0.0, 0.55));
	lit = mix(lit, vec3(1.0, 0.97, 0.88), flash_amount);

	ALBEDO = lit;
	ROUGHNESS = 0.72;
	ALPHA = alpha;
	ALPHA_SCISSOR_THRESHOLD = 0.45;
	EMISSION = lit * (0.14 + flash_amount * 0.85);
}
