using Godot;

namespace Arena.Game.View;

/// <summary>
/// One hand-made 5×7 pixel font, with French accents, for every number, title and short label (the art direction's
/// typography). Text is drawn as rectangles, so it stays crisp at any scale.
/// </summary>
static class PixelFont
{
	public enum Align { Left, Center, Right }

	static readonly Dictionary<char, string[]> Glyphs = new()
	{
		['0'] = ["01110", "10001", "10011", "10101", "11001", "10001", "01110"],
		['1'] = ["00100", "01100", "00100", "00100", "00100", "00100", "01110"],
		['2'] = ["01110", "10001", "00001", "00010", "00100", "01000", "11111"],
		['3'] = ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
		['4'] = ["00010", "00110", "01010", "10010", "11111", "00010", "00010"],
		['5'] = ["11111", "10000", "11110", "00001", "00001", "10001", "01110"],
		['6'] = ["00110", "01000", "10000", "11110", "10001", "10001", "01110"],
		['7'] = ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
		['8'] = ["01110", "10001", "10001", "01110", "10001", "10001", "01110"],
		['9'] = ["01110", "10001", "10001", "01111", "00001", "00010", "01100"],
		['A'] = ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
		['B'] = ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
		['C'] = ["01110", "10001", "10000", "10000", "10000", "10001", "01110"],
		['D'] = ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
		['E'] = ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
		['F'] = ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
		['G'] = ["01110", "10001", "10000", "10111", "10001", "10001", "01111"],
		['H'] = ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
		['I'] = ["111", "010", "010", "010", "010", "010", "111"],
		['J'] = ["00111", "00010", "00010", "00010", "00010", "10010", "01100"],
		['K'] = ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
		['L'] = ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
		['M'] = ["10001", "11011", "10101", "10101", "10001", "10001", "10001"],
		['N'] = ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
		['O'] = ["01110", "10001", "10001", "10001", "10001", "10001", "01110"],
		['P'] = ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
		['Q'] = ["01110", "10001", "10001", "10001", "10101", "10010", "01101"],
		['R'] = ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
		['S'] = ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
		['T'] = ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
		['U'] = ["10001", "10001", "10001", "10001", "10001", "10001", "01110"],
		['V'] = ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
		['W'] = ["10001", "10001", "10001", "10101", "10101", "10101", "01010"],
		['X'] = ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
		['Y'] = ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
		['Z'] = ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
		['+'] = ["00000", "00100", "00100", "11111", "00100", "00100", "00000"],
		['×'] = ["00000", "10001", "01010", "00100", "01010", "10001", "00000"],
		['?'] = ["01110", "10001", "00001", "00010", "00100", "00000", "00100"],
		['/'] = ["001", "001", "010", "010", "010", "100", "100"],
		['-'] = ["000", "000", "000", "111", "000", "000", "000"],
		['\''] = ["1", "1", "0", "0", "0", "0", "0"],
		['.'] = ["0", "0", "0", "0", "0", "0", "1"],
		[','] = ["00", "00", "00", "00", "00", "01", "10"],
		[':'] = ["0", "0", "1", "0", "0", "1", "0"],
		['!'] = ["1", "1", "1", "1", "1", "0", "1"],
		['('] = ["01", "10", "10", "10", "10", "10", "01"],
		[')'] = ["10", "01", "01", "01", "01", "01", "10"],
	};

	static readonly Dictionary<string, string[]> Marks = new()
	{
		["acute"] = ["001", "010"],
		["grave"] = ["100", "010"],
		["circ"] = ["010", "101"],
		["ced"] = ["010", "100"],
	};

	static readonly Dictionary<char, (char Base, string Mark)> Composed = new()
	{
		['É'] = ('E', "acute"),
		['È'] = ('E', "grave"),
		['Ê'] = ('E', "circ"),
		['À'] = ('A', "grave"),
		['Â'] = ('A', "circ"),
		['Î'] = ('I', "circ"),
		['Ô'] = ('O', "circ"),
		['Û'] = ('U', "circ"),
		['Ç'] = ('C', "ced"),
	};

	static (string[]? Rows, string[]? Mark, bool Below) Glyph(char ch)
	{
		if (Composed.TryGetValue(ch, out var c))
			return (Glyphs[c.Base], Marks[c.Mark], c.Mark == "ced");
		return Glyphs.TryGetValue(ch, out var rows) ? (rows, null, false) : (null, null, false);
	}

	static int GlyphWidth(char ch) => Glyph(ch).Rows?[0].Length ?? 3;

	public static float Width(string text, float k, float spacing = 0)
	{
		text = text.ToUpperInvariant();
		var w = 0f;
		foreach (var ch in text)
			w += (GlyphWidth(ch) + 1) * k + spacing;
		return Math.Max(0, w - k - spacing);
	}

	/// <summary>Draws text with its vertical centre at <paramref name="at"/>.Y.</summary>
	public static void Draw(CanvasItem g, string text, Vector2 at, float k, Color color, Align align = Align.Center,
		Color? outline = null, Color? shadow = null, float spacing = 0)
	{
		text = text.ToUpperInvariant();
		var w = Width(text, k, spacing);
		var x0 = align switch { Align.Center => at.X - w / 2, Align.Right => at.X - w, _ => at.X };
		var y0 = at.Y - 3.5f * k;
		if (outline is { } o)
		{
			var d = Math.Max(2, MathF.Round(k / 2));
			foreach (var (dx, dy) in new[] { (-d, 0f), (d, 0f), (0f, -d), (0f, d), (-d, -d), (d, d), (-d, d), (d, -d) })
				Pass(g, text, x0 + dx, y0 + dy, k, o, spacing);
		}
		if (shadow is { } s)
			Pass(g, text, x0, y0 + Math.Max(2, MathF.Round(k * 0.6f)), k, s, spacing);
		Pass(g, text, x0, y0, k, color, spacing);
	}

	static void Pass(CanvasItem g, string text, float x, float y, float k, Color color, float spacing)
	{
		foreach (var ch in text)
		{
			var (rows, mark, below) = Glyph(ch);
			var gw = rows?[0].Length ?? 3;
			if (rows is not null)
			{
				for (var r = 0; r < rows.Length; r++)
				{
					for (var c = 0; c < rows[r].Length; c++)
					{
						if (rows[r][c] == '1')
							g.DrawRect(new Rect2(MathF.Round(x + c * k), MathF.Round(y + r * k), k, k), color);
					}
				}
				if (mark is not null)
				{
					var off = (gw - 3) / 2;
					for (var r = 0; r < mark.Length; r++)
					{
						for (var c = 0; c < 3; c++)
						{
							if (mark[r][c] == '1')
								g.DrawRect(new Rect2(MathF.Round(x + (c + off) * k), MathF.Round(y + (below ? 7 + r : r - 2.5f) * k), k, k), color);
						}
					}
				}
			}
			x += (gw + 1) * k + spacing;
		}
	}

	/// <summary>Big numbers abbreviated past 10,000 (12.4K, 3.1M), as Balatro does.</summary>
	public static string Number(long n)
	{
		if (Math.Abs(n) < 10_000)
			return n.ToString();
		string[] units = ["K", "M", "B", "T"];
		double v = n;
		var i = -1;
		while (Math.Abs(v) >= 1000 && i < units.Length - 1)
		{
			v /= 1000;
			i++;
		}
		return (v >= 100 ? v.ToString("0") : v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)) + units[i];
	}
}
