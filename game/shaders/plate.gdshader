// A plate held in the hand (Fx/Tactile): its picture, rendered at the canvas's own resolution in a SubViewport, is
// drawn here texel for texel, crisp even while it turns a degree or two toward the pointer (fat-pixel sampling). Flat
// pixel art: no light, sheen or glint (the light, foil and sweep uniforms are kept for Tactile, unused). See
// docs/design/graphic-grammar.md, "Held in the hand".
shader_type canvas_item;
render_mode blend_premul_alpha;

// the lean toward the pointer, -1..1 each axis (x: pointer right of centre; y: pointer below)
uniform vec2 tilt = vec2(0.0);
// the plate's rectangle inside the texture, in texels
uniform vec4 plate = vec4(4.0, 4.0, 82.0, 122.0);
// 0 at rest, 1 hovered
uniform float hover = 0.0;
// where the light band crosses the plate along its slant, 0..1 (follows the pointer)
uniform float sheen = 0.5;
// 0 common, 1 rare
uniform int tier = 0;
// a one-shot sweep (a reveal): -1 off, else -0.2..1.2 across the plate
uniform float sweep = -1.0;
// the rare's glint at rest: 0 none, else 0..1 through its life, at `spark`
uniform float twinkle = 0.0;
uniform vec2 spark = vec2(0.3, 0.2);
uniform vec4 light : source_color = vec4(0.957, 0.925, 0.875, 1.0);
uniform vec4 gold : source_color = vec4(1.0, 0.722, 0.11, 1.0);

varying vec4 tint;

void vertex() {
	tint = COLOR;
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

// a four-armed glint centred on `at` (texels): 1 at the heart, 0.6 on the arms, 0 elsewhere
float star(vec2 s, vec2 at, float arm) {
	vec2 d = abs(floor(s) - floor(at));
	if (d.x + d.y < 0.5)
		return 1.0;
	if ((d.x < 0.5 && d.y <= arm) || (d.y < 0.5 && d.x <= arm))
		return 0.6;
	return 0.0;
}

void fragment() {
	vec2 size = vec2(textureSize(TEXTURE, 0));
	// fat-pixel sampling: crisp texels that stay clean when the plate turns (a linear-filtered texture)
	vec2 px = UV * size;
	vec2 seam = floor(px + 0.5);
	vec2 fw = max(fwidth(px), vec2(1e-4));
	vec4 col = texture(TEXTURE, (seam + clamp((px - seam) / fw, -0.5, 0.5)) / size);
	vec2 s = floor(px) + 0.5;
	if (col.a <= 0.0) {
		COLOR = vec4(0.0);
	} else {
		vec3 rgb = col.rgb / col.a;
		// flat pixel art: no light, no sheen, no foil glint; the plate is what it is
		float a = col.a * tint.a;
		COLOR = vec4(rgb * tint.rgb * a, a);
	}
}
