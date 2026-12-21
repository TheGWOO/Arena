// Quiet, continuous bands across the tile faces. All other marks retain their flat ink.
shader_type canvas_item;
uniform float flow;
varying vec2 point;

void vertex() {
	point = VERTEX;
}

void fragment() {
	if (abs(COLOR.a - 0.94) < 0.004) {
		vec2 p = floor(point) * 0.023;
		float wave = p.y * 3.1 + p.x * 2.2 + sin(p.x * 2.3 + p.y + flow)
			+ 0.65 * sin(p.x * 3.8 - p.y + flow * 0.5);
		float layer = floor((1.0 + sin(wave)) * 2.5) / 5.0;
		COLOR.rgb += (layer - 0.4) * vec3(0.018, 0.066, 0.062);
	}
}
