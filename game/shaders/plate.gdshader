// A plate held in the hand (Fx/Tactile): its picture, rendered at the canvas's own resolution in a SubViewport, is
// drawn here texel for texel, crisp even while it turns a degree or two toward the pointer (fat-pixel sampling). The
// plate itself stays flat pixel art; its rarity is light laid over it, smooth at the screen's resolution (or on the
// texel grid with `crisp`), rising with the tier: none on a common, a sheen under the hand on an uncommon, gold foil
// on a rare, a prism on a legendary. See docs/design/graphic-grammar.md, "Rarity".
shader_type canvas_item;
render_mode blend_premul_alpha;

// the lean toward the pointer, -1..1 each axis (x: pointer right of centre; y: pointer below)
uniform vec2 tilt = vec2(0.0);
// the plate's rectangle inside the texture, in texels
uniform vec4 plate = vec4(4.0, 4.0, 82.0, 122.0);
// The plate supplies the illustration's vertical extent in texels, excluding names, costs and descriptions.
uniform vec2 picture_band = vec2(0.0, 122.0);
// 0 at rest, 1 hovered
uniform float hover = 0.0;
// where the light band crosses the plate along its slant, 0..1 (follows the pointer)
uniform float sheen = 0.5;
// 0 common, 1 uncommon, 2 rare, 3 legendary
uniform int tier = 0;
// the landing (a reveal): -1 off, else 0..1 through it
uniform float reveal = -1.0;
// a glint at rest: 0 none, else 0..1 through its life, at `spark` (0..1 on the plate)
uniform float twinkle = 0.0;
uniform vec2 spark = vec2(0.3, 0.2);
// the plate's own clock, seconds (a preview freezes it)
uniform float clock = 0.0;
// 1: the light falls on the texel grid (pixel light); 0: smooth, at the screen's resolution
uniform float crisp = 0.0;
uniform vec4 light : source_color = vec4(0.957, 0.925, 0.875, 1.0);
uniform vec4 gold : source_color = vec4(1.0, 0.722, 0.11, 1.0);
uniform vec4 silver : source_color = vec4(0.78, 0.86, 1.0, 1.0);

varying vec4 tint;

void vertex() {
	tint = COLOR;
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

vec3 rgb2hsv(vec3 c) {
	vec4 K = vec4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
	vec4 p = mix(vec4(c.bg, K.wz), vec4(c.gb, K.xy), step(c.b, c.g));
	vec4 q = mix(vec4(p.xyw, c.r), vec4(c.r, p.yzx), step(p.x, c.r));
	float d = q.x - min(q.w, q.y);
	return vec3(abs(q.z + (q.w - q.y) / (6.0 * d + 1e-10)), d / (q.x + 1e-10), q.x);
}

vec3 hue(float h) {
	return clamp(abs(fract(h + vec3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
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

// a soft band: 1 at `at`, falling to 0 at `w` away
float band(float x, float at, float w) {
	return 1.0 - smoothstep(0.0, w, abs(x - at));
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
		// where the light is computed: the screen's pixel, or the texel's centre
		vec2 at = mix(px, s, crisp);
		vec2 q = (at - plate.xy) / plate.zw; // 0..1 on the plate
		vec2 e = s - plate.xy; // texels from the plate's corner
		float lum = dot(rgb, vec3(0.3, 0.59, 0.11));
		float lit = smoothstep(0.3, 0.7, lum);
		float face = 1.0 - lit;
		// Thin metal catching light, a printed illustration and matte paper under the lettering.
		vec2 inset = min(e, plate.zw - e);
		float rim = 1.0 - smoothstep(5.0, 9.0, min(inset.x, inset.y));
		float corner = rim * (1.0 - smoothstep(10.0, 34.0, max(inset.x, inset.y)));
		float picture = smoothstep(picture_band.x, picture_band.x + 7.0, e.y)
			* (1.0 - smoothstep(picture_band.y - 7.0, picture_band.y, e.y));
		// Keep the cost and name out of the rim glint, even in a short plate's small top corners.
		float polish = max(picture, rim);
		float etch = picture * (1.0 - rim) * smoothstep(122.0, 170.0, picture_band.y - picture_band.x);
		if (etch > 0.0) {
			// A fixed screen in the shadow ink of large prints. The smallest marks are two texels apart.
			float spot = step(mod(s.x + s.y, 4.0), 0.6) * step(mod(s.y, 2.0), 0.6);
			float shade = smoothstep(0.13, 0.28, lum) * (1.0 - smoothstep(0.45, 0.78, lum));
			rgb *= 1.0 - etch * shade * (spot * 0.24 + 0.08 * (hash(s) - 0.5));
		}
		// along the slant, shifted by the lean: the light slides as the plate turns
		float along = q.x * 0.75 + q.y * 0.25 - tilt.x * 0.12 * hover;
		float r = reveal >= 0.0 ? reveal : -1.0;
		float sweep = r >= 0.0 ? mix(-0.3, 1.3, r) : -9.0;
		float add = 0.0; // a light that brightens
		vec3 glaze = vec3(0.0); // a light that colours (screen blend)
		float glazeA = 0.0;

		if (tier == 1) {
			// uncommon: nothing at rest; under the hand a silver sheen follows the pointer
			float b = band(along, sheen, 0.12) * hover;
			glaze = silver.rgb;
			glazeA = b * mix(0.18, 0.5, lit);
			glazeA += band(along, sweep, 0.14) * mix(0.45, 0.85, lit);
		} else if (tier == 2) {
			// Rare: a slow gold reflection. The brightest part runs along the cut edge.
			float drift = along * 1.75 - clock * 0.12 + tilt.x * 0.25 * hover;
			float foil = pow(0.5 + 0.5 * sin(drift * 6.2832), 6.0);
			glaze = gold.rgb;
			glazeA = foil * face * mix(0.09, 0.16, hover);
			float b = band(along, sheen, 0.1) * hover;
			glazeA += b * mix(0.13, 0.33, lit);
			add += (foil * 0.32 + b * 0.45) * (rim + corner) * lit;
			glazeA += band(along, sweep, 0.12) * mix(0.45, 0.9, lit);
			// engraved hairlines, only near the band
			float line = step(mod(e.x + e.y, 4.0), 0.99);
			glazeA += line * face * 0.18 * band(along, sheen, 0.22) * hover;
			// glints where the band passes, one per 12-texel cell
			vec2 cell = floor(e / 12.0);
			vec2 g0 = cell * 12.0 + 2.0 + floor(vec2(hash(cell), hash(cell + 7.3)) * 8.0) + plate.xy;
			float cd = abs((g0.x - plate.x) / plate.z * 0.75 + (g0.y - plate.y) / plate.w * 0.25 - max(sheen * hover, sweep));
			float g = star(s, g0, 1.0) * step(cd, 0.08) * step(0.5, hash(cell + 3.1)) * max(hover, step(0.0, r));
			add += g;
		} else if (tier == 3) {
			// legendary: a prism. The face shifts through the hues along the slant, slowly at rest, with the lean
			// under the hand; the lit pixels keep their colour (the emblem, the numbers), only brighter
			float h = along * 1.3 + q.y * 0.35 - clock * 0.08 + tilt.x * 0.35 * hover + tilt.y * 0.15 * hover;
			// the face's own colours turned to the prism's hue, deep and saturated: a jewel, not a wash
			// only the plate's dark ground takes it (its face, its niche): the emblem and the numbers keep their colours
			float ground = 1.0 - smoothstep(0.2, 0.32, lum);
			vec3 hsv = rgb2hsv(rgb);
			vec3 jewel = mix(vec3(hsv.z), hue(h), 0.75) * max(hsv.z * 1.6, 0.18);
			rgb = mix(rgb, jewel, ground * mix(0.28, 0.7, polish));
			// bright iridescent bands over it, sliding with the clock and the lean
			float ripple = pow(0.5 + 0.5 * sin((along * 2.2 - clock * 0.2 + tilt.x * 0.4 * hover) * 6.2832), 4.0);
			glaze = mix(hue(h + 0.33), vec3(1.0), 0.35);
			glazeA = ground * ripple * mix(0.22, 0.4, hover);
			float b = band(along, sheen, 0.12) * hover;
			add += b * mix(0.15, 0.4, lit);
			add += ripple * (rim + corner) * 0.48 * lit;
			float sw = band(along, sweep, 0.14);
			add += sw * mix(0.5, 1.0, lit);
			// glints all over, each its own beat
			vec2 cell = floor(e / 10.0);
			vec2 g0 = cell * 10.0 + 2.0 + floor(vec2(hash(cell), hash(cell + 7.3)) * 6.0) + plate.xy;
			float beat = fract(clock * 0.45 + hash(cell + 1.7));
			float life = beat < 0.16 ? sin(beat / 0.16 * 3.1416) : 0.0;
			float g = star(s, g0, life > 0.6 ? 2.0 : 1.0) * step(0.55, hash(cell + 3.1)) * step(0.3, life);
			add += g * face;
		}
		if (tier >= 2) {
			// at rest, now and then, one glint
			float t = twinkle * (1.0 - twinkle) * 4.0;
			float rest = star(s, plate.xy + floor(spark * plate.zw), t > 0.6 ? 2.0 : 1.0) * step(0.01, twinkle) * step(0.3, t);
			add += rest;
		}
		glazeA *= mix(0.05, 1.0, polish);
		add *= max(picture, 1.0 - smoothstep(3.0, 7.0, min(inset.x, inset.y)));
		// Only the legendary landing flash covers the whole face, peaking at 120 ms of 900.
		if (tier == 3 && r >= 0.0)
			add += smoothstep(0.0, 0.133, r) * (1.0 - smoothstep(0.133, 0.4, r)) * 0.85;
		rgb = mix(rgb, 1.0 - (1.0 - rgb) * (1.0 - glaze), clamp(glazeA, 0.0, 1.0));
		rgb = mix(rgb, vec3(1.0, 0.98, 0.92), clamp(add, 0.0, 1.0));
		float a = col.a * tint.a;
		COLOR = vec4(rgb * tint.rgb * a, a);
	}
}
