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
	public const int LBX = 94, LBY = 37, BX = LBX * PX, BY = LBY * PX, C = CS * PX;

	public static readonly Color Gold = new("ffb81c"), Red = new("ff4a3d"), Teal = new("3ec7c0"), Blue = new("79aee8"),
		Ember = new("ff8a2a"), Ink = new("141017"), Panel = new("201b25"), Panel2 = new("29232f"), Line = new("3b3343"),
		Line2 = new("5a4e64"), Text = new("f4ecdf"), Dim = new("a197a8"), White = new(1, 1, 1), Shadow = new(0, 0, 0, 0.55f);

	static Font? pixel;

	/// <summary>The pixel font (game/art/fonts): sizes 10, 20, 30... land on whole pixels.</summary>
	public static Font Pixel => pixel ??= GD.Load<Font>("res://art/fonts/arena-pixel.ttf");

	public static Texture2D Sprite(string kind) => GD.Load<Texture2D>($"res://art/sprites/{kind}.png");

	public static bool HasSprite(string kind) => ResourceLoader.Exists($"res://art/sprites/{kind}.png");

	/// <summary>The figurine of an enemy or object of the content, by its id.</summary>
	public static string SpriteOf(string id) => id switch
	{
		"lanceur" => "lancer",
		"garde" => "shield",
		"tonneau" => "keg",
		_ when HasSprite(id) => id,
		_ => "dummy",
	};

	/// <summary>A spell's emblem (art/icons), by its id.</summary>
	public static string EmblemOf(string spellId) => spellId switch
	{
		"entaille" or "estoc" => "sword",
		"javelot" or "carreau" => "lance",
		"bourrade" or "poussee" or "onde" => "push",
		"grappin" => "hook",
		"ombre" => "wind",
		"echange" or "feinte" => "swap",
		"bombe" or "mortier" => "bomb",
		"rempart" => "wall",
		"percee" => "chevrons",
		"tourbillon" or "fracas" => "whirl",
		"saignee" => "drop",
		_ => "fang",
	};

	/// <summary>The colour of an archetype (docs/design/mechanics.md §8).</summary>
	public static Color ZoneColour(string zone) => zone switch
	{
		"choc" => new Color("e08a3c"),
		"ombre" => new Color("b08cff"),
		"rafale" => new Color("f4d35e"),
		"artificier" => new Color("ff5a3c"),
		"geomancien" => Teal,
		"tireur" => Blue,
		"sang" => new Color("e0447a"),
		_ => Dim,
	};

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

	public static Texture2D Icon(string kind) => GD.Load<Texture2D>($"res://art/icons/{kind}.png");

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

	/// <summary>Abbreviates a large number so it fits a plate: 12.5K, 3.2M.</summary>
	public static string Number(long n) => n switch
	{
		< 10_000 => n.ToString(System.Globalization.CultureInfo.InvariantCulture),
		< 1_000_000 => Short(n / 1000.0) + "K",
		< 1_000_000_000 => Short(n / 1_000_000.0) + "M",
		_ => Short(n / 1_000_000_000.0) + "B",
	};

	static string Short(double v) => v < 100 ? v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : Math.Floor(v).ToString(System.Globalization.CultureInfo.InvariantCulture);

	static readonly Dictionary<string, string> Tags = new()
	{
		["gold"] = "ffc94a", ["red"] = "ff6a5a", ["teal"] = "5fe0d8", ["blue"] = "9cc6f2", ["dim"] = "a197a8",
	};

	/// <summary>Turns <c>{gold:+1 Mult}</c> tags into BBCode: the words that matter, in the colour of their meaning.</summary>
	public static string Rich(string line) =>
		System.Text.RegularExpressions.Regex.Replace(line, @"\{(\w+):([^}]+)\}", m => $"[color=#{Tags[m.Groups[1].Value]}]{m.Groups[2].Value}[/color]");
}
