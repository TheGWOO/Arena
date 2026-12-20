// The cut between two fights: dark tiles flip in a wave on the board's grid, from the door's side (the top) down and
// from the middle column out, then flip away the same way. Used on the full-screen wipe by Fx.Kit's Cover and Reveal.
shader_type canvas_item;

uniform float progress : hint_range(0.0, 1.0) = 0.0;
// 0: the tiles flip in (cover); 1: they flip away (reveal).
uniform float reveal = 0.0;
// The wipe's size, the board's top-left and a cell, in canvas pixels (View/Ui).
uniform vec2 size = vec2(640.0, 360.0);
uniform vec2 origin = vec2(180.0, 26.0);
uniform float cell = 38.0;
// How many rows of the wave one tile's flip lasts, and how far the side columns lag.
uniform float span = 3.0;
uniform float lag = 0.35;
uniform vec4 face : source_color = vec4(0.043, 0.031, 0.063, 1.0);
uniform vec4 lit : source_color = vec4(0.36, 0.31, 0.40, 1.0);

void fragment() {
	vec2 p = UV * size;
	vec2 g = (p - origin) / cell;
	vec2 id = floor(g);
	vec2 f = fract(g);
	float top = ceil(origin.y / cell);
	float rows = ceil((size.y - origin.y) / cell) + top;
	float side = max(ceil(origin.x / cell) + 3.0, ceil((size.x - origin.x) / cell) - 3.0);
	float order = id.y + top + abs(id.x - 3.0) * lag;
	float last = rows + side * lag;
	float local = clamp((progress * (last + span) - order) / span, 0.0, 1.0);
	local = local * local * (3.0 - 2.0 * local);
	float cover = mix(local, 1.0 - local, reveal);
	// A tile turning on its horizontal axis: a band around its middle, its near edge lit while it turns.
	float half_band = cover * 0.5;
	float d = abs(f.y - 0.5);
	float on = cover >= 0.999 ? 1.0 : step(d, half_band);
	float rim = 1.5 / cell;
	float edge = step(half_band - rim, d) * (1.0 - step(0.999, cover)) * step(f.y, 0.5);
	vec4 col = mix(face, lit, edge * 0.8 + (1.0 - cover) * 0.25);
	COLOR = vec4(col.rgb, on);
}
