// A plate held in the hand (Fx/Tactile): its picture, rendered at the canvas's own resolution in a SubViewport, is
// drawn here texel for texel, crisp even while it turns a degree or two toward the pointer (fat-pixel sampling). The
// lean is also told by light: the rim on the pointer's side catches the light, the far rim darkens. The
// light follows the pointer: a faint sheen on the lit pixels of any plate; on a rare one, gold foil, its engraved
// lines lit near the band, and glints. See docs/design/graphic-grammar.md, "Held in the hand".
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
		vec2 q = (s - plate.xy) / plate.zw; // 0..1 on the plate
		vec2 e = s - plate.xy; // texels from the plate's corner
		float lum = dot(rgb, vec3(0.3, 0.59, 0.11));
		float lit = smoothstep(0.3, 0.7, lum);
		float along = q.x * 0.75 + q.y * 0.25;
		float d = abs(along - sheen);

		// the lean: the outer two pixels on the pointer's side catch the light, the far ones fall in shade
		vec2 edge = vec2(e.x < 2.0 ? -1.0 : e.x >= plate.z - 2.0 ? 1.0 : 0.0, e.y < 2.0 ? -1.0 : e.y >= plate.w - 2.0 ? 1.0 : 0.0);
		float facing = dot(edge, tilt) * hover;
		rgb = facing > 0.0 ? mix(rgb, light.rgb, min(facing, 1.0) * 0.45) : rgb * (1.0 + max(facing, -1.0) * 0.3);

		if (tier == 0) {
			// a faint sheen on the lit pixels only
			float band = 1.0 - step(0.08, d);
			rgb = mix(rgb, light.rgb, band * lit * hover * 0.3);
		} else {
			// rare: gold foil. The band's heart in pale gold
			// engraved hairlines over the face, only near the band (at rest they read as a dark hatch)
			float near = (1.0 - smoothstep(0.05, 0.25, d)) * hover;
			float line = step(mod(e.x + e.y, 5.0), 0.99);
			float face = 1.0 - lit;
			rgb = mix(rgb, gold.rgb, line * face * 0.6 * near);
			float core = (1.0 - step(0.05, d)) * hover;
			rgb = mix(rgb, mix(light.rgb, gold.rgb, 0.3), core * mix(0.22, 0.6, lit));
			// glints: one per 14-texel cell, where the band passes
			vec2 cell = floor(e / 14.0);
			vec2 at = cell * 14.0 + 2.0 + floor(vec2(hash(cell), hash(cell + 7.3)) * 10.0) + plate.xy;
			float cd = abs((at.x - plate.x) / plate.z * 0.75 + (at.y - plate.y) / plate.w * 0.25 - sheen);
			float g = star(s, at, 1.0) * step(cd, 0.1) * step(0.55, hash(cell + 3.1)) * hover;
			rgb = mix(rgb, g >= 1.0 ? vec3(1.0) : gold.rgb, min(g, 1.0) * face);
			// at rest, now and then, one glint
			float t = twinkle * (1.0 - twinkle) * 4.0;
			float rest = star(s, plate.xy + floor(spark * plate.zw), t > 0.6 ? 2.0 : 1.0) * step(0.01, twinkle);
			rgb = mix(rgb, rest >= 1.0 ? vec3(1.0) : gold.rgb, rest * step(0.3, t));
		}
		if (sweep > -0.5) {
			float b = 1.0 - step(0.05, abs(along - sweep));
			rgb = mix(rgb, tier == 0 ? light.rgb : vec3(1.0, 0.93, 0.75), b * mix(0.2, 0.8, lit));
		}
		float a = col.a * tint.a;
		COLOR = vec4(rgb * tint.rgb * a, a);
	}
}
