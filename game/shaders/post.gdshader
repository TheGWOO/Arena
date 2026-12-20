// The screen, as a modern take on a CRT: a soft bloom on what is bright, a slight colour fringe, scanlines on the
// stage's 180 pixel rows and a vignette. Each is faint; together they glue the picture.
shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap;
uniform float heat = 0.0;

void fragment() {
	vec2 uv = SCREEN_UV;
	vec3 base = textureLod(screen, uv, 0.0).rgb;
	vec3 blur = textureLod(screen, uv, 3.2).rgb * 0.5 + textureLod(screen, uv, 4.4).rgb * 0.5;
	vec3 bloom = clamp(((blur * 1.15) - 0.5) * 1.9 + 0.5, 0.0, 1.0);
	vec3 col = base + bloom * (0.16 + heat * 0.12) * 0.6;
	vec2 px = vec2(1.0 / 640.0, 0.0);
	float l = dot(textureLod(screen, uv - px, 0.0).rgb, vec3(0.33));
	float rr = dot(textureLod(screen, uv + px, 0.0).rgb, vec3(0.33));
	col += 0.05 * (l * vec3(1.0, 0.35, 0.2) + rr * vec3(0.2, 0.5, 1.0));
	col *= fract(uv.y * 180.0) > 0.75 ? 0.92 : 1.0;
	float v = smoothstep(0.55, 1.3, length((uv - 0.5) * vec2(1.6, 0.9) * 1.25));
	col *= 1.0 - 0.5 * v;
	COLOR = vec4(col, 1.0);
}
