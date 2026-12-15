shader_type canvas_item;

uniform float float_speed = 1.6;
uniform float float_amplitude = 1.5;
uniform float shake_speed = 18.0;
uniform float shake_amplitude = 0.7;

void vertex() {
	float t = floor(TIME * shake_speed);
	float sx = sin(t * 12.9898 + VERTEX.x * 0.13) * 43758.5453;
	float sy = cos(t * 78.233 + VERTEX.y * 0.17) * 24634.6345;
	vec2 shake = (vec2(fract(sx), fract(sy)) - 0.5) * 2.0 * shake_amplitude;

	VERTEX.y += sin(TIME * float_speed + VERTEX.x * 0.025) * float_amplitude;
	VERTEX += shake;
}
