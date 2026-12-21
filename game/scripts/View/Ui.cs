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

	/// <summary>A flat pixel slab: a dark fill of the colour and a one-pixel rim of it, for tags and boxes.</summary>
	public static StyleBoxFlat Slab(Color colour, float fill = 0.3f)
	{
		var box = new StyleBoxFlat { BgColor = Shade(colour, fill), BorderColor = colour, AntiAliasing = false };
		box.SetBorderWidthAll(1);
		box.SetContentMarginAll(2);
		return box;
	}

	static Font? pixel;

	/// <summary>The pixel font (game/art/fonts): sizes 10, 20, 30... land on whole pixels.</summary>
	public static Font Pixel => pixel ??= GD.Load<Font>("res://art/fonts/arena-pixel.ttf");

	/// <summary>A sprite, held for the game's life: a texture only drawn, never kept, would be freed under the drawing.</summary>
	public static Texture2D Sprite(string kind) => Held($"res://art/sprites/{kind}.png");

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

	/// <summary>A spell's former white emblem (art/icons), by its id: until the plates use <see cref="SpellEmblem"/>.</summary>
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
	public static Color ZoneColour(string zone) => Arena.Game.Fx.Archetypes.Colour(zone);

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

	public static Texture2D Icon(string kind) => Held($"res://art/icons/{kind}.png");

	/// <summary>
	/// Textures loaded once and kept: a plate draws its icons by code, and a texture nothing else holds would be freed
	/// after the draw call, leaving a white square where it was drawn.
	/// </summary>
	static readonly Dictionary<string, Texture2D> held = [];

	static Texture2D Held(string path)
	{
		if (!held.TryGetValue(path, out var texture))
			held[path] = texture = GD.Load<Texture2D>(path);
		return texture;
	}

	/// <summary>
	/// A spell's emblem in colour (game/art/emblems/spells, docs/art/style.md): 18×18 with its ink outline, drawn at a
	/// whole scale (×2 on a plate, ×1 in small places) and not tinted. The gem if the spell has none.
	/// </summary>
	public static Texture2D SpellEmblem(string spellId) =>
		ResourceLoader.Exists($"res://art/emblems/spells/{spellId}.png") ? Held($"res://art/emblems/spells/{spellId}.png") : Icon("gem");

	/// <summary>A relic's emblem in colour (game/art/emblems/relics), as <see cref="SpellEmblem"/>.</summary>
	public static Texture2D RelicEmblem(Arena.Core.Content.RelicDef relic) =>
		ResourceLoader.Exists($"res://art/emblems/relics/{relic.Id}.png") ? Held($"res://art/emblems/relics/{relic.Id}.png") : Icon("gem");

	/// <summary>A relic's former white emblem (game/art/relics), or the gem: until the plates and the HUD use <see cref="RelicEmblem"/>.</summary>
	public static Texture2D RelicIcon(Arena.Core.Content.RelicDef relic) =>
		ResourceLoader.Exists($"res://art/relics/{relic.Id}.png") ? Held($"res://art/relics/{relic.Id}.png") : Icon("gem");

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

	/// <summary>A number grouped by thousands ("25 240"), abbreviated past ten million ("12.5M").</summary>
	public static string Number(long n) => Math.Abs(n) switch
	{
		< 1000 => n.ToString(System.Globalization.CultureInfo.InvariantCulture),
		< 10_000_000 => n.ToString("#,0", Grouped),
		< 1_000_000_000 => Short(n / 1_000_000.0) + "M",
		_ => Short(n / 1_000_000_000.0) + "B",
	};

	static readonly System.Globalization.NumberFormatInfo Grouped = new() { NumberGroupSeparator = " ", NumberGroupSizes = [3] };

	/// <summary>
	/// The grammar's small glyphs, one pixel each (docs/design/graphic-grammar.md): heart HP, gold gem AP, blue boot MP,
	/// hourglass turn, skull boss and enemies' HP, shield safe, coin gold.
	/// </summary>
	static readonly Dictionary<string, string[]> Glyphs = new()
	{
		["heart"] = ["0110110", "1111111", "1111111", "0111110", "0011100", "0001000"],
		["ap"] = ["0001000", "0011100", "0111110", "1111111", "0111110", "0011100", "0001000"],
		["mp"] = ["01110", "01110", "01110", "01111", "11111"],
		["turn"] = ["1111111", "0100010", "0011100", "0001000", "0010100", "0100010", "1111111"],
		["shield"] = ["1111111", "1111111", "1111111", "0111110", "0111110", "0011100", "0001000"],
		["skull"] = ["0111110", "1111111", "1001001", "1111111", "0110110", "0101010"],
		["coin"] = ["0011100", "0111110", "1110111", "1110111", "1110111", "0111110", "0011100"],
		["undo"] = ["0010000", "0110000", "1111110", "0110001", "0010001", "0000001", "0011110"],
		["die"] = ["1111111", "1000001", "1010101", "1000001", "1010101", "1000001", "1111111"],
		["door"] = ["0011100", "0100010", "1000001", "1000001", "1000101", "1000001", "1000001"],
		["skip"] = ["1001000", "1101100", "1110110", "1111111", "1110110", "1101100", "1001000"],
		["cross"] = ["1000001", "0100010", "0010100", "0001000", "0010100", "0100010", "1000001"],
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

	static string Short(double v) => v < 100 ? v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : Math.Floor(v).ToString(System.Globalization.CultureInfo.InvariantCulture);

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
