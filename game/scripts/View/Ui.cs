using Godot;

namespace Arena.Game.View;

/// <summary>
/// The look of the mock-up (docs/art/mockup.html), ported to Godot: its palette, its 5×7 pixel font, its slabs, pips,
/// value boxes, emblems and foil. Everything is drawn on a 1280×720 canvas (the project's base size), over a 320×180
/// pixel stage scaled ×4. <see cref="Alpha"/> and <see cref="Time"/> stand in for the canvas's globalAlpha and clock.
/// </summary>
static class Ui
{
	public const int W = 1280, H = 720, PX = 4, N = 7, CS = 19, C = CS * PX, LBX = 81, LBY = 23, BX = LBX * PX, BY = LBY * PX;

	public static readonly Color Gold = new("ffb81c"), Red = new("ff4a3d"), Teal = new("3ec7c0"), Violet = new("b36bff"),
		Blue = new("79aee8"), Ember = new("ff8a2a"), Ink = new("141017"), Panel = new("201b25"), Panel2 = new("29232f"),
		Line = new("3b3343"), Line2 = new("5a4e64"), Text = new("f4ecdf"), Dim = new("a197a8"), White = new(1, 1, 1),
		Shadow = new(0, 0, 0, 0.55f);

	/// <summary>The presentation's clock in milliseconds (the mock-up's <c>gt</c>), for waves and pulses.</summary>
	public static double Time { get; set; }

	/// <summary>A multiplier on every colour's alpha, like a canvas's globalAlpha.</summary>
	public static float Alpha { get; set; } = 1;

	public static Color Shade(Color c, float f) => new(Math.Clamp(c.R * f, 0, 1), Math.Clamp(c.G * f, 0, 1), Math.Clamp(c.B * f, 0, 1), c.A);

	public static Color A(Color c, float a) => new(c.R, c.G, c.B, c.A * a);

	public static float Hash(int a, int b, int c)
	{
		var h = unchecked(a * 374761393 + b * 668265263 + c * 1103515245);
		h = unchecked((h ^ (int)((uint)h >> 13)) * 1274126177);
		return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296f;
	}

	public static void R(CanvasItem g, float x, float y, float w, float h, Color c)
	{
		if (w <= 0 || h <= 0)
			return;
		g.DrawRect(new Rect2(x, y, w, h), Alpha >= 1 ? c : A(c, Alpha));
	}

	public static bool In(Vector2? p, float x, float y, float w, float h) =>
		p is { } q && q.X >= x && q.X < x + w && q.Y >= y && q.Y < y + h;

	// ---- The pixel font: 5×7 capitals with French accents, for every number, title and label ----

	static readonly Dictionary<char, string[]> G5 = new()
	{
		['0'] = ["01110", "10001", "10011", "10101", "11001", "10001", "01110"], ['1'] = ["00100", "01100", "00100", "00100", "00100", "00100", "01110"],
		['2'] = ["01110", "10001", "00001", "00010", "00100", "01000", "11111"], ['3'] = ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
		['4'] = ["00010", "00110", "01010", "10010", "11111", "00010", "00010"], ['5'] = ["11111", "10000", "11110", "00001", "00001", "10001", "01110"],
		['6'] = ["00110", "01000", "10000", "11110", "10001", "10001", "01110"], ['7'] = ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
		['8'] = ["01110", "10001", "10001", "01110", "10001", "10001", "01110"], ['9'] = ["01110", "10001", "10001", "01111", "00001", "00010", "01100"],
		['A'] = ["01110", "10001", "10001", "11111", "10001", "10001", "10001"], ['B'] = ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
		['C'] = ["01110", "10001", "10000", "10000", "10000", "10001", "01110"], ['D'] = ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
		['E'] = ["11111", "10000", "10000", "11110", "10000", "10000", "11111"], ['F'] = ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
		['G'] = ["01110", "10001", "10000", "10111", "10001", "10001", "01111"], ['H'] = ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
		['I'] = ["111", "010", "010", "010", "010", "010", "111"], ['J'] = ["00111", "00010", "00010", "00010", "00010", "10010", "01100"],
		['K'] = ["10001", "10010", "10100", "11000", "10100", "10010", "10001"], ['L'] = ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
		['M'] = ["10001", "11011", "10101", "10101", "10001", "10001", "10001"], ['N'] = ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
		['O'] = ["01110", "10001", "10001", "10001", "10001", "10001", "01110"], ['P'] = ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
		['Q'] = ["01110", "10001", "10001", "10001", "10101", "10010", "01101"], ['R'] = ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
		['S'] = ["01111", "10000", "10000", "01110", "00001", "00001", "11110"], ['T'] = ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
		['U'] = ["10001", "10001", "10001", "10001", "10001", "10001", "01110"], ['V'] = ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
		['W'] = ["10001", "10001", "10001", "10101", "10101", "10101", "01010"], ['X'] = ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
		['Y'] = ["10001", "10001", "01010", "00100", "00100", "00100", "00100"], ['Z'] = ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
		['+'] = ["00000", "00100", "00100", "11111", "00100", "00100", "00000"], ['×'] = ["00000", "10001", "01010", "00100", "01010", "10001", "00000"],
		['?'] = ["01110", "10001", "00001", "00010", "00100", "00000", "00100"], ['/'] = ["001", "001", "010", "010", "010", "100", "100"],
		['-'] = ["000", "000", "000", "111", "000", "000", "000"], ['\''] = ["1", "1", "0", "0", "0", "0", "0"], ['.'] = ["0", "0", "0", "0", "0", "0", "1"],
		[':'] = ["0", "0", "1", "0", "0", "1", "0"], ['·'] = ["0", "0", "0", "1", "0", "0", "0"], ['!'] = ["1", "1", "1", "1", "1", "0", "1"],
		['('] = ["01", "10", "10", "10", "10", "10", "01"], [')'] = ["10", "01", "01", "01", "01", "01", "10"], [','] = ["0", "0", "0", "0", "0", "1", "1"],
	};

	static readonly Dictionary<string, string[]> Marks = new()
	{
		["acute"] = ["001", "010"], ["grave"] = ["100", "010"], ["circ"] = ["010", "101"], ["ced"] = ["010", "100"],
	};

	static readonly Dictionary<char, (char Base, string Mark)> Composed = new()
	{
		['É'] = ('E', "acute"), ['È'] = ('E', "grave"), ['Ê'] = ('E', "circ"), ['À'] = ('A', "grave"), ['Â'] = ('A', "circ"),
		['Î'] = ('I', "circ"), ['Ô'] = ('O', "circ"), ['Û'] = ('U', "circ"), ['Ç'] = ('C', "ced"),
	};

	sealed record Glyph(string[] Rows, string[]? Mark = null, bool Below = false);

	static Glyph? GlyphOf(char ch)
	{
		if (Composed.TryGetValue(ch, out var c))
			return new Glyph(G5[c.Base], Marks[c.Mark], c.Mark == "ced");
		return G5.TryGetValue(ch, out var rows) ? new Glyph(rows) : null;
	}

	static int Gw(Glyph? g) => g is null ? 3 : g.Rows[0].Length;

	public static float PixWidth(string s, float k, float ls = 0)
	{
		s = s.ToUpperInvariant();
		float w = 0;
		foreach (var ch in s)
			w += (Gw(GlyphOf(ch)) + 1) * k + ls;
		return w - k - ls;
	}

	public enum Align { Left, Center, Right }

	/// <summary>Draws text in the pixel font; y is its middle. Outline and shadow as in the mock-up; wave bobs letters.</summary>
	public static float PixText(CanvasItem g, string s, float x, float y, float k, Color col, Align align = Align.Center,
		Color? outline = null, Color? shadow = null, float wave = 0, float ls = 0)
	{
		s = s.ToUpperInvariant();
		var w = PixWidth(s, k, ls);
		var x0 = align == Align.Center ? x - w / 2 : align == Align.Right ? x - w : x;
		var y0 = y - 3.5f * k;
		void Draw(float dx, float dy, Color c)
		{
			var cx = x0;
			var i = 0;
			foreach (var ch in s)
			{
				var gl = GlyphOf(ch);
				var gwid = Gw(gl);
				if (gl is not null)
				{
					var wy = wave != 0 ? MathF.Round(MathF.Sin((float)(Time * 0.006) + i * 0.7f) * wave) : 0;
					void Px(float c2, float r) => R(g, MathF.Round(cx + c2 * k + dx), MathF.Round(y0 + r * k + dy + wy), k, k, c);
					for (var r = 0; r < gl.Rows.Length; r++)
					{
						for (var c2 = 0; c2 < gl.Rows[r].Length; c2++)
						{
							if (gl.Rows[r][c2] == '1')
								Px(c2, r);
						}
					}
					if (gl.Mark is { } mark)
					{
						var off = (gwid - 3) / 2;
						for (var r = 0; r < mark.Length; r++)
						{
							for (var c2 = 0; c2 < 3; c2++)
							{
								if (mark[r][c2] == '1')
									Px(c2 + off, gl.Below ? 7 + r : r - 2.5f);
							}
						}
					}
				}
				cx += (gwid + 1) * k + ls;
				i++;
			}
		}
		if (outline is { } o)
		{
			var d = Math.Max(2, MathF.Round(k / 2));
			foreach (var (dx, dy) in new[] { (-d, 0f), (d, 0f), (0f, -d), (0f, d), (-d, -d), (d, d), (-d, d), (d, -d) })
				Draw(dx, dy, o);
		}
		if (shadow is { } sh)
			Draw(0, Math.Max(2, MathF.Round(k * 0.6f)), sh);
		Draw(0, 0, col);
		return w;
	}

	/// <summary>A small label: pixel font, size 2, a hard shadow, letters spaced.</summary>
	public static float Label(CanvasItem g, string s, float x, float y, Color? col = null, float k = 2, Align align = Align.Left) =>
		PixText(g, s, x, y, k, col ?? Dim, align, shadow: Shadow, ls: k);

	/// <summary>Abbreviates a large number so it fits a plate: 12.5K, 3.2M.</summary>
	public static string Number(long n) => n switch
	{
		< 10_000 => n.ToString(System.Globalization.CultureInfo.InvariantCulture),
		< 1_000_000 => Short(n / 1000.0) + "K",
		< 1_000_000_000 => Short(n / 1_000_000.0) + "M",
		_ => Short(n / 1_000_000_000.0) + "B",
	};

	static string Short(double v) => v < 100 ? v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : Math.Floor(v).ToString(System.Globalization.CultureInfo.InvariantCulture);

	// ---- Sentences: a plain sans for reading, with coloured tags ----

	static SystemFont? sans, sansBold;

	static Font Sans(bool bold)
	{
		SystemFont Make(int weight) => new() { FontNames = ["Bahnschrift", "Arial Narrow", "Arial"], FontWeight = weight, Antialiasing = TextServer.FontAntialiasing.Gray };
		return bold ? sansBold ??= Make(700) : sans ??= Make(400);
	}

	public static float SansWidth(string s, int size, bool bold = false) => Sans(bold).GetStringSize(s, HorizontalAlignment.Left, -1, size).X;

	/// <summary>Draws a line of sans text; y is its middle.</summary>
	public static void Txt(CanvasItem g, string s, float x, float y, int size, Color col, Align align = Align.Center, bool bold = false)
	{
		var font = Sans(bold);
		var w = font.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
		var x0 = align == Align.Center ? x - w / 2 : align == Align.Right ? x - w : x;
		var baseline = y + (font.GetAscent(size) - font.GetDescent(size)) / 2;
		g.DrawString(font, new Vector2(x0, baseline), s, HorizontalAlignment.Left, -1, size, A(col, Alpha));
	}

	static readonly Dictionary<string, Color> Tags = new() { ["gold"] = Gold, ["red"] = Red, ["teal"] = Teal, ["violet"] = Violet, ["blue"] = Blue };

	static IEnumerable<(string Text, Color? Tag)> Parts(string line)
	{
		foreach (var part in System.Text.RegularExpressions.Regex.Split(line, @"(\{\w+:[^}]+\})"))
		{
			if (part.Length == 0)
				continue;
			var m = System.Text.RegularExpressions.Regex.Match(part, @"^\{(\w+):([^}]+)\}$");
			yield return m.Success ? (m.Groups[2].Value, Tags[m.Groups[1].Value]) : (part, null);
		}
	}

	public static float RichWidth(string line, int size) =>
		Parts(line).Sum(p => p.Tag is null ? SansWidth(p.Text, size) : SansWidth(p.Text, size, true) + 14);

	/// <summary>A sentence where <c>{gold:+2 Mult}</c> draws on a small pill of that colour, so the number stands out.</summary>
	public static void Rich(CanvasItem g, string line, float x, float y, int size, Color? col = null)
	{
		foreach (var (text, tag) in Parts(line))
		{
			if (tag is { } t)
			{
				var w = SansWidth(text, size, true) + 12;
				R(g, x, y - size / 2f - 3, w, size + 6, Shade(t, 0.42f));
				R(g, x, y + size / 2f + 1, w, 2, t);
				Txt(g, text, x + 6, y + 1, size, t == Gold ? new Color("ffe2a0") : White, Align.Left, bold: true);
				x += w + 2;
			}
			else
			{
				Txt(g, text, x, y, size, col ?? Dim, Align.Left);
				x += SansWidth(text, size);
			}
		}
	}

	// ---- Slabs, pips, value boxes ----

	/// <summary>
	/// A slab on the 4-pixel grid: notched corners, a lit top edge, a shaded lip so it reads as thick, and a soft
	/// shadow beneath so it floats over the arena.
	/// </summary>
	public static void Pbox(CanvasItem g, float x, float y, float w, float h, Color? fill = null, Color? border = null,
		bool shadow = true, bool floating = false, float lip = 4, Color? hi = null, bool noHi = false)
	{
		var f = fill ?? Panel;
		var b = border ?? Line;
		if (shadow)
		{
			var blur = floating ? 22f : 10f;
			var oy = floating ? 10f : 5f;
			for (var i = 3; i >= 1; i--)
			{
				var e = blur * i / 4;
				R(g, x - e + 4, y + oy - e, w + 2 * e - 8, h + 2 * e, new Color(0, 0, 0, 0.11f));
			}
			R(g, x + 4, y + oy, w - 8, h, new Color(0, 0, 0, 0.3f));
		}
		R(g, x + 4, y, w - 8, h, b);
		R(g, x, y + 4, w, h - 8, b);
		R(g, x + 4, y + 4, w - 8, h - 8, f);
		if (lip > 0 && h > 16)
			R(g, x + 4, y + h - 4 - lip, w - 8, lip, Shade(f, 0.72f));
		if (!noHi)
			R(g, x + 4, y + 4, w - 8, 4, hi ?? new Color(1, 1, 1, 0.07f));
	}

	public static void Pips(CanvasItem g, float x, float y, int n, int full, Color col, float size = 14, float gap = 22)
	{
		for (var i = 0; i < n; i++)
		{
			var px = x + i * gap;
			if (i < full)
			{
				R(g, px, y - size / 2, size, size, col);
				R(g, px, y - size / 2, size, 3, new Color(1, 1, 1, 0.35f));
				R(g, px, y + size / 2 - 3, size, 3, new Color(0, 0, 0, 0.3f));
			}
			else
			{
				R(g, px, y - size / 2, size, size, Line);
				R(g, px + 3, y - size / 2 + 3, size - 6, size - 6, Ink);
			}
		}
	}

	/// <summary>A value box in the colour of its meaning: a dark tint, a bright rim, a white number.</summary>
	public static void ValueBox(CanvasItem g, float x, float y, float w, float h, Color col, string v, float k = 4)
	{
		Pbox(g, x, y, w, h, Shade(col, 0.32f), col, shadow: false, hi: new Color(1, 1, 1, 0.1f));
		PixText(g, v, x + w / 2, y + h / 2 - 1, k, White, shadow: Shade(col, 0.18f));
	}

	/// <summary>A foil glint: a light band sweeping across the item, drawn in 4-pixel steps.</summary>
	public static void Foil(CanvasItem g, float x, float y, float w, float h, float p, float a = 0.22f)
	{
		if (p is < 0 or > 1)
			return;
		var cx = x - w * 0.4f + p * w * 1.8f;
		var origin = new Vector2(cx - 40, y);
		var d = new Vector2(80, h);
		var len2 = d.LengthSquared();
		for (var yy = y + 4; yy < y + h - 4; yy += 4)
		{
			for (var xx = x + 4; xx < x + w - 4; xx += 4)
			{
				var t = (new Vector2(xx + 2, yy + 2) - origin).Dot(d) / len2;
				if (t is <= 0 or >= 1)
					continue;
				var k = 1 - Math.Abs(2 * t - 1);
				R(g, xx, yy, 4, 4, new Color(1, 0.94f, 0.86f, a * k));
			}
		}
	}

	// ---- Emblems for spells and relics, drawn in a unit square (-1..1) ----

	public static void Emblem(CanvasItem g, string kind, Vector2 at, float s, Color col)
	{
		Vector2 P(float x, float y) => at + new Vector2(x, y) * s;
		void Poly(params (float X, float Y)[] pts) => g.DrawColoredPolygon(pts.Select(p => P(p.X, p.Y)).ToArray(), A(col, Alpha));
		void Box(float x, float y, float w, float h) => Poly((x, y), (x + w, y), (x + w, y + h), (x, y + h));
		switch (kind)
		{
			case "sword":
				Poly((0, -1), (0.16f, -0.72f), (0.16f, 0.36f), (-0.16f, 0.36f), (-0.16f, -0.72f));
				Box(-0.56f, 0.34f, 1.12f, 0.17f);
				Box(-0.09f, 0.5f, 0.18f, 0.34f);
				Box(-0.15f, 0.82f, 0.3f, 0.18f);
				break;
			case "wall":
				for (var r = 0; r < 3; r++)
				{
					for (var c = 0; c < 3; c++)
					{
						var off = r % 2 == 1 ? -0.32f : 0;
						var x = -0.8f + off + c * 0.62f;
						if (x > 0.5f)
							continue;
						var x0 = Math.Max(-0.8f, x);
						Box(x0, -0.6f + r * 0.42f, Math.Min(0.55f, 0.8f - x0), 0.34f);
					}
				}
				break;
			case "wind":
				foreach (var (y, l) in new[] { (-0.4f, 0.9f), (0f, 1.2f), (0.4f, 0.7f) })
				{
					var pts = new List<Vector2> { P(-0.7f, y) };
					var c = new Vector2(-0.7f + l, y - 0.15f);
					for (var i = 0; i <= 8; i++)
					{
						var a = Mathf.Pi / 2 - i * Mathf.Pi / 8;
						pts.Add(at + (c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 0.15f) * s);
					}
					g.DrawPolyline(pts.ToArray(), A(col, Alpha), 0.13f * s);
				}
				break;
			case "fang":
				Poly((-0.6f, -0.6f), (0.6f, -0.6f), (0.1f, 0.8f), (-0.1f, 0.8f));
				break;
			case "push":
				Poly((-0.8f, -0.25f), (0.2f, -0.25f), (0.2f, -0.6f), (0.85f, 0), (0.2f, 0.6f), (0.2f, 0.25f), (-0.8f, 0.25f));
				break;
			case "lance":
				Box(-0.95f, -0.08f, 1.4f, 0.16f);
				Poly((0.4f, -0.32f), (0.98f, 0), (0.4f, 0.32f));
				Box(-0.95f, -0.22f, 0.12f, 0.44f);
				break;
			case "chevrons":
				foreach (var o in new[] { -0.5f, 0.15f })
					Poly((o - 0.2f, -0.6f), (o + 0.1f, -0.6f), (o + 0.5f, 0), (o + 0.1f, 0.6f), (o - 0.2f, 0.6f), (o + 0.2f, 0));
				break;
		}
	}
}
