// The board turns over between two fights. Cover: each tile of the board, with what stands on it, tips over on its
// horizontal axis and shows its dark back, row after row from the top (the door's side), one row per stone clack of
// the sound. The backs, with a flat table beside them, are where the choices are laid. Reveal: the backs tip over the
// other way onto the next fight, live under them. Used on the full-screen wipe by Fx.Kit's Cover and Reveal.
shader_type canvas_item;

// What is drawn under the wipe: the old fight (cover) or the next one (reveal).
uniform sampler2D screen : hint_screen_texture, filter_nearest;

uniform float progress : hint_range(0.0, 1.0) = 0.0;
// 0: the board turns over (cover); 1: it turns back onto the next fight (reveal).
uniform float reveal = 0.0;
// The wipe's size, the board's top-left and a cell, in canvas pixels (View/Ui).
uniform vec2 size = vec2(640.0, 360.0);
uniform vec2 origin = vec2(180.0, 26.0);
uniform float cell = 38.0;
uniform float cells = 7.0;
// A row starts every `row_ms` and its tiles take `flip_ms` to tip over (Fx.Kit's timings).
uniform float row_ms = 35.0;
uniform float flip_ms = 70.0;
// Each tile starts up to `jitter_ms` after its row, so the wave breathes instead of marching.
uniform float jitter_ms = 30.0;
// The table beside the board, covered as the board turns (x, y, width, height in canvas pixels; zero for none).
uniform vec4 table = vec4(0.0);
uniform vec4 back : source_color = vec4(0.078, 0.063, 0.098, 1.0);
uniform vec4 groove : source_color = vec4(0.133, 0.106, 0.161, 1.0);
uniform vec4 inlay : source_color = vec4(0.141, 0.114, 0.169, 1.0);
uniform vec4 pit : source_color = vec4(0.024, 0.016, 0.031, 1.0);
uniform vec4 lit : source_color = vec4(1.0, 0.86, 0.58, 1.0);

float jitter(vec2 id) {
	return fract(sin(dot(id + reveal * 13.0, vec2(127.1, 311.7))) * 43758.5453);
}

// A tile's back: a groove at its edge and an inlaid square ring, like the mock-up's.
vec3 back_at(vec2 q) {
	float e = min(min(q.x, q.y), min(cell - q.x, cell - q.y));
	if (e < 1.0)
		return groove.rgb;
	if (e >= 9.0 && e < 10.0)
		return inlay.rgb;
	return back.rgb;
}

void fragment() {
	vec2 q_px = UV * size;
	vec2 p = floor(q_px) + 0.5;
	// Screen UV per canvas pixel, taken here in uniform control flow.
	vec2 per_px = vec2(dFdx(SCREEN_UV.x) / dFdx(q_px.x), dFdy(SCREEN_UV.y) / dFdy(q_px.y));
	vec2 g = (p - origin) / cell;
	vec2 id = floor(g);
	bool on_board = id.x >= 0.0 && id.y >= 0.0 && id.x < cells && id.y < cells;
	float total = (cells - 1.0) * row_ms + jitter_ms + flip_ms;
	float now = progress * total;

	if (!on_board) {
		bool on_table = p.x >= table.x && p.y >= table.y && p.x < table.x + table.z && p.y < table.y + table.w;
		// The table lies down with the first rows and lifts with the last.
		float a = reveal < 0.5 ? smoothstep(80.0, 280.0, now) : 1.0 - smoothstep(total - 120.0, total + 40.0, now);
		COLOR = vec4(back.rgb, on_table ? a : 0.0);
	} else {
		float k = clamp((now - id.y * row_ms - jitter(id) * jitter_ms) / flip_ms, 0.0, 1.0);
		vec2 f = g - id;
		// Untouched rows let the live board through: the old one before it turns, the new one once it has.
		if ((reveal < 0.5 && k <= 0.0) || (reveal > 0.5 && k >= 1.0)) {
			COLOR = vec4(0.0);
		} else {
			float angle = k * PI;
			float c = abs(cos(angle));
			float d = f.y - 0.5;
			// The first face shows until the tile is edge-on, then the second; the backs are what the cover ends on.
			bool first = angle < PI * 0.5;
			bool shows_back = reveal < 0.5 ? !first : first;
			if (abs(d) > c * 0.5) {
				COLOR = pit;
			} else {
				float y = 0.5 + d / max(c, 0.001);
				vec2 q = vec2(f.x, y) * cell;
				vec3 col;
				if (shows_back) {
					col = back_at(q);
				} else {
					// The live board's pixel that this part of the tile carries, read back from under the wipe.
					col = textureLod(screen, SCREEN_UV + vec2(0.0, (y - f.y) * cell) * per_px, 0.0).rgb;
				}
				// Light catches the tile while it turns; its leading edge is lit.
				float turn = 1.0 - c;
				col = mix(col, col * 1.8, turn * 0.6);
				float rim = 1.5 / (cell * max(c, 0.05));
				float edge = step(0.5 - rim, abs(d) / max(c, 0.001)) * step(0.02, turn);
				col = mix(col, lit.rgb, edge * 0.7 * turn);
				COLOR = vec4(col, 1.0);
			}
		}
	}
}
