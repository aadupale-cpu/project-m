shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled;

uniform sampler2D sprite_tex : source_color, filter_nearest;
uniform vec4 uv_rect = vec4(0.0, 0.0, 1.0, 1.0);
uniform float flip_x = 0.0;

// 0 = Disabled (true 3D orientation), 1 = Fixed Y Billboard, 2 = Full Camera Billboard
uniform int billboard_mode = 1;
uniform float depth_layer_bias = 0.0;

// Palette swapper preserving crisp dark sel-out outlines & specular highlights
uniform float enable_palette_swap = 1.0;
uniform vec4 outline_color : source_color = vec4(0.110, 0.118, 0.149, 1.0);
uniform vec4 shadow_color : source_color = vec4(0.165, 0.361, 0.541, 1.0);
uniform vec4 primary_color : source_color = vec4(0.298, 0.682, 0.847, 1.0);
uniform vec4 highlight_color : source_color = vec4(0.580, 0.886, 0.957, 1.0);
uniform vec4 belly_color : source_color = vec4(0.973, 0.941, 0.855, 1.0);
uniform vec4 secondary_color : source_color = vec4(0.463, 0.925, 1.000, 1.0);

// Rare Shiny palette (PaletteVariant == 1 for Class_07/08/09). Enabled per-material via use_shiny_palette.
uniform bool use_shiny_palette = false;
uniform vec4 outline_color_shiny : source_color = vec4(0.110, 0.118, 0.149, 1.0);
uniform vec4 shadow_color_shiny : source_color = vec4(0.165, 0.361, 0.541, 1.0);
uniform vec4 primary_color_shiny : source_color = vec4(0.298, 0.682, 0.847, 1.0);
uniform vec4 highlight_color_shiny : source_color = vec4(0.580, 0.886, 0.957, 1.0);
uniform vec4 belly_color_shiny : source_color = vec4(0.973, 0.941, 0.855, 1.0);
uniform vec4 secondary_color_shiny : source_color = vec4(0.463, 0.925, 1.000, 1.0);

uniform float rim_strength : hint_range(0.0, 1.0) = 0.42;
uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
uniform float opacity : hint_range(0.0, 1.0) = 1.0;

void vertex() {
	vec3 scale_xyz = vec3(
		length(MODEL_MATRIX[0].xyz),
		length(MODEL_MATRIX[1].xyz),
		length(MODEL_MATRIX[2].xyz)
	);

	if (billboard_mode == 1) {
		vec3 cam_forward = normalize(vec3(INV_VIEW_MATRIX[2].x, 0.0, INV_VIEW_MATRIX[2].z));
		vec3 up = vec3(0.0, 1.0, 0.0);
		vec3 right = normalize(cross(up, cam_forward));
		mat4 bb = mat4(
			vec4(right * scale_xyz.x, 0.0),
			vec4(up * scale_xyz.y, 0.0),
			vec4(cam_forward * scale_xyz.z, 0.0),
			MODEL_MATRIX[3] + vec4(cam_forward * (depth_layer_bias * 0.015), 0.0)
		);
		MODELVIEW_MATRIX = VIEW_MATRIX * bb;
		NORMAL = vec3(0.0, 0.35, 0.94);
	} else if (billboard_mode == 2) {
		vec3 right = normalize(INV_VIEW_MATRIX[0].xyz);
		vec3 up = normalize(INV_VIEW_MATRIX[1].xyz);
		vec3 cam_forward = normalize(INV_VIEW_MATRIX[2].xyz);
		mat4 bb = mat4(
			vec4(right * scale_xyz.x, 0.0),
			vec4(up * scale_xyz.y, 0.0),
			vec4(cam_forward * scale_xyz.z, 0.0),
			MODEL_MATRIX[3] + vec4(cam_forward * (depth_layer_bias * 0.015), 0.0)
		);
		MODELVIEW_MATRIX = VIEW_MATRIX * bb;
		NORMAL = vec3(0.0, 0.35, 0.94);
	} else {
		// Preserve real 3D socket orientation; push imperceptibly along camera forward to avoid Z-fighting.
		vec3 cam_dir = normalize((VIEW_MATRIX * vec4(0.0, 0.0, 1.0, 0.0)).xyz);
		MODELVIEW_MATRIX = VIEW_MATRIX * MODEL_MATRIX;
		MODELVIEW_MATRIX[3].xyz += vec3(0.0, 0.0, depth_layer_bias * 0.003);
	}
}

vec3 remap_luma(float luma, bool shiny) {
	vec4 oc = shiny ? outline_color_shiny : outline_color;
	vec4 sc = shiny ? shadow_color_shiny : shadow_color;
	vec4 pc = shiny ? primary_color_shiny : primary_color;
	vec4 hc = shiny ? highlight_color_shiny : highlight_color;
	vec4 bc = shiny ? belly_color_shiny : belly_color;

	if (luma < 0.42) {
		float t = clamp((luma - 0.16) / 0.26, 0.0, 1.0);
		return mix(sc.rgb, pc.rgb, t);
	}
	if (luma < 0.72) {
		float t = clamp((luma - 0.42) / 0.30, 0.0, 1.0);
		return mix(pc.rgb, hc.rgb, t);
	}
	float t = clamp((luma - 0.72) / 0.18, 0.0, 1.0);
	return mix(hc.rgb, bc.rgb, t);
}

void fragment() {
	float lx = mix(UV.x, 1.0 - UV.x, flip_x);
	vec2 suv = vec2(lx, UV.y) * uv_rect.zw + uv_rect.xy;
	vec4 tex = texture(sprite_tex, suv);
	float alpha = tex.a * opacity;
	if (alpha < 0.45) {
		discard;
	}

	// Classify template pixels in perceptual sRGB space so PNG ramp values match thresholds accurately.
	vec3 srgb = pow(max(tex.rgb, vec3(0.0)), vec3(1.0 / 2.2));
	float max_c = max(srgb.r, max(srgb.g, srgb.b));
	float min_c = min(srgb.r, min(srgb.g, srgb.b));
	float chroma = max_c - min_c;
	float luma = dot(srgb, vec3(0.299, 0.587, 0.114));

	vec3 base_rgb = tex.rgb;
	if (enable_palette_swap > 0.5) {
		if (luma < 0.20 && chroma < 0.15) {
			base_rgb = (use_shiny_palette ? outline_color_shiny : outline_color).rgb;
		} else if (luma > 0.92 && chroma < 0.12) {
			base_rgb = tex.rgb; // preserve crisp white eye glints
		} else if (srgb.r > 0.52 && srgb.b > 0.48 && srgb.g < 0.35) {
			// Magenta template pixels (ACCENT / ACCENT_DARK) adopt secondary class accent tint
			vec4 sc = use_shiny_palette ? secondary_color_shiny : secondary_color;
			base_rgb = mix(sc.rgb * 0.65, sc.rgb * 1.12, clamp((luma - 0.25) / 0.45, 0.0, 1.0));
		} else if (chroma < 0.22) {
			base_rgb = remap_luma(luma, use_shiny_palette);
		}
	}

	vec2 texel = 1.0 / max(vec2(1.0), vec2(textureSize(sprite_tex, 0)));
	float a_tl = texture(sprite_tex, suv + vec2(-texel.x, -texel.y)).a;
	float non_outline = smoothstep(0.10, 0.24, luma);
	float rim = (1.0 - a_tl) * rim_strength * non_outline;

	vec3 lit = mix(base_rgb, vec3(1.0, 0.92, 0.64), clamp(rim * 0.55, 0.0, 0.55));
	lit = mix(lit, vec3(1.0, 0.97, 0.88), flash_amount);

	ALBEDO = lit;
	ROUGHNESS = 0.72;
	ALPHA = alpha;
	ALPHA_SCISSOR_THRESHOLD = 0.45;
	EMISSION = lit * (0.14 + flash_amount * 0.85);
}
