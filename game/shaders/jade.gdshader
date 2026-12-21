// One padded quad per stone. Coordinates in canvas units, coverage in window pixels.
shader_type canvas_item;
render_mode unshaded;

uniform float flow;
uniform float margin;
instance uniform vec4 shape;  // top width, bottom width, shear, height
instance uniform vec4 stone;  // grain origin, wall depth, seed
instance uniform vec3 motion; // lift, prism enabled, void
instance uniform vec4 rim;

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
	vec2 q = d + 1.25;
	float box = length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - 1.25;
	return max(box, (d.x + d.y + 2.45) * 0.707107);
}

float coverage(float d, float aa) {
	return 1.0 - smoothstep(-aa, aa, d);
}

void fragment() {
	vec2 p = point;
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
	vec2 pos = (stone.xy + p) * 0.044;
	float vein = pos.x * 0.91 + pos.y * 0.72 + 0.54 * cos(pos.x * 1.27 - pos.y * 0.36 + flow * 0.75)
		+ 0.15 * sin(pos.y * 1.53 + pos.x * 0.24 + flow);
	float marble = 0.55 * sin(vein * 2.8) + 0.28 * cos(vein * 1.23 + pos.y * 0.65 + flow * 0.72);
	float flash = smoothstep(0.5, 0.91, marble + 0.29 * stone.w) * (1.0 - 0.6 * v);
	float sub = smoothstep(-0.4, 0.03, marble) - smoothstep(0.03, 0.07, marble);
	vec3 base = COLOR.rgb;
	vec3 top = base + vec3(0.014, 0.032, 0.029) * (0.64 + marble + 0.28 * stone.w - 0.74 * v)
		+ vec3(0.018, 0.023, 0.017) * flash + vec3(0.009, 0.015, 0.013) * sub;
	top *= 1.0 - 0.18 * exp(min(face, 0.0) * 0.5);

	// Soft light from the upper left and a narrow, polished chamfer along the near edge.
	float under = smoothstep(0.7, 0.95, v);
	float horizontal = smoothstep(-0.43, 0.43, d.y - d.x);
	float highlight = pow(max(0.0, cos((u - 0.41 + 0.33 * (stone.w - 0.5)) * 3.6)), 9.0) * (0.32 + stone.w);
	float side = 0.67 - u * 0.59;
	float light = mix(side, 0.71 + 0.42 * highlight - 0.62 * under, horizontal);
	vec3 bevel = base * 0.68 + vec3(0.125, 0.249, 0.221) * (light + 0.09);
	bevel += vec3(0.18, 0.115, 0.041) * highlight * horizontal * (1.0 - under);
	top = mix(bevel, top, coverage(face + 1.56, aa));
	float bright = coverage(abs(face + 0.52) - 0.32, aa);
	float rake = smoothstep(0.88, 0.9, v) * horizontal;
	top += (vec3(0.113, 0.133, 0.105) * (0.21 + light) + vec3(0.114, 0.184, 0.174) * rake * (1.0 - u * 0.69)) * bright;
	top = mix(top, rim.rgb, rim.a * (1.0 - coverage(face + 1.54, aa)));

	// Cut side facets meet a darker strip of translucent jade above the contact shadow.
	float facet = smoothstep(-2.8, -1.75, d.x);
	vec3 wall = vec3(0.031, 0.137, 0.152) + 0.20 * base;
	wall += vec3(0.042, 0.062, 0.050) * (1.0 - u + 0.238 * marble);
	wall *= mix(1.0, 1.56 - 0.83 * u, facet);
	wall += vec3(0.115, 0.031, 0.025) * smoothstep(0.7, 1.0, u);
	wall += rim.rgb * rim.a * (1.0 - height) * 0.35;
	wall *= 0.6 + 0.48 * smoothstep(0.01, 0.29, height) - 0.72 * smoothstep(0.68, 0.98, height);
	wall += vec3(0.045, 0.074, 0.053) * (1.0 - smoothstep(0.015, 0.055, abs(u - 0.072))) * (1.0 - height);
	float hot = smoothstep(0.0, 7.0, lift);
	float band = (height - 0.56) * depth;
	vec3 spectrum = 0.54 + 0.46 * cos(26.0 * u + vec3(0.0, 2.0, 4.0));
	vec3 fire = mix(vec3(1.0, 0.58, 0.12), spectrum, motion.y * smoothstep(0.44, 0.78, u));
	wall += (fire + vec3(0.19, 0.13, 0.08)) * hot * max(0.0, 4.0 * u * (1.0 - u))
		* (exp(-abs(band) * 1.45) + 0.32 * exp(-abs(band) * 0.36));

	vec3 pigment = mix(wall, top, coverage(face, aa));
	if (motion.z > 0.5) {
		pigment = mix(vec3(0.065, 0.033, 0.095), vec3(0.34, 0.12, 0.17), pow(clamp(v, 0.0, 1.0), 9.0));
		outer = coverage(face, aa);
	}
	COLOR = vec4(pigment, outer * COLOR.a);
}
