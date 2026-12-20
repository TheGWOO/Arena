// The backdrop behind everything: a dithered pixel-art swirl on a 4-pixel grid. Calm in a fight; the flow's moments
// stir it (a victory spins it up, a new tableau draws it into a vortex). Its tones stay under the panels' L0.
// Driven by Fx.Backdrop, which integrates the turn.
shader_type canvas_item;

uniform vec2 size = vec2(640.0, 360.0);
// The swirl's eye, in canvas pixels (the board's middle).
uniform vec2 eye = vec2(313.0, 159.0);
uniform float grain = 4.0;
// The swirl's angle so far, how much it twists with distance, and how much it lights up.
uniform float turn = 0.0;
uniform float twist = 0.012;
uniform float glow = 0.0;
uniform vec4 c0 : source_color = vec4(0.063, 0.051, 0.078, 1.0);
uniform vec4 c1 : source_color = vec4(0.090, 0.071, 0.114, 1.0);
uniform vec4 c2 : source_color = vec4(0.122, 0.094, 0.153, 1.0);
uniform vec4 c3 : source_color = vec4(0.157, 0.118, 0.196, 1.0);
uniform vec4 c4 : source_color = vec4(0.204, 0.149, 0.251, 1.0);

const float BAYER[16] = float[](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0);

void fragment() {
	vec2 cell = floor(UV * size / grain);
	vec2 d = (cell - floor(eye / grain)) * vec2(1.0, 1.15);
	float r = length(d);
	float a = atan(d.y, d.x) + twist * r - turn;
	float v = 0.5 + 0.5 * sin(a * 3.0 + r * 0.11);
	v = v * (1.0 - min(1.0, r / 110.0) * 0.6) + glow * (1.0 - min(1.0, r / 90.0));
	int bx = int(mod(cell.x, 4.0)), by = int(mod(cell.y, 4.0));
	float level = clamp(floor(v * 2.6 + BAYER[by * 4 + bx] / 16.0), 0.0, 4.0);
	vec4 col = level < 0.5 ? c0 : level < 1.5 ? c1 : level < 2.5 ? c2 : level < 3.5 ? c3 : c4;
	COLOR = vec4(col.rgb, 1.0);
}
