shader_type canvas_item;

uniform float t = 0.0;
uniform float heat = 0.0;
uniform float turn = 0.0;
uniform float twist = 0.0;
uniform float glow = 0.0;
uniform float warm = 0.0;
uniform float lamp = 0.0;
uniform float pan = 0.0;
uniform vec2 cells = vec2(160.0, 90.0);

// Pigment stretches down the length of a stroke. Sample in the ink's own
// coordinates so the small marks travel with the large shapes.
float pigment(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	vec4 g = fract((i.x + vec4(0.0, 1.0, 0.0, 1.0)) * 0.1031);
	vec4 h = fract((i.y + vec4(0.0, 0.0, 1.0, 1.0)) * 0.11369);
	vec4 n = fract((g + h) * (37.57 + g * h * 97.31));
	return mix(mix(n.x, n.y, f.x), mix(n.z, n.w, f.x), f.y);
}

void fragment() {
	vec2 canvas = 4.0 * cells;
	vec2 p = (floor(UV * canvas) + 0.5 - 0.5 * canvas) / 360.0;
	float time = t + 0.26 * turn;
	float fire = clamp(heat + 1.4 * glow, 0.0, 1.0) * (1.0 - warm);

	// Turn at the cut between stages. In combat drift up the same diagonal as the jade.
	float angle = 0.61 + 0.43 * twist * exp(-2.2 * dot(p, p));
	vec2 along = vec2(cos(angle), -sin(angle));
	float u = dot(p, along) + pan * 0.0015 - 0.20 * time;
	float v = dot(p, vec2(-along.y, along.x));
	float arc = u + 0.16 * time;
	float bend = 0.079 * sin(7.7 * arc + 3.8 * v + time * 0.4)
		+ 0.034 * sin(14.2 * arc - 6.1 * v - time * 0.22);
	float pool = pigment(vec2(u * 3.2, v * 5.3));
	float across = v + bend + 0.15 * (pool - 0.5);
	vec2 flow = vec2(u, across);
	float wash = pigment(flow * vec2(3.7, 11.0) + 33.2);
	float brush = pigment(flow * vec2(8.0, 59.0));
	float fibre = pigment(flow * vec2(18.0, 138.0) + 5.2);

	// Vary the width and break up the edges of three curling strokes. A thin
	// trace of dry colour runs just outside each bright fold.
	float d = min(abs(across - 0.48), min(abs(across + 0.31), abs(across - 0.015)));
	float width = 0.018 + 0.074 * wash + 0.022 * fire;
	float edge = d + 0.013 * (brush - 0.5) + 0.006 * (fibre - 0.5);
	float body = 1.0 - smoothstep(-0.02, width * 2.1, edge);
	float tip = 1.0 - smoothstep(-0.003, width * 0.52, edge);
	float fleck = (1.0 - smoothstep(0.0, 0.014, abs(edge - width * 0.76)))
		* smoothstep(0.43, 0.83, brush);
	float pressure = smoothstep(0.23, 0.91, wash + 0.21 * (pool - 0.5));
	float stroke = (0.50 * body + 0.42 * tip + 0.22 * fleck)
		* (0.26 + 0.74 * pressure) * (0.80 + 0.32 * brush + 0.08 * fibre);

	// Keep the wash deep behind the choices. The chain brings the light out
	// along the grain first, with the brightest amber reserved for the crests.
	float margin = smoothstep(0.25, 0.90, length(p * vec2(1.0, 1.24)));
	float light = 0.165 + 0.24 * pool + 0.13 * wash + 0.045 * brush;
	light += stroke * (0.46 + 0.43 * fire) + fire * (0.075 + 0.16 * body);
	// Broken bands of denser ink on the light side of a fold. A little dry paper
	// on the face keeps the broad gradients quiet without making them look glossy.
	float cut = wash + 0.16 * (brush - 0.5) + 0.09 * (fibre - 0.5);
	float band = smoothstep(0.42, 0.47, cut) - smoothstep(0.63, 0.68, cut);
	light += 0.04 * (band - 0.38) + 0.055 * (fibre - 0.5) + 0.062 * fleck;
	light = mix(light, light * (0.38 + 0.21 * margin) + 0.14 * lamp * margin * stroke, warm);
	vec3 ink = mix(vec3(0.133, 0.036, 0.103), vec3(0.59, 0.094, 0.172), smoothstep(0.01, 0.49, light));
	ink = mix(ink, vec3(0.93, 0.23, 0.108), smoothstep(0.44, 0.82, light));
	ink = mix(ink, vec3(1.0, 0.70, 0.18), smoothstep(0.79, 1.36, light));
	COLOR = vec4(ink, 1.0);
}
