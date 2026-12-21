using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The grammar's small pixel glyphs for spells, relics and archetypes (docs/design/graphic-grammar.md, "The polish
/// pass"), one canvas pixel per bit unless scaled. Drawn by code, so they stay crisp and take any colour.
/// </summary>
public static class Glyphs
{
	static readonly Dictionary<string, string[]> Bits = new()
	{
		// spells
		["inf"] = ["0000000", "0110110", "1001001", "0110110"],
		["contact"] = ["1110111", "1110101", "1110111"],
		["self"] = ["01110", "11111", "11011", "11111", "01110"],
		["lob"] = ["0011100", "0100010", "1000001", "1000001", "0000000", "1000001", "1000001"],
		["turn"] = ["0011110", "0100001", "1000001", "1000111", "1000011", "0100000", "0011000"],
		["arrow"] = ["0000100", "0000110", "1111111", "0000110", "0000100"],
		["pull"] = ["0010000", "0110000", "1111111", "0110000", "0010000"],
		["chevron"] = ["0001000", "0011100", "0110110", "1100011"],
		// figures, as on the board
		["dos"] = ["0011100", "0100010", "1000001"],
		["collision"] = ["0000001", "0010001", "0011001", "1111101", "0011001", "0010001", "0000001"],
		["explosion"] = ["1001001", "0101010", "0011100", "1111111", "0011100", "0101010", "1001001"],
		// relic triggers and values
		["skull"] = ["0111110", "1111111", "1011011", "1111111", "0111110", "0101010"],
		["range"] = ["1100011", "1000001", "0000000", "0001000", "0000000", "1000001", "1100011"],
		["cast"] = ["0001000", "0011100", "0111110", "0001000", "0001000", "0001000", "0011100"],
		["coin"] = ["0011100", "0111110", "1101011", "1101011", "1101011", "0111110", "0011100"],
		["plus"] = ["0001000", "0001000", "1111111", "0001000", "0001000"],
		// values
		["heart"] = ["0110110", "1111111", "1111111", "0111110", "0011100", "0001000"],
		["gem"] = ["0001000", "0011100", "0111110", "1111111", "0111110", "0011100", "0001000"],
		["boot"] = ["01100", "01100", "01100", "01111", "01111"],
		// the shell: menus, pause, settings, the end of a run; '2' is a dot in shade (lit from the top left)
		["play"] = ["0100000", "0111000", "0111110", "0111111", "0222220", "0222000", "0200000"],
		["gear"] = ["0010100", "0111110", "1110122", "0100020", "1110222", "0122220", "0020200"],
		["door"] = ["0111110", "1100011", "1000001", "1000101", "1000001", "1000001", "1111111"],
		["power"] = ["0001000", "0101010", "1001001", "1001001", "1000002", "0200020", "0022200"],
		["home"] = ["0001000", "0011100", "0111120", "1111222", "0110220", "0120220", "0222220"],
		["back"] = ["0010000", "0110000", "1111110", "0110001", "0010001", "0000001", "0011110"],
		["speaker"] = ["0001001", "0011010", "1111000", "1111022", "1112000", "0022020", "0002002"],
		["note"] = ["0001111", "0001002", "0001002", "0001002", "0112002", "1122222", "0220220"],
		["spark"] = ["0001000", "0001000", "0011100", "1111111", "0011100", "0001000", "0001000"],
		["shake"] = ["1000001", "1011101", "1010101", "1010101", "1010101", "1011101", "1000001"],
		["screen"] = ["1111111", "1000001", "1010101", "1000001", "1010101", "1000001", "1111111"],
		["full"] = ["1100011", "1000001", "0000000", "0000000", "0000000", "1000001", "1100011"],
		["flag"] = ["1111100", "1111110", "1111100", "1000000", "1000000", "1000000", "1000000"],
		// keyword pictograms (docs/design/keywords.md): one colour, tinted by the family of the word, 1:1 in text
		["kw_dos"] = ["0011100", "0111110", "1100011", "1000001", "1000001"],
		["kw_mult"] = ["10001", "01010", "00100", "01010", "10001"],
		["kw_tourner"] = ["0011110", "0100001", "1000001", "1000111", "1000011", "0100000", "0011000"],
		["kw_fureur"] = ["1111111", "0101010", "0101010", "0000000", "0101010", "0101010", "1111111"],
		["kw_poussee"] = ["1000100", "1000110", "1111111", "1000110", "1000100"],
		["kw_attraction"] = ["1001000", "1011000", "1111111", "1011000", "1001000"],
		["kw_collision"] = ["0000001", "0010001", "0011001", "1111101", "0011001", "0010001", "0000001"],
		["kw_explosion"] = ["1001001", "0101010", "0011100", "1111111", "0011100", "0101010", "1001001"],
		["kw_meche"] = ["0000010", "0000111", "0000010", "0000100", "0001000", "0001000", "0000100"],
		["kw_teleport"] = ["1010111", "0000101", "1000101", "0000101", "1010111"],
		["kw_echange"] = ["0000100", "1111110", "0000100", "0010000", "0111111", "0010000"],
		["kw_rocher"] = ["1111111", "1000101", "1001001", "1000001", "1111111"],
		["kw_rune"] = ["0001000", "0010100", "0101010", "1010101", "0101010", "0010100", "0001000"],
		["kw_vue"] = ["0011100", "0100010", "1011101", "0100010", "0011100"],
		["kw_zone"] = ["0011100", "0010100", "1110111", "1000001", "1110111", "0010100", "0011100"],
		["kw_garde"] = ["1111111", "1000001", "1000001", "1000001", "0100010", "0010100", "0001000"],
		["kw_objet"] = ["0111110", "1000001", "1111111", "1000001", "1111111", "1000001", "0111110"],
		// archetype seals (Archetypes)
		["s_choc"] = ["11111", "10001", "10101", "10001", "11111"],
		["s_ombre"] = ["01110", "11000", "10000", "11000", "01110"],
		["s_rafale"] = ["10010", "01001", "00100", "01001", "10010"],
		["s_artificier"] = ["00100", "00100", "11111", "00100", "00100"],
		["s_geomancien"] = ["00100", "01010", "10101", "01010", "00100"],
		["s_tireur"] = ["00100", "01110", "11011", "01110", "00100"],
		["s_sang"] = ["00100", "01110", "11111", "11111", "01110"],
	};

	public static bool Has(string name) => Bits.ContainsKey(name);

	public static Vector2 Size(string name, int scale = 1) => new(Bits[name][0].Length * scale, Bits[name].Length * scale);

	static readonly Dictionary<(string, Color, int), ImageTexture> Textures = [];

	/// <summary>
	/// A glyph as a texture (a button's icon, a theme's): white where it is lit, tinted <paramref name="c"/> (white by
	/// default, to tint with the button's own colours), its '2' dots in shade, <paramref name="scale"/> canvas pixels a
	/// dot. Cached.
	/// </summary>
	public static ImageTexture Texture(string name, Color? c = null, int scale = 2)
	{
		var colour = c ?? Colors.White;
		if (Textures.TryGetValue((name, colour, scale), out var cached))
			return cached;
		var rows = Bits[name];
		var image = Image.CreateEmpty(rows[0].Length * scale, rows.Length * scale, false, Image.Format.Rgba8);
		for (var j = 0; j < rows.Length; j++)
			for (var i = 0; i < rows[j].Length; i++)
				if (rows[j][i] != '0')
					image.FillRect(new Rect2I(i * scale, j * scale, scale, scale), Tone(rows[j][i], colour));
		return Textures[(name, colour, scale)] = ImageTexture.CreateFromImage(image);
	}

	/// <summary>A dot's colour: <paramref name="c"/> where lit ('1'), darker in shade ('2').</summary>
	static Color Tone(char dot, Color c) => dot == '2' ? new Color(c.R * 0.55f, c.G * 0.55f, c.B * 0.55f, c.A) : c;

	/// <summary>Draws a glyph with its top-left at (x, y).</summary>
	public static void Draw(CanvasItem g, string name, float x, float y, Color c, int scale = 1)
	{
		var rows = Bits[name];
		for (var j = 0; j < rows.Length; j++)
		{
			for (var i = 0; i < rows[j].Length; i++)
			{
				if (rows[j][i] != '0')
					g.DrawRect(new Rect2(x + i * scale, y + j * scale, scale, scale), Tone(rows[j][i], c));
			}
		}
	}
}

/// <summary>
/// The seven archetypes' identity: an enamel colour and a seal, shown only on what makes the build (cards, slots,
/// relics), never on the board. Away from the six meaning colours (gold, red, blue, teal, violet, heal green).
/// </summary>
public static class Archetypes
{
	public static Color Colour(string id) => id switch
	{
		"choc" => new Color("9c8466"),
		"ombre" => new Color("5d54c4"),
		"rafale" => new Color("b7c1cc"),
		"artificier" => new Color("ec6b2d"),
		"geomancien" => new Color("79a24a"),
		"tireur" => new Color("cfe8c0"),
		"sang" => new Color("a3365a"),
		_ => new Color("a197a8"),
	};

	/// <summary>A round chip of the archetype's colour with its seal, <paramref name="d"/> pixels across, top-left at (x, y).</summary>
	/// <summary>
	/// An object's frame in enamel, <paramref name="width"/> pixels inside <paramref name="frame"/>: one archetype all
	/// round; two, the left side and the left halves of the top and bottom in the first, the rest in the second.
	/// </summary>
	public static void Enamel(CanvasItem g, IReadOnlyList<string> zones, Rect2 frame, int width = 2)
	{
		if (zones.Count == 0)
			return;
		var a = Colour(zones[0]);
		var b = zones.Count > 1 ? Colour(zones[1]) : a;
		var (x, y, w, h) = (frame.Position.X, frame.Position.Y, frame.Size.X, frame.Size.Y);
		var half = MathF.Round(w / 2);
		g.DrawRect(new Rect2(x, y, half, width), a);
		g.DrawRect(new Rect2(x + half, y, w - half, width), b);
		g.DrawRect(new Rect2(x, y + h - width, half, width), a);
		g.DrawRect(new Rect2(x + half, y + h - width, w - half, width), b);
		g.DrawRect(new Rect2(x, y, width, h), a);
		g.DrawRect(new Rect2(x + w - width, y, width, h), b);
	}

	public static void Chip(CanvasItem g, string id, float x, float y, int d = 11)
	{
		var r = d / 2f;
		g.DrawCircle(new Vector2(x + r, y + r + 1), r, new Color(0, 0, 0, 0.6f));
		g.DrawCircle(new Vector2(x + r, y + r), r, Colour(id));
		var seal = $"s_{id}";
		if (Glyphs.Has(seal))
			Glyphs.Draw(g, seal, MathF.Round(x + r - 2.5f), MathF.Round(y + r - 2.5f), new Color("1a1420"));
	}
}
