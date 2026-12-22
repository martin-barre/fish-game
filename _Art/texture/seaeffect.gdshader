shader_type spatial;

stencil_mode read, compare_not_equal, 1;

uniform vec4 primary_color : source_color;           // colour of deep water
uniform float roughness = 0.2;
uniform sampler2D normalmap_a : hint_normal;
uniform sampler2D normalmap_b : hint_normal;
uniform float normalmap_a_strength = 0.3;
uniform float normalmap_b_strength = 0.4;
uniform vec2 movement_direction = vec2(0.1, 0.1);
uniform float movement_strength = 0.5;
uniform float uv_scale = 1.0;

// What lies under the surface shows through: wobbled by the ripples, tinted by the water, fading out with depth
uniform sampler2D screen_texture : hint_screen_texture, filter_linear_mipmap;
uniform sampler2D depth_texture : hint_depth_texture, filter_linear_mipmap;
uniform float surface_alpha : hint_range(0.0, 1.0) = 0.35;  // opacity right at the surface
uniform float visibility_depth = 0.75;                      // depth (m) at which the water becomes fully opaque
uniform vec4 absorption_color : source_color = vec4(0.85, 0.95, 1.0, 1.0); // multiplies what is seen under the water
uniform float under_brightness = 3.0;                       // the pit is dark: lifts what is under the water so it reads
uniform float refraction = 0.015;                           // how much the ripples bend what is under the water

float fresnel(float amount, vec3 normal, vec3 view) {
	return pow((1.0 - clamp(dot(normalize(normal), normalize(view)), 0.0, 1.0)), amount);
}

// Vertical depth of the opaque scene behind the water under the surface (world units):
// the same for a fish near the camera and one at the horizon, whatever the view angle
float depth_under(vec2 screen_uv, float surface_y, mat4 inv_projection, mat4 inv_view) {
	float raw_depth = texture(depth_texture, screen_uv).r;
	vec4 scene = inv_projection * vec4(screen_uv * 2.0 - 1.0, raw_depth, 1.0);
	vec3 scene_world = (inv_view * vec4(scene.xyz / scene.w, 1.0)).xyz;
	return surface_y - scene_world.y;
}

void fragment() {
	vec2 uv = UV * uv_scale;
	vec2 uv_movement = movement_direction * TIME * movement_strength;

	vec3 sample_a = texture(normalmap_a, uv + uv_movement).rgb;
	vec3 sample_b = texture(normalmap_b, uv - uv_movement * 0.7).rgb;
	vec3 normalmap = sample_a * normalmap_a_strength + sample_b * normalmap_b_strength;

	// Refraction: shift the lookup with the ripples, unless that would pick something above the water
	vec2 offset = ((sample_a.xy + sample_b.xy) - 1.0) * refraction * clamp(2.0 / -VERTEX.z, 0.0, 1.0); // fades with distance: far fish are only a few pixels
	float surface_y = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).y;
	vec2 screen_uv = SCREEN_UV + offset;
	float water_depth = depth_under(screen_uv, surface_y, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
	if (water_depth < 0.0) {
		screen_uv = SCREEN_UV;
		water_depth = depth_under(screen_uv, surface_y, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
	}
	float t = smoothstep(0.0, visibility_depth, max(water_depth, 0.0));
	float opacity = mix(surface_alpha, 1.0, t);

	// Opaque surface that composites the underwater view itself: lit water on top, tinted scene below
	vec3 under = texture(screen_texture, screen_uv).rgb * absorption_color.rgb * under_brightness;
	ALBEDO = primary_color.rgb * opacity;
	EMISSION = under * (1.0 - opacity);
	ROUGHNESS = roughness;
	NORMAL_MAP = normalmap;
}
