// A foil glint sweeping across a word (a Label): a pale band, slanted, brightening the lit letters only.
// Fx.Kit.Foil and Fx.Wordmark set `width` and tween `sweep` from -0.3 to 1.3.
shader_type canvas_item;

uniform float width = 120.0;
uniform float sweep = -1.0;
uniform vec4 shine : source_color = vec4(1.0, 0.965, 0.847, 1.0);

varying vec2 local;

void vertex() {
	local = VERTEX;
}

void fragment() {
	float x = (local.x + local.y * 0.35) / width;
	float band = 1.0 - smoothstep(0.0, 0.1, abs(x - sweep));
	float lum = dot(COLOR.rgb, vec3(0.3, 0.59, 0.11));
	COLOR.rgb = mix(COLOR.rgb, shine.rgb, band * smoothstep(0.25, 0.6, lum));
}
