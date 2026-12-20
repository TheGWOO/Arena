// A figurine's little effects, per texel: a jelly wobble along its rows, a white flash when hit, and a burning
// dissolve when it falls (texels vanish by noise, their edge glows from pale gold to ember).
shader_type canvas_item;

uniform float wobble = 0.0;
uniform float flash = 0.0;
uniform float dissolve = 0.0;
uniform float seed = 0.0;
uniform float time = 0.0;

varying vec4 tint;

void vertex() {
	tint = COLOR;
}

float hash(vec2 p) {
	return fract(sin(dot(p + seed, vec2(12.9898, 78.233))) * 43758.5453);
}

void fragment() {
	vec2 size = 1.0 / TEXTURE_PIXEL_SIZE;
	vec2 texel = floor(UV * size);
	float shift = round(sin(texel.y * 0.9 + time * 45.0) * 1.6 * wobble);
	vec2 uv = (vec2(texel.x - shift, texel.y) + 0.5) * TEXTURE_PIXEL_SIZE;
	vec4 c = texture(TEXTURE, uv);
	if (uv.x < 0.0 || uv.x > 1.0) {
		c = vec4(0.0);
	}
	c.rgb = mix(c.rgb, vec3(1.0), flash);
	if (dissolve > 0.0 && c.a > 0.0) {
		float n = hash(texel);
		if (n < dissolve - 0.2) {
			c.a = 0.0;
		} else if (n < dissolve - 0.1) {
			c.rgb = vec3(1.0, 0.95, 0.69);
		} else if (n < dissolve) {
			c.rgb = vec3(1.0, 0.54, 0.16);
		}
	}
	COLOR = c * tint;
}
