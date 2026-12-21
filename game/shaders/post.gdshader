// A touch of bloom on the brightest ink. Protect small glyphs at the edges.
shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap;
uniform float heat = 0.0;
uniform vec2 canvas = vec2(640.0, 360.0);

void fragment() {
	vec2 uv = SCREEN_UV;
	vec3 base = textureLod(screen, uv, 0.0).rgb;
	vec3 blur = textureLod(screen, uv, 3.2).rgb * 0.5 + textureLod(screen, uv, 4.4).rgb * 0.5;
	vec3 bloom = clamp(((blur * 1.15) - 0.5) * 1.9 + 0.5, 0.0, 1.0);
	vec3 col = base + bloom * (0.16 + heat * 0.12) * 0.6;
	float v = smoothstep(0.55, 1.3, length((uv - 0.5) * vec2(canvas.x / canvas.y, 1.0)));
	COLOR = vec4(col * (1.0 - 0.09 * v), 1.0);
}
