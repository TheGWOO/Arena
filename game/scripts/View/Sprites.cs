using Godot;

namespace Arena.Game.View;

/// <summary>
/// The 12×16 figurines, hand-made pixel grids (one letter per pixel, one colour per letter, looking right), as in the
/// mock-up; no drawn assets while prototyping (art direction, 3.7). They are drawn pixel by pixel, so the per-pixel
/// "shaders" of the mock-up apply: a jelly wobble, a white flash and a burning dissolve.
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

	public static bool Has(string kind) => Figurines.ContainsKey(kind);

	public static void Draw(CanvasItem g, string kind, float x, float y, bool flip, bool white = false, float wob = 0,
		float dis = 0, int seed = 0, float? clipY = null, float scale = 1)
	{
		var rows = Figurines[kind];
		for (var r = 0; r < rows.Length; r++)
		{
			if (clipY is { } clip && y + r > clip)
				break;
			var off = wob != 0 ? MathF.Round(MathF.Sin(r * 0.9f + (float)Ui.Time * 0.045f) * 1.6f * wob) : 0;
			var row = rows[r];
			for (var c = 0; c < Width; c++)
			{
				var ch = row[flip ? Width - 1 - c : c];
				if (ch == '.')
					continue;
				var col = white ? Ui.White : Colors[ch];
				if (dis > 0)
				{
					var n = Ui.Hash(r, c, seed);
					if (n < dis - 0.2f)
						continue;
					if (n < dis - 0.1f)
						col = new Color("fff2b0");
					else if (n < dis)
						col = Ui.Ember;
				}
				Ui.R(g, x + (c + off) * scale, y + r * scale, scale, scale, col);
			}
		}
	}
}
