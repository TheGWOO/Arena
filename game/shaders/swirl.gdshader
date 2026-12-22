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

void fragment() {
	// Keep the curls centred on the stage even when extra margins are visible.
	vec2 canvas = 4.0 * cells;
	vec2 pixel = floor(UV * canvas);
	vec2 p = (pixel + 0.5 - 0.5 * canvas) / vec2(640.0, 360.0);
	float time = t * 1.35 + turn * 0.35;
	vec2 q = vec2(p.x * 4.0 + pan * 0.003, p.y * 2.35);
	q.y += 0.16 * sin(q.x * 3.2 + time) + 0.09 * sin(q.x * 4.3 - time);
	q.x += 0.22 * sin(q.y * 4.0 + 0.55 * sin(q.x * 3.0 + time) - time * 0.72);

	// Jade's broad undulating folds with a thin, wandering vein along each crest.
	float fold = q.x * 3.4 + q.y * 6.2 + 1.6 * sin(q.x * 2.0 + q.y * 3.5 + time * 0.6)
		+ 0.76 * cos(q.x * 3.0 - q.y * 3.6 - time) + 0.4 * twist;
	float wave = fold + 0.6 * sin(2.0 * fold - time) + 0.24 * sin(q.x * 6.0 + q.y * 9.0 + time);
	float body = 0.5 + 0.5 * sin(wave);
	float rim = pow(max(0.0, 1.0 - abs(sin(0.5 * fold + 0.14 * cos(q.x * 6.0 - time)))), 3.0);
	float margin = smoothstep(0.02, 0.48, length(p * vec2(1.12, 0.85)));
	float light = (body * 0.46 + rim * 0.43 + 0.12 * sin(q.y * 4.0 + time)) * (0.56 + 0.56 * margin)
		+ 0.105 + 0.22 * heat + 0.21 * glow;
	light = mix(light, light * 0.43 + 0.105 * lamp, warm);
	light = mix(light, floor(light * 16.0) / 16.0, 0.42);

	// Save the full amber for a chain. Keep the table in shade behind the offers.
	vec3 ink = mix(vec3(0.135, 0.035, 0.115), vec3(0.58, 0.095, 0.16), smoothstep(0.0, 0.52, light));
	ink = mix(ink, vec3(0.95, 0.25, 0.115), smoothstep(0.4, 0.88, light));
	ink = mix(ink, vec3(1.0, 0.72, 0.24), smoothstep(0.73, 1.22, light));
	float fire = clamp(heat + 1.4 * glow, 0.0, 1.0);
	ink *= mix(0.82 + 0.18 * fire, 0.74, warm);
	float grain = fract(52.982 * fract(dot(pixel, vec2(0.06711056, 0.00583715))));
	COLOR = vec4(ink + vec3((grain - 0.5) * 0.014), 1.0);
}
