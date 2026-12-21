// One padded quad per stone. Coordinates in canvas units, coverage in window pixels.
shader_type canvas_item;
render_mode unshaded;

uniform float flow;
uniform float margin;
instance uniform vec4 shape;  // top width, bottom width, shear, height
instance uniform vec4 stone;  // grain origin, wall depth, seed
instance uniform vec3 motion; // lift, prism enabled, void
instance uniform vec4 rim;
instance uniform vec4 bounds; // sides touching a different set of attackers, clockwise from left
instance uniform vec4 zone;

varying vec2 point;

void vertex() {
	point = VERTEX - vec2(margin);
}

// Signed distances to the sides of the projected face, then a soft cut at the corners.
vec2 sides(vec2 p) {
	float k = clamp(p.y / shape.w, 0.0, 1.0);
	float width = mix(shape.x, shape.y, k);
	float x = p.x - shape.z * k;
	return vec2(max(-x, x - width), max(-p.y, p.y - shape.w));
}

float edge(vec2 d) {
	vec2 q = d + 1.08;
	float box = length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - 1.08;
	return max(box, (d.x + d.y + 1.9) * 0.707107);
}

float coverage(float d, float aa) {
	return 1.0 - smoothstep(-aa, aa, d);
}

vec4 tile(vec2 p, vec4 color) {
	float lift = max(motion.x, 0.0);
	// The foot of the wall stays planted when the top compresses, then rebounds.
	float depth = max(0.7, stone.z + motion.x);
	vec2 d = sides(p);
	float face = edge(d);
	vec2 wall_p = vec2(p.x, p.y - clamp(p.y - shape.w * 0.5, 0.0, depth));
	float body = min(face, edge(sides(wall_p)));
	float pixel = max(fwidth(p.x), fwidth(p.y));
	float aa = 0.64 * max(pixel, fwidth(face));
	float outer = coverage(body, 0.64 * max(pixel, fwidth(body)));
	float height = clamp((p.y - shape.w) / depth, 0.0, 1.0);
	float u = (p.x - shape.z) / shape.y;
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
	top *= 1.0 - 0.12 * exp(min(face, 0.0) * 0.5);

	// Soft light shared across the row. Each step catches a small part of the reflection.
	float under = smoothstep(0.7, 0.95, v);
	float horizontal = smoothstep(-0.43, 0.43, d.y - d.x);
	float highlight = smoothstep(0.38, 0.89, marble);
	float side = 0.56 - u * 0.39;
	float light = mix(side, 0.46 + 0.42 * highlight - 0.32 * under, horizontal);
	vec3 bevel = base * 0.75 + vec3(0.14, 0.13, 0.115) * light;
	top = mix(bevel, top, coverage(face + 1.46, aa));
	float bright = coverage(abs(face + 0.48) - 0.25, aa);
	top += vec3(0.155, 0.168, 0.146) * (light + 0.22 * flash) * bright;
	// Only the edge of a continuous danger field is lit; the joints inside remain quiet.
	vec2 local = vec2(p.x - shape.z * clamp(v, 0.0, 1.0), p.y);
	vec2 extent = vec2(mix(shape.x, shape.y, clamp(v, 0.0, 1.0)), shape.w);
	vec4 adj = vec4(local, extent - local) + (1.0 - bounds) * 32.0;
	float border = max(0.0, min(min(adj.x, adj.y), min(adj.z, adj.w)));
	float line = 0.45 * coverage(border - 0.98, aa) + 0.15 * exp(-border * 0.32);
	top = mix(top, zone.rgb, zone.a * line);
	top = mix(top, rim.rgb, rim.a * (1.0 - coverage(face + 1.54, aa)));

	// Cut side facets meet a darker strip of translucent jade above the contact shadow.
	float facet = smoothstep(-2.8, -1.75, d.x);
	vec3 wall = vec3(0.025, 0.041, 0.086) + 0.51 * base;
	wall += vec3(0.042, 0.045, 0.050) * (1.0 - u + 0.238 * marble);
	wall *= mix(1.0, 1.56 - 0.83 * u, facet);
	wall += vec3(0.115, 0.031, 0.025) * smoothstep(0.7, 1.0, u);
	wall += rim.rgb * rim.a * (1.0 - height) * 0.35;
	wall *= 0.6 + 0.48 * smoothstep(0.01, 0.29, height) - 0.72 * smoothstep(0.68, 0.98, height);
	wall += vec3(0.072, 0.092, 0.086) * (1.0 - smoothstep(0.015, 0.055, abs(u - 0.072))) * (1.0 - height);
	wall += vec3(0.25, 0.071, 0.035) * smoothstep(0.52, 1.0, height) * (0.25 + 0.75 * highlight);
	float hot = smoothstep(0.0, 7.0, lift);
	float band = (height - 0.56) * depth;
	vec3 spectrum = 0.54 + 0.46 * cos(26.0 * u + vec3(0.0, 2.0, 4.0));
	vec3 fire = mix(vec3(1.0, 0.58, 0.12), spectrum, motion.y * smoothstep(0.44, 0.78, u));
	wall += (fire + vec3(0.19, 0.13, 0.08)) * hot * max(0.0, 4.0 * u * (1.0 - u))
		* (exp(-abs(band) * 1.45) + 0.32 * exp(-abs(band) * 0.36));

	vec3 pigment = mix(wall, top, coverage(face, aa));
	if (motion.z > 0.5) {
		// A missing stone exposes the lip of the course behind it and a glimmer at the bottom.
		float lip = 1.0 - smoothstep(0.0, 0.21, v);
		float warmth = 0.74 + 0.18 * marble + 0.09 * sin(11.0 * u + flow * 4.0);
		pigment = vec3(0.067, 0.027, 0.088) + vec3(0.051, 0.14, 0.16) * lip;
		pigment += vec3(0.27, 0.066, 0.06) * pow(clamp(v, 0.0, 1.0), 3.1) * warmth;
		pigment += vec3(0.57, 0.18, 0.09) * smoothstep(0.94, 1.0, v) * warmth;
		pigment *= 1.0 - 0.33 * exp(min(d.x, 0.0) * 0.37);
		outer = coverage(face, aa);
	}
	return vec4(pigment, outer * color.a);
}

void fragment() {
	if (motion.z < -0.5) {
		vec2 p = point + margin - vec2(30.0 - shape.z, 24.0);
		float dist = length(max(sides(p), vec2(0.0)));
		COLOR = vec4(0.06, 0.02, 0.09, 0.76 * exp(-0.15 * dist) + 0.16 * (1.0 - smoothstep(0.0, 23.0, dist)));
	} else {
		COLOR = tile(point, COLOR);
	}
}
