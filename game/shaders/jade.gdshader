// One padded quad per stone. Coordinates in canvas units, coverage in window pixels.
shader_type canvas_item;
render_mode unshaded;

uniform float flow;
uniform float margin;
uniform float joint;
uniform float centre;
instance uniform vec4 shape;  // top width, bottom width, shear, height
instance uniform vec4 stone;  // grain origin, wall depth, seed
instance uniform vec4 motion; // lift, prism enabled, back-left height difference, ground pass
instance uniform vec4 neighbours; // relative heights left, right, back, front
instance uniform vec4 rim;
instance uniform float hatch;

varying vec2 point;

void vertex() {
	point = VERTEX - vec2(margin);
}

// Four planes of the projected stone. The same corner cut is used for each cap.
const float CUT = 2.0;

vec4 planes(vec2 p) {
	float k = p.y / shape.w;
	float x = p.x - shape.z * k;
	return vec4(-x, x - mix(shape.x, shape.y, k), -p.y, p.y - shape.w);
}

float box(vec4 d) {
	return max(max(d.x, d.y), max(d.z, d.w));
}

float corner(vec4 d) {
	return (max(d.x, d.y) + max(d.z, d.w) + CUT) * 0.707107;
}

// Convex hull of the face and its translated copy. The two vertical silhouettes
// through the widest points also clip the space between the two caps.
float hull(vec2 p, vec4 a, vec4 b, float slope) {
	float end = max(max(a.x, a.y) + a.z, max(b.x, b.y) + b.w);
	float x = p.x - p.y * slope;
	float left = shape.z - shape.w * slope;
	float right = left + shape.y - shape.x;
	float k = CUT / shape.w;
	float lateral = max(min(left * k, left * (1.0 - k)) - x,
		x - shape.x - max(right * k, right * (1.0 - k)));
	return max(max(lateral, box(min(a, b))), (end + CUT) * 0.707107);
}

float coverage(float d, float aa) {
	return 1.0 - smoothstep(-aa, aa, d);
}

float lighting(vec4 a) {
	// Soft contact at the foot of a rising neighbour. No drop shadow across flush joints.
	vec4 raised = max(neighbours, vec4(0.0));
	vec4 occlusion = smoothstep(vec4(0.0), vec4(5.5), raised)
		* exp(min(vec4(0.0), a) / (vec4(0.6) + raised * vec4(0.72, 0.28, 0.94, 0.23)));
	// Cast a short offset silhouette on the floor, fading towards the far corner.
	vec3 dz = max(vec3(neighbours.x, neighbours.z, motion.z), vec3(0.0));
	vec2 light = vec2(1.36, 1.12);
	vec3 dx = vec3(-a.x, a.x, -a.x) - dz * light.x;
	vec3 dy = vec3(a.z, -a.z, -a.z) - dz * light.y;
	vec3 penumbra = 1.2 + dz * 0.41;
	vec3 shadow = 1.0 - smoothstep(-penumbra, penumbra, max(max(dx, dy), (dx + dy + CUT) * 0.707107) + joint);
	shadow.xy *= smoothstep(-penumbra.xy, penumbra.xy, vec2(-a.z, -a.x) - vec2(-a.x, -a.z) * light.yx / light);
	shadow *= smoothstep(vec3(0.0), vec3(3.0), dz);
	float cast = max(max(shadow.x, shadow.y), shadow.z);
	float ambient = dot(occlusion, vec4(0.37, 0.31, 0.45, 0.27));
	return 1.0 - min(0.69, cast * 0.46 + ambient);
}

vec3 stone_wall(vec2 p, vec4 a, float slope, float aa, float u, float marble) {
	// Invert the projection on the near wall and its two chamfers. The side
	// returns are too narrow to resolve the bands. Use one ink tone there.
	float depth = stone.z;
	float y = a.w;
	vec2 rate = vec2(shape.z, shape.x - shape.y - shape.z) / shape.w - vec2(slope, -slope);
	vec2 chamfer = (a.xy + a.w + CUT) / (1.0 + rate);
	float bevel = max(chamfer.x, chamfer.y);
	float z = clamp(max(y, bevel) / depth, 0.0, 1.0);
	float facet = smoothstep(-aa, aa, bevel - y);
	// An upper step of cool stone, then warm bounce from the ember bed below it.
	float step_height = coverage(z * depth - 1.05, aa);
	float toe = smoothstep(0.72, 0.92, z);
	vec3 wall = vec3(0.066, 0.176, 0.205) * (0.95 - 0.28 * z + 0.16 * marble);
	wall *= 1.0 - 0.49 * step_height - 0.50 * toe;
	wall += vec3(0.060, 0.12, 0.14) * coverage(abs(z * depth - 1.26) - 0.18, aa);
	wall += mix(vec3(0.065, 0.12, 0.12), vec3(-0.027, -0.056, -0.055), step(0.5, u)) * facet * (1.0 - toe);
	float warm = 0.64 + 0.21 * sin(0.080 * (stone.x + p.x) + flow) + 0.15 * marble;
	wall += vec3(0.30, 0.108, 0.12) * warm * smoothstep(0.44, 1.0, z);
	float reveal = joint - neighbours.w;
	float contact = 1.0 - smoothstep(0.0, 3.2, reveal - y);
	wall *= 1.0 - 0.78 * contact;
	wall += rim.rgb * rim.a * 0.10 * (1.0 - z);
	float lift = max(motion.x, 0.0);
	float band = y - min(depth * 0.68, reveal * 0.52);
	float phase = (stone.x + p.x - centre) * 0.203 - 0.16 * lift + 0.48 * sin(stone.y) - 0.72;
	vec3 spectrum = 0.54 + 0.46 * cos(phase + vec3(0.0, 2.0, 4.0));
	vec3 fire = mix(vec3(1.0, 0.58, 0.12), spectrum, motion.y * smoothstep(0.40, 0.76, u));
	wall += (fire + vec3(0.19, 0.13, 0.08)) * smoothstep(0.0, 6.5, lift)
		* max(0.0, 4.0 * u * (1.0 - u)) * (exp(-abs(band) * 1.45) + 0.32 * exp(-abs(band) * 0.36));
	vec3 side = mix(vec3(0.058, 0.108, 0.13), vec3(0.027, 0.045, 0.075), step(0.5, u));
	return mix(side, wall, smoothstep(-0.9, 0.0, max(y, bevel)));
}

vec4 tile(vec2 p, vec4 color) {
	// All stones have the same section. Occlusion, not stretching, reveals their depth.
	float depth = stone.z;
	float slope = (centre - stone.x - shape.x * 0.5) / 1540.0;
	vec4 a = planes(p);
	vec4 b = planes(p - depth * vec2(slope, 1.0));
	float face = max(box(a), corner(a));
	float body = hull(p, a, b, slope);
	float pixel = max(fwidth(p.x), fwidth(p.y));
	float aa = 0.65 * max(pixel, fwidth(face));
	float outer = coverage(body, 0.65 * max(pixel, fwidth(body)));
	if (outer <= 0.0) {
		return vec4(0.0);
	}
	float u = (p.x - shape.z * p.y / shape.w) / mix(shape.x, shape.y, p.y / shape.w);
	float v = p.y / shape.w;

	// The same shapes run underneath several stones, then break at the cut.
	vec2 pos = (stone.xy + p) * 0.034;
	float vein = pos.x * 0.72 + pos.y * 1.06 + 0.28 * cos(pos.x * 1.7 - pos.y * 0.12 + flow * 0.75)
		+ 0.12 * sin(pos.y * 1.93 + pos.x * 0.24 + flow) + 0.014 * stone.w;
	float marble = 0.66 * sin(vein * 2.4) + 0.22 * cos(vein * 4.93 + pos.y * 0.65 + flow * 0.72)
		+ 0.12 * sin(vein * 7.24 + pos.x * 0.85);
	float veinlet = marble + 0.11 * sin(vein * 16.9 + pos.y) + 0.013 * sin(pos.x * 34.0);
	float flash = smoothstep(0.56, 0.96, veinlet) * (1.0 - 0.22 * v);
	float seam = smoothstep(-0.13, 0.0, veinlet) - smoothstep(0.0, 0.04, veinlet);
	vec3 base = color.rgb;
	vec3 top = base + vec3(0.024, 0.033, 0.037) * (0.32 + marble + 0.16 * stone.w - 0.58 * v)
		+ vec3(0.031, 0.042, 0.039) * flash + vec3(0.019, 0.036, 0.031) * seam;
	// The upper left is the key light. Broad planes on the bevel, a crisp polished lip.
	float horizontal = smoothstep(-0.3, 0.3, max(a.z, a.w) - max(a.x, a.y));
	float key = mix(mix(0.65, 0.10, step(0.5, u)), mix(1.0, 0.0, step(0.5, v)), horizontal);
	key = mix(key, 0.5 * (1.0 - u + 1.0 - v), smoothstep(-0.24, 0.24, corner(a) - box(a)));
	float sheen = 0.72 + 0.28 * marble;
	vec3 cut = base * (0.58 + 0.37 * key) + vec3(0.11, 0.16, 0.15) * key * sheen;
	top = mix(cut, top, coverage(face + 1.25, aa));
	top += vec3(0.20, 0.24, 0.21) * key * sheen * coverage(abs(face + 0.36) - 0.30, aa);
	top += vec3(0.04, 0.06, 0.05) * coverage(abs(face + 1.26) - 0.23, aa) * (1.0 - key);

	top *= lighting(a);
	// A grazing reflection runs with the raised lip, never across the figure's face.
	float crest = motion.y * smoothstep(0.9, 7.0, motion.x);
	float bounce = exp(0.32 * min(0.0, face)) * (0.25 + 0.75 * key);
	top += vec3(0.82, 0.48, 0.14) * crest * bounce;

	// Continuous diagonals make a danger zone a single shape, even across seams.
	float slash = abs(fract(dot(stone.xy + p, vec2(1.0 / 12.0))) - 0.5) * 12.0;
	float stripe = coverage(slash - 1.19, 0.8 * pixel);
	float fade = smoothstep(0.0, 3.0, -face);
	top = mix(top, vec3(1.0, 0.34, 0.29), hatch * fade * 0.25 * stripe);
	top += rim.a * rim.rgb * (0.18 * bounce + 0.26 * exp(0.6 * min(0.0, face)));
	top = mix(top, rim.rgb, rim.a * (1.0 - coverage(face + 1.54, aa)));

	float top_mask = coverage(face, aa);
	if (top_mask >= outer) {
		return vec4(top, outer * color.a);
	}
	vec3 wall = stone_wall(p, a, slope, aa, u, marble);
	vec3 pigment = mix(wall, top, top_mask / outer);
	return vec4(pigment, outer * color.a);
}

void fragment() {
	if (motion.w < -0.5) {
		// One uninterrupted dark bed below the cut stones, visible through openings.
		vec2 p = point + margin - vec2(30.0 - shape.z, 20.0);
		float edge = box(planes(p));
		float shadow = max(0.0, box(planes(p - vec2(1.7, 9.0))));
		float hot = 0.54 + 0.39 * cos(0.053 * p.x + 0.075 * p.y + 0.43 * sin(0.11 * p.y + flow) + flow * 1.8);
		vec3 bed = vec3(0.025, 0.036, 0.077) + vec3(0.13, 0.018, 0.035) * hot * hot;
		COLOR = vec4(bed, max(1.0 - smoothstep(-1.6, 0.1, edge), 0.78 * exp(-0.17 * shadow)));
	} else {
		COLOR = tile(point, COLOR);
	}
}
