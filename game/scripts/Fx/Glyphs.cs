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

	/// <summary>Draws a glyph with its top-left at (x, y).</summary>
	public static void Draw(CanvasItem g, string name, float x, float y, Color c, int scale = 1)
	{
		var rows = Bits[name];
		for (var j = 0; j < rows.Length; j++)
		{
			for (var i = 0; i < rows[j].Length; i++)
			{
				if (rows[j][i] == '1')
					g.DrawRect(new Rect2(x + i * scale, y + j * scale, scale, scale), c);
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
