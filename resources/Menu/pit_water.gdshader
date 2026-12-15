shader_type spatial;
render_mode specular_schlick_ggx;

uniform vec3 deep_color : source_color = vec3(0.14, 0.19, 0.16);
uniform vec3 crest_color : source_color = vec3(0.27, 0.32, 0.26);
uniform vec3 horizon_tint : source_color = vec3(0.34, 0.37, 0.31);
uniform float wave_speed = 0.6;
uniform float wave_height = 0.22;

void vertex() {
	float w1 = sin(VERTEX.x * 0.38 + TIME * wave_speed) * cos(VERTEX.z * 0.32 + TIME * wave_speed * 0.8);
	float w2 = sin((VERTEX.x * 0.7 + VERTEX.z * 0.9) - TIME * wave_speed * 1.25) * 0.5;
	VERTEX.y += (w1 + w2) * wave_height;
}

void fragment() {
	float bands = sin(UV.y * 140.0 - TIME * 1.2 + sin(UV.x * 50.0 + TIME * 0.5) * 2.5) * 0.5 + 0.5;
	vec3 water = mix(deep_color, crest_color, smoothstep(0.35, 0.85, bands));
	float fresnel = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.4);
	ALBEDO = mix(water, horizon_tint, fresnel * 0.52);
	ROUGHNESS = 0.18;
	METALLIC = 0.25;
}
