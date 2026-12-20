using Godot;

namespace Arena.Game.View;

/// <summary>The mock-up's shader kit as Godot canvas shaders: the smoke behind the arena, the light and the post-process.</summary>
static class Shaders
{
	/// <summary>
	/// Smoke swirling around the arena, domain-warped and ordered-dithered to four tones on a 160×90 grid. Slow and
	/// cool at rest; faster and redder as the chain heats up (<c>heat</c>); <c>t</c> advances with the heat.
	/// </summary>
	public const string Swirl = """
		shader_type canvas_item;
		uniform float t = 0.0;
		uniform float heat = 0.0;
		const float BAYER[16] = float[](0., 8., 2., 10., 12., 4., 14., 6., 3., 11., 1., 9., 15., 7., 13., 5.);
		const vec3 REST[4] = vec3[](vec3(16., 13., 19.), vec3(26., 21., 30.), vec3(38., 30., 41.), vec3(53., 41., 54.));
		const vec3 HOT[4] = vec3[](vec3(28., 13., 14.), vec3(44., 19., 19.), vec3(64., 29., 25.), vec3(88., 41., 30.));
		void fragment() {
			vec2 cell = floor(UV * vec2(160.0, 90.0));
			float x = (cell.x - 80.0) / 48.0;
			float y = (cell.y - 45.0) / 48.0;
			float r = sqrt(x * x + y * y);
			float a = atan(y, x) + t * 0.5 + (1.9 - r) * 0.8;
			x = cos(a) * r;
			y = sin(a) * r;
			for (int k = 0; k < 2; k++) {
				float nx = x + 0.42 * sin(1.9 * y + t + float(k) * 1.3);
				y += 0.42 * cos(1.7 * x - t * 0.8 + float(k));
				x = nx;
			}
			float v = 0.75 * (0.5 + 0.5 * sin(3.1 * x + 2.3 * y)) + 0.25 * (0.5 + 0.5 * sin(5.3 * r - t * 2.0));
			int bi = (int(cell.y) % 4) * 4 + (int(cell.x) % 4);
			int idx = int(clamp(floor(v * 3.3 + (BAYER[bi] + 0.5) / 16.0 - 0.55), 0.0, 3.0));
			float h = min(1.0, heat * 0.9);
			COLOR = vec4(round(mix(REST[idx], HOT[idx], h)) / 255.0, 1.0);
		}
		""";

	/// <summary>
	/// The screen, as a modern take on a CRT: a soft bloom on what is bright, a slight colour fringe, scanlines on the
	/// stage's pixel rows and a vignette. Each is faint; together they glue it all.
	/// </summary>
	public const string Post = """
		shader_type canvas_item;
		uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap;
		uniform float heat = 0.0;
		void fragment() {
			vec2 uv = SCREEN_UV;
			vec3 base = textureLod(screen, uv, 0.0).rgb;
			vec3 blur = textureLod(screen, uv, 3.2).rgb * 0.5 + textureLod(screen, uv, 4.4).rgb * 0.5;
			vec3 bloom = clamp(((blur * 1.15) - 0.5) * 1.9 + 0.5, 0.0, 1.0);
			vec3 col = base + bloom * (0.16 + heat * 0.12) * 0.6;
			vec2 px = vec2(2.0 / 1280.0, 0.0);
			float l = dot(textureLod(screen, uv - px, 0.0).rgb, vec3(0.33));
			float rr = dot(textureLod(screen, uv + px, 0.0).rgb, vec3(0.33));
			col += 0.05 * (l * vec3(1.0, 0.35, 0.2) + rr * vec3(0.2, 0.5, 1.0));
			float row = fract(uv.y * 180.0);
			col *= row > 0.75 ? 0.9 : 1.0;
			vec2 p = (uv - 0.5) * vec2(1280.0, 720.0);
			float v = smoothstep(340.0, 840.0, length(p));
			col *= 1.0 - 0.5 * v;
			COLOR = vec4(col, 1.0);
		}
		""";

	/// <summary>A soft radial spot, bright at its centre: brazier light and the chain's glow, drawn additively.</summary>
	public static GradientTexture2D Spot { get; } = new()
	{
		Width = 128,
		Height = 128,
		Fill = GradientTexture2D.FillEnum.Radial,
		FillFrom = new Vector2(0.5f, 0.5f),
		FillTo = new Vector2(1, 0.5f),
		Gradient = new Gradient { Colors = [new Color(1, 1, 1, 1), new Color(1, 1, 1, 0)], Offsets = [0, 1] },
	};

	/// <summary>A radial ring, clear in the middle and bright at the edge: the screen-edge flash.</summary>
	public static GradientTexture2D Rim { get; } = new()
	{
		Width = 128,
		Height = 128,
		Fill = GradientTexture2D.FillEnum.Radial,
		FillFrom = new Vector2(0.5f, 0.5f),
		FillTo = new Vector2(1, 0.5f),
		Gradient = new Gradient { Colors = [new Color(1, 1, 1, 0), new Color(1, 1, 1, 0), new Color(1, 1, 1, 1)], Offsets = [0, 0.26f, 1] },
	};
}
