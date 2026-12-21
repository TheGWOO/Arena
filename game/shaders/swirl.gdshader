// Smoke swirling around the arena, domain-warped and ordered-dithered to two hard tones, one tone a 4-canvas-pixel cell
// (`cells`: 160x90 on the 640x360 canvas; Fx.Smoke sets it to cover a wider or taller window).
// Slow and cool at rest; faster and redder as the chain heats up. t advances with the heat.
// The flow's moments stir it through Fx.Backdrop: an extra turn, a spiral twist, a glow at the eye (0 at rest).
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

const float BAYER[16] = float[](0., 8., 2., 10., 12., 4., 14., 6., 3., 11., 1., 9., 15., 7., 13., 5.);
const vec3 REST[4] = vec3[](vec3(16., 13., 19.), vec3(26., 21., 30.), vec3(38., 30., 41.), vec3(53., 41., 54.));
const vec3 WARM[4] = vec3[](vec3(18., 13., 11.), vec3(31., 22., 16.), vec3(47., 32., 20.), vec3(66., 45., 24.));
const vec3 HOT[4] = vec3[](vec3(28., 13., 14.), vec3(44., 19., 19.), vec3(64., 29., 25.), vec3(88., 41., 30.));

void fragment() {
	vec2 cell = floor(UV * cells);
	vec2 eye = floor(cells * 0.5);
	float x = (cell.x - eye.x) / 48.0;
	float y = (cell.y - eye.y) / 48.0;
	float r = sqrt(x * x + y * y);
	float a = atan(y, x) + t * 0.5 + (1.9 - r) * 0.8 + twist * r - turn;
	// The pan drifts the smoke itself, not the vortex's eye, so it never wanders off the screen.
	x = cos(a) * r + pan / 96.0;
	y = sin(a) * r;
	for (int k = 0; k < 2; k++) {
		float nx = x + 0.42 * sin(1.9 * y + t + float(k) * 1.3);
		y += 0.42 * cos(1.7 * x - t * 0.8 + float(k));
		x = nx;
	}
	float v = 0.75 * (0.5 + 0.5 * sin(3.1 * x + 2.3 * y)) + 0.25 * (0.5 + 0.5 * sin(5.3 * r - t * 2.0));
	v += glow * max(0.0, 1.0 - r * 0.6);
	float pool = max(0.0, 1.0 - length(vec2((cell.x - eye.x) / 1.6, cell.y - (eye.y - 28.0))) / 34.0);
	v = mix(v, v * 0.55 + pool * 0.9 - 0.12, lamp);
	int bi = (int(cell.y) % 4) * 4 + (int(cell.x) % 4);
	// flat pixel art: a hard two-tone pattern, the two darkest tones only
	int idx = int(clamp(floor(v * 1.2 + (BAYER[bi] + 0.5) / 16.0 - 0.55), 0.0, 1.0));
	float h = min(1.0, heat * 0.9);
	COLOR = vec4(round(mix(mix(REST[idx], HOT[idx], h), WARM[idx], warm)) / 255.0, 1.0);
}
