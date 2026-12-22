// Small woodcuts share the offer's print. Dye only the paper under the dark ink,
// keeping the ivory and vermilion silhouettes clear at hand size.
shader_type canvas_item;

uniform vec4 family : source_color;

varying vec4 tint;

void vertex() {
	tint = COLOR;
}

void fragment() {
	vec4 print = texture(TEXTURE, UV);
	float value = max(max(print.r, print.g), print.b);
	vec3 paper = mix(vec3(0.10, 0.06, 0.15), family.rgb, 0.25 + 0.23 * (1.0 - UV.y));
	// Preserve the black cuts inside each figure and the light edge around it.
	float wash = 1.0 - smoothstep(0.12, 0.44, value);
	vec3 colour = mix(print.rgb, paper, wash);
	COLOR = vec4(colour, print.a) * tint;
}
