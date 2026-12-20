using Godot;

namespace Arena.Game.View;

/// <summary>
/// Hand-made pixel grids: the 12×16 figurines (one letter per pixel, one colour per letter, looking right) and the
/// small icons for spells and figures. No drawn assets while prototyping (art direction, 3.7).
/// </summary>
static class Sprites
{
	public const int Width = 12, Height = 16;

	static readonly Dictionary<char, Color> Colors = new()
	{
		['k'] = new("1b1424"), ['G'] = new("e8eef5"), ['g'] = new("9aa6b6"), ['d'] = new("5c6678"),
		['b'] = new("3e6fb0"), ['B'] = new("79aee8"), ['s'] = new("f0c49a"), ['r'] = new("9c2f3a"),
		['R'] = new("e0565b"), ['w'] = new("7a4a2a"), ['W'] = new("b07a45"), ['y'] = new("ffd24a"),
		['o'] = new("ff8a2a"), ['n'] = new("e9d9c0"), ['h'] = new("4b2e1f"),
	};

	static readonly Dictionary<string, string[]> Figurines = new()
	{
		["hero"] = [
			"..........G.", ".....kkk..G.", "....kGGGk.G.", "...kGgggGkG.", "...kgkkkgkG.", "...kGgggGkG.",
			"....kkkkk.y.", "...kbBBbk.k.", "..kbbBBbbks.", "..ksbbbbbk..", "..kkbbbbbk..", "...kbkkbk...",
			"...kdk.kdk..", "...kdk.kdk..", "..kkk...kkk.", "............"],
		["brute"] = [
			"..n......n..", ".kn......nk.", ".kn.kkkk.nk.", "..kkrrrrkk..", "..krRRRRrk..", "..krkyykrk..",
			"..krrrrrrk..", ".kkrnnnnrkk.", "krrrrrrrrrrk", "krRrrrrrrRrk", "ksrrrrrrrrsk", "kskrrrrrrksk",
			".k.krrrrk.k.", "...krk.krk..", "..kkk...kkk.", "............"],
		["lancer"] = [
			"G...........", "gG..........", "Gg...kkk....", ".k..krrrk...", ".k..kssk....", ".k..kskk....",
			".k.kkrrkk...", ".ksrrRRrrk..", ".k.krrrrk...", ".k.krrrrk...", ".k..krrk....", ".k..krrk....",
			".k.krkkrk...", ".k.kd..dk...", ".k.kk..kk...", "............"],
		["shield"] = [
			"............", "....kkkk....", "...kgGGgk...", "...kgkkgk...", "...kggggk.kk", "....kkkk.kGk",
			"..kkrrrrkkGk", ".krrRRRrkgGk", ".ksrrrrrkgGk", ".k.krrrrkgGk", "...krrrk.kgk", "...krkrk..k.",
			"...kdkdk....", "...kdkdk....", "..kkk.kkk...", "............"],
		["keg"] = [
			".......y....", "......o.....", ".....k......", "...kkkkk....", "..kWWWWWk...", "..kdddddk...",
			".kWWWWWWWk..", ".kwwwwwwwk..", ".kWWWWWWWk..", ".kdddddddk..", ".kwwwwwwwk..", ".kWWWWWWWk..",
			"..kdddddk...", "..kwwwwwk...", "...kkkkk....", "............"],
		["dummy"] = [
			"............", ".....kkk....", "....kWWWk...", "....kWWWk...", ".....kkk....", "kkkkkkWkkkkk",
			"kWWWWWWWWWWk", "kkkkknnnkkkk", "....knnnk...", "...knRyRnk..", "...knyRynk..", "...knRyRnk..",
			"....knnnk...", ".....kWk....", "...kkkWkkk..", "............"],
	};

	/// <summary>Spell icons, 9×9, looking right.</summary>
	static readonly Dictionary<string, string[]> Icons = new()
	{
		["strike"] = [
			"........G", ".......Gg", "......Gg.", ".....Gg..", "y...Gg...", ".y.Gg....", "..yg.....", ".W.y.....", "W...y...."],
		["shove"] = [
			".........", "..kk.....", ".kssk..G.", "ksssskGGG", "kssssGGGG", "ksssskGGG", ".kssk..G.", "..kk.....", "........."],
		["pierce"] = [
			".........", ".........", ".........", "W.....G..", "WWWWWWGGG", "W.....G..", ".........", ".........", "........."],
		["rush"] = [
			".........", "...G..G..", "....G..G.", ".....G..G", "....G..G.", "...G..G..", ".........", ".........", "........."],
		["leap"] = [
			"...GGG...", "..G...G..", ".G.....G.", ".G.....G.", ".......G.", "......GGG", ".......G.", "ss.......", "ss......."],
	};

	/// <summary>Figure and quirk glyphs, 7×7, drawn in one colour.</summary>
	public static readonly Dictionary<string, string[]> Glyphs = new()
	{
		// The back: an arc behind a dot.
		["dos"] = ["0011100", "0100010", "1000001", "1001001", "0000000", "0000000", "0000000"],
		// A wall of bricks.
		["mur"] = ["1111111", "1001001", "1111111", "0100100", "1111111", "1001001", "1111111"],
		// A shield.
		["guard"] = ["1111111", "1000001", "1000001", "1000001", "0100010", "0010100", "0001000"],
		["heart"] = ["0110110", "1111111", "1111111", "1111111", "0111110", "0011100", "0001000"],
		["boom"] = ["1001001", "0101010", "0011100", "1111111", "0011100", "0101010", "1001001"],
		["skull"] = ["0111110", "1111111", "1011101", "1111111", "0110110", "0111110", "0101010"],
		["turn"] = ["1111111", "0100010", "0010100", "0001000", "0010100", "0100010", "1111111"],
		["check"] = ["0000001", "0000011", "0000110", "1001100", "1111000", "0110000", "0000000"],
	};

	static readonly Dictionary<string, ImageTexture> Cache = [];

	/// <summary>A figurine's texture, normal or flashed white.</summary>
	public static ImageTexture Figurine(string kind, bool white = false) => Texture($"{kind}:{white}", Figurines[kind], white);

	public static ImageTexture Icon(string spell) => Texture($"icon:{spell}", Icons[spell], false);

	public static bool HasFigurine(string kind) => Figurines.ContainsKey(kind);

	/// <summary>The raw rows, for per-pixel effects (the burning dissolve).</summary>
	public static string[] Rows(string kind) => Figurines[kind];

	public static Color ColorOf(char c) => Colors[c];

	static ImageTexture Texture(string key, string[] rows, bool white)
	{
		if (Cache.TryGetValue(key, out var cached))
			return cached;
		var image = Image.CreateEmpty(rows[0].Length, rows.Length, false, Image.Format.Rgba8);
		for (var y = 0; y < rows.Length; y++)
		{
			for (var x = 0; x < rows[y].Length; x++)
			{
				var ch = rows[y][x];
				if (ch != '.')
					image.SetPixel(x, y, white ? new Color(1, 1, 1) : Colors[ch]);
			}
		}
		var texture = ImageTexture.CreateFromImage(image);
		Cache[key] = texture;
		return texture;
	}

	/// <summary>Draws a 7×7 glyph centred at a point, each pixel k units wide.</summary>
	public static void DrawGlyph(CanvasItem g, string name, Vector2 centre, float k, Color color, Color? outline = null)
	{
		var rows = Glyphs[name];
		var origin = centre - new Vector2(3.5f, 3.5f) * k;
		if (outline is { } o)
		{
			for (var y = 0; y < 7; y++)
			{
				for (var x = 0; x < 7; x++)
				{
					if (rows[y][x] == '1')
						g.DrawRect(new Rect2(origin + new Vector2(x - 1, y - 1) * k, new Vector2(3, 3) * k), o);
				}
			}
		}
		for (var y = 0; y < 7; y++)
		{
			for (var x = 0; x < 7; x++)
			{
				if (rows[y][x] == '1')
					g.DrawRect(new Rect2(origin + new Vector2(x, y) * k, new Vector2(k, k)), color);
			}
		}
	}
}
