using Godot;

namespace Arena.Game.View;

/// <summary>
/// The screen's geometry, palette and fonts. The canvas is 640×360, scaled by whole numbers to the window; the pixel
/// stage behind it is 320×180, shown ×2. Panels, buttons and labels take their look from <c>ui/theme.tres</c>; this
/// holds what code draws itself (the board's labels, pop-ups, particles).
/// </summary>
static class Ui
{
	/// <summary>Canvas size; canvas pixels per stage pixel; cells per side; stage pixels per cell.</summary>
	public const int W = 640, H = 360, PX = 2, N = 7, CS = 19;

	/// <summary>The board's top-left on the stage (LBX, LBY) and on the canvas (BX, BY); C is a cell on the canvas.</summary>
	public const int LBX = 90, LBY = 13, BX = LBX * PX, BY = LBY * PX, C = CS * PX;

	public static readonly Color Gold = new("ffb81c"), Red = new("ff4a3d"), Teal = new("3ec7c0"), Blue = new("79aee8"),
		Ember = new("ff8a2a"), Ink = new("141017"), Panel = new("201b25"), Panel2 = new("29232f"), Line = new("3b3343"),
		Line2 = new("5a4e64"), Text = new("f4ecdf"), Dim = new("a197a8"), White = new(1, 1, 1), Shadow = new(0, 0, 0, 0.55f),
		Violet = new("a77bff");

	static Font? pixel;

	/// <summary>The pixel font (game/art/fonts): sizes 10, 20, 30... land on whole pixels.</summary>
	public static Font Pixel => pixel ??= GD.Load<Font>("res://art/fonts/arena-pixel.ttf");

	public static string ZoneName(string zone) => zone switch
	{
		"choc" => "Choc",
		"ombre" => "Ombre",
		"rafale" => "Rafale",
		"artificier" => "Artificier",
		"geomancien" => "Géomancien",
		"tireur" => "Tireur",
		"sang" => "Sang",
		_ => zone,
	};

	/// <summary>Where a spell is cast from and what it covers, in a few words: "2–5 · en vue", "au contact", "croix".</summary>
	public static string Reach(Arena.Core.Content.SpellDef s)
	{
		var where = s.OnSelf ? "sur toi" : s.RangeMax == 1 ? "au contact"
			: s.RangeMin == s.RangeMax ? $"{s.RangeMax}" : $"{s.RangeMin}–{s.RangeMax}";
		var parts = new List<string> { where };
		if (s.Pattern == Arena.Core.Content.Pattern.Line)
			parts.Add("en ligne");
		else if (s.Pattern == Arena.Core.Content.Pattern.Diagonal)
			parts.Add("diagonale");
		if (s.LineOfSight && s.RangeMax > 1)
			parts.Add("en vue");
		parts.Add(s.Area switch
		{
			Arena.Core.Content.Area.Cross => "croix",
			Arena.Core.Content.Area.Circle => "cercle",
			Arena.Core.Content.Area.Line => "ligne",
			_ => "",
		});
		if (s.Unlimited)
			parts.Add("à volonté");
		else if (s.Uses > 1)
			parts.Add($"{s.Uses}×/tour");
		return string.Join(" · ", parts.Where(p => p != ""));
	}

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
		if (w > 0 && h > 0)
			g.DrawRect(new Rect2(x, y, w, h), c);
	}

	/// <summary>A cell's centre on the canvas.</summary>
	public static Vector2 CellCentre(float x, float y) => new(BX + (x + 0.5f) * C, BY + (y + 0.5f) * C);

	/// <summary>
	/// Draws a line of the pixel font centred on (x, y), with a one-pixel outline when asked: for labels that move with
	/// the board (HP plates, damage pop-ups), which are not worth a node each.
	/// </summary>
	public static void Write(CanvasItem g, string s, float x, float y, int size, Color col, Color? outline = null, HorizontalAlignment align = HorizontalAlignment.Center)
	{
		var font = Pixel;
		var w = font.GetStringSize(s, HorizontalAlignment.Left, -1, size).X - size / 10f;
		var x0 = align switch
		{
			HorizontalAlignment.Center => x - w / 2,
			HorizontalAlignment.Right => x - w,
			_ => x,
		};
		var pos = new Vector2(MathF.Round(x0), MathF.Round(y + size * 0.35f));
		if (outline is { } o)
		{
			var d = Math.Max(1, size / 10);
			foreach (var off in new Vector2[] { new(-d, 0), new(d, 0), new(0, -d), new(0, d), new(-d, -d), new(d, d), new(-d, d), new(d, -d) })
				g.DrawString(font, pos + off, s, HorizontalAlignment.Left, -1, size, A(o, col.A));
		}
		g.DrawString(font, pos, s, HorizontalAlignment.Left, -1, size, col);
	}

	/// <summary>
	/// A number where there is room (the goal bar, a hit, the total, a hover): exact and grouped by thousands below
	/// 100 000 ("25 240"), then three figures and a suffix ("312K", "47.8M", "4.2B").
	/// </summary>
	public static string Number(long n) => Math.Abs(n) < 100_000 ? n.ToString("#,0", Grouped) : Abbreviated(n, 3);

	/// <summary>A number on a badge (an HP plate, the queue, an aimed cell's tags): four glyphs at most ("54", "1.2K", "312K").</summary>
	public static string Badge(long n) => Math.Abs(n) < 1000 ? n.ToString(Invariant) : Abbreviated(n, 2);

	static readonly (double Size, string Suffix)[] Suffixes = [(1e15, "Q"), (1e12, "T"), (1e9, "B"), (1e6, "M"), (1e3, "K")];

	/// <summary>
	/// <paramref name="n"/> with K, M, B, T or Q: two figures ("1.2K", "12K") or three ("1.24K", "12.4K"), never more
	/// than three digits before the suffix ("312K"). Rounded down, so a badge never shows more than is left.
	/// </summary>
	static string Abbreviated(long n, int figures)
	{
		var sign = n < 0 ? "-" : "";
		var a = Math.Abs((double)n);
		foreach (var (size, suffix) in Suffixes)
		{
			if (a < size)
				continue;
			var v = a / size;
			var decimals = Math.Max(0, figures - 1 - (int)Math.Floor(Math.Log10(v)));
			var scale = Math.Pow(10, decimals);
			var shown = Math.Floor(v * scale + 1e-9) / scale;
			return sign + shown.ToString("0." + new string('#', decimals), Invariant) + suffix;
		}
		return n.ToString(Invariant);
	}

	static readonly System.Globalization.CultureInfo Invariant = System.Globalization.CultureInfo.InvariantCulture;

	static readonly System.Globalization.NumberFormatInfo Grouped = new() { NumberGroupSeparator = " ", NumberGroupSizes = [3] };

	/// <summary>
	/// The grammar's small glyphs, one pixel each (docs/design/graphic-grammar.md): heart HP, hourglass turn, skull boss
	/// and enemies' HP, shield safe, coin gold, undo.
	/// </summary>
	static readonly Dictionary<string, string[]> Glyphs = new()
	{
		["heart"] = ["0110110", "1111111", "1111111", "0111110", "0011100", "0001000"],
		["turn"] = ["1111111", "0100010", "0011100", "0001000", "0010100", "0100010", "1111111"],
		["shield"] = ["1111111", "1111111", "1111111", "0111110", "0111110", "0011100", "0001000"],
		["skull"] = ["0111110", "1111111", "1001001", "1111111", "0110110", "0101010"],
		["coin"] = ["0011100", "0111110", "1110111", "1110111", "1110111", "0111110", "0011100"],
		["undo"] = ["0010000", "0110000", "1111110", "0110001", "0010001", "0000001", "0011110"],
	};

	/// <summary>Draws one of the grammar's glyphs with its top-left at (x, y), each bit <paramref name="scale"/> pixels.</summary>
	public static void Glyph(CanvasItem g, string name, float x, float y, Color c, int scale = 1)
	{
		var rows = Glyphs[name];
		for (var j = 0; j < rows.Length; j++)
		{
			for (var i = 0; i < rows[j].Length; i++)
			{
				if (rows[j][i] == '1')
					R(g, x + i * scale, y + j * scale, scale, scale, c);
			}
		}
	}

	public static Vector2 GlyphSize(string name) => new(Glyphs[name][0].Length, Glyphs[name].Length);

	static readonly Dictionary<string, string> Tags = new()
	{
		["gold"] = "ffc94a", ["red"] = "ff6a5a", ["teal"] = "5fe0d8", ["blue"] = "9cc6f2", ["dim"] = "a197a8",
	};

	/// <summary>
	/// Turns a text's tags into BBCode: keywords (<c>{dos}</c>) with their pictogram, values (<c>+2 Mult</c>) and
	/// <c>{gold:+1 Mult}</c> tags in the colour of their meaning (docs/design/keywords.md).
	/// </summary>
	public static string Rich(string line) =>
		System.Text.RegularExpressions.Regex.Replace(Keywords.Rich(line), @"\{(\w+):([^}]+)\}", m => $"[color=#{Tags[m.Groups[1].Value]}]{m.Groups[2].Value}[/color]");

	/// <summary>A line without its colour tags, for a plain label; and the colour of the tag it opens with, if any.</summary>
	public static (string Text, Color? Colour) Plain(string line)
	{
		var first = System.Text.RegularExpressions.Regex.Match(line, @"^\{(\w+):");
		var text = Arena.Core.Content.KeywordText.Plain(line);
		return (text, first.Success ? new Color(Tags[first.Groups[1].Value]) : null);
	}
}
