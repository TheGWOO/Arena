using System.Text.RegularExpressions;
using Arena.Core.Content;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The keywords' grammar (docs/design/keywords.md): each keyword is a pictogram and a word in the colour of its family,
/// in any text; its definition stands beside the tooltip, with no second hover. The vocabulary is the core's
/// (<see cref="KeywordText"/>); the words, pictograms, families and definitions are here.
/// </summary>
static partial class Keywords
{
	/// <summary>A keyword's family: its colour says what it does for you.</summary>
	public enum Family
	{
		/// <summary>A figure: +Mult, gold like the turn's Mult.</summary>
		Figure,

		/// <summary>Something moves: blue like walking.</summary>
		Move,

		/// <summary>Something on the board: warm white.</summary>
		Board,

		/// <summary>Against you: red.</summary>
		Threat,
	}

	public sealed record Info(string Word, Family Family, string Glyph);

	static readonly Dictionary<string, Info> Infos = new()
	{
		["dos"] = new("Dos", Family.Figure, "dos"),
		["collision"] = new("Collision", Family.Figure, "collision"),
		["explosion"] = new("Explosion", Family.Figure, "explosion"),
		["mult"] = new("Mult du tour", Family.Figure, "mult"),
		["poussee"] = new("Poussée", Family.Move, "poussee"),
		["attraction"] = new("Attraction", Family.Move, "attraction"),
		["tourner"] = new("Tourner", Family.Move, "tourner"),
		["teleport"] = new("Téléport", Family.Move, "teleport"),
		["echange"] = new("Échange", Family.Move, "echange"),
		["rocher"] = new("Rocher", Family.Board, "rocher"),
		["rune"] = new("Rune", Family.Board, "rune"),
		["zone"] = new("Zone", Family.Board, "zone"),
		["vue"] = new("Vue", Family.Board, "vue"),
		["meche"] = new("Mèche", Family.Board, "meche"),
		["objet"] = new("Objet", Family.Board, "objet"),
		["garde"] = new("Garde", Family.Threat, "garde"),
		["fureur"] = new("Fureur", Family.Threat, "fureur"),
	};

	public static Info Of(string id) => Infos[id];

	public static string Word(string id) => Infos[id].Word;

	public static Color Colour(string id) => Colour(Infos[id].Family);

	public static Color Colour(Family family) => family switch
	{
		Family.Figure => new Color("ffc94a"),
		Family.Move => new Color("9cc6f2"),
		Family.Threat => new Color("ff6a5a"),
		_ => Ui.Text,
	};

	/// <summary>One keyword's definition, in a few words; its numbers come from the rules. Keywords in it stay tags.</summary>
	public static string Define(string id, Rules r) => id switch
	{
		"dos" => $"frapper une cible par son dos doré : +{r.FigureMult} Mult.",
		"mult" => "chaque {dos}, {collision} ou {explosion} : +1 Mult à tous les coups suivants du tour.",
		"tourner" => "la cible pivote : son {dos} te fait face.",
		"fureur" => $"après le tour {r.Par}, chaque tour : ennemis +1 pas, +{r.FuryDamage} % de dégâts.",
		"poussee" => "éloigne la cible de toi ; un obstacle l'arrête : {collision}.",
		"attraction" => "ramène la cible vers toi ; un obstacle l'arrête : {collision}.",
		"collision" => $"une cible arrêtée par un obstacle : +{r.FigureMult} Mult, {r.CollisionBase} Base aux deux.",
		"explosion" => $"+{r.FigureMult} Mult, {r.ExplosionBase} Base aux 8 cases autour, toi compris (-{r.ExplosionHeroDamage} PV).",
		"meche" => "laissée seule, la bombe saute à la fin de ton tour.",
		"teleport" => "te pose sur la case, sans marcher.",
		"echange" => "tu prends la place de l'unité, elle prend la tienne.",
		"rocher" => "bloque la marche, la vue et les poussées.",
		"rune" => "frappe le premier ennemi qui y entre.",
		"vue" => "rochers et ennemis la bloquent, pas les objets.",
		"zone" => "frappe chaque case dessinée, même vide.",
		"garde" => "tes sorts de face ne lui font rien ; {collision|collisions} et {explosion|explosions} passent.",
		"objet" => "n'agit pas ; inutile de l'abattre pour gagner.",
		_ => "",
	};

	/// <summary>The keywords a text names, in order, each once.</summary>
	public static IReadOnlyList<string> In(string text) =>
		KeywordText.Marks(text).Select(m => m.Id).Where(KeywordText.IsKeyword).Distinct().ToList();

	/// <summary>The keywords a spell's sheet shows by code (its plate) rather than in words, the rarest first: dos last.</summary>
	public static IReadOnlyList<string> Of(SpellDef s)
	{
		var keys = new List<string>();
		keys.AddRange(s.Effect switch
		{
			SpellEffect.Push => ["poussee", "collision"],
			SpellEffect.Pull => ["attraction", "collision"],
			SpellEffect.Teleport => ["teleport"],
			SpellEffect.Swap => ["echange"],
			SpellEffect.PlaceRock => ["rocher"],
			SpellEffect.PlaceBomb => ["explosion", "meche"],
			_ => [],
		});
		if (s.Turns)
			keys.Add("tourner");
		if (s.IsArea)
			keys.Add("zone");
		if (s.Base > 0)
			keys.Add("dos");
		return keys;
	}

	// ---- The pictograms ----

	/// <summary>
	/// Stand-ins until art's <c>kw_*</c> grids land in <see cref="Fx.Glyphs"/>: white, one bit a canvas pixel, at most 7×7.
	/// </summary>
	static readonly Dictionary<string, string[]> Stubs = new()
	{
		["dos"] = ["0011100", "0100010", "1000001", "1000001"],
		["collision"] = ["0000001", "0010001", "0011001", "1111101", "0011001", "0010001", "0000001"],
		["explosion"] = ["1001001", "0101010", "0011100", "1111111", "0011100", "0101010", "1001001"],
		["mult"] = ["1000001", "0100010", "0010100", "0001000", "0010100", "0100010", "1000001"],
		["poussee"] = ["0000100", "0000110", "1111111", "0000110", "0000100"],
		["attraction"] = ["0010000", "0110000", "1111111", "0110000", "0010000"],
		["tourner"] = ["0011110", "0100001", "1000001", "1000111", "1000011", "0100000", "0011000"],
		["teleport"] = ["0010100", "0100010", "1000001", "0001000", "1000001", "0100010", "0010100"],
		["echange"] = ["0010000", "0111111", "0010000", "0000000", "0000100", "1111110", "0000100"],
		["rocher"] = ["0011100", "0111110", "1111011", "1110111", "1111111"],
		["rune"] = ["0001000", "0010100", "0101010", "1010101", "0101010", "0010100", "0001000"],
		["zone"] = ["1010101", "0101010", "1010101", "0101010", "1010101"],
		["vue"] = ["0011100", "0100010", "1001001", "0100010", "0011100"],
		["meche"] = ["0000100", "0001010", "0000100", "0001000", "0111000", "1111100", "0111000"],
		["objet"] = ["0111110", "1000001", "1111111", "1000001", "1111111", "0111110"],
		["garde"] = ["1111111", "1000001", "1000001", "0100010", "0100010", "0011100", "0001000"],
		["fureur"] = ["0001000", "0001100", "0101110", "0111110", "1111111", "1110111", "0111110"],
	};

	/// <summary>Art's pictogram for a keyword in <see cref="Fx.Glyphs"/>, if it has drawn one.</summary>
	static string? Art(string id) => Fx.Glyphs.Has($"kw_{id}") ? $"kw_{id}" : null;

	static readonly Dictionary<(string, Color, int), ImageTexture> Textures = [];

	/// <summary>A keyword's pictogram as a texture, in its colour (or another), <paramref name="scale"/> canvas pixels a dot.</summary>
	public static Texture2D Glyph(string id, Color? colour = null, int scale = 1)
	{
		var c = colour ?? Colour(id);
		if (Textures.TryGetValue((id, c, scale), out var cached))
			return cached;
		var texture = Art(id) is { } art ? Fx.Glyphs.Texture(art, c, scale) : Stub(id, c, scale);
		// A path, so BBCode's [img] finds it in the resource cache.
		texture.TakeOverPath(GlyphPath(id, c, scale));
		return Textures[(id, c, scale)] = texture;
	}

	static string GlyphPath(string id, Color c, int scale) => $"res://keywords/{id}_{c.ToHtml(false)}_{scale}.tres";

	static ImageTexture Stub(string id, Color c, int scale)
	{
		var rows = Stubs[id];
		var image = Image.CreateEmpty(rows.Max(r => r.Length) * scale, rows.Length * scale, false, Image.Format.Rgba8);
		for (var j = 0; j < rows.Length; j++)
			for (var i = 0; i < rows[j].Length; i++)
				if (rows[j][i] == '1')
					image.FillRect(new Rect2I(i * scale, j * scale, scale, scale), c);
		return ImageTexture.CreateFromImage(image);
	}

	public static Vector2 GlyphSize(string id, int scale = 1) => Art(id) is { } art
		? Fx.Glyphs.Size(art, scale)
		: new(Stubs[id].Max(r => r.Length) * scale, Stubs[id].Length * scale);

	/// <summary>
	/// A keyword drawn out of a sentence, as a chip: its pictogram, and its word after it if asked, top-left at (x, y),
	/// the pictogram centred on a line <paramref name="height"/> pixels high. Returns the width drawn.
	/// </summary>
	public static float Chip(CanvasItem g, string id, float x, float y, bool word = false, int scale = 1, Color? colour = null, int height = 7, int size = 10)
	{
		var c = colour ?? Colour(id);
		var glyph = GlyphSize(id, scale);
		g.DrawTexture(Glyph(id, c, scale), new Vector2(x, y + MathF.Floor((height * scale - glyph.Y) / 2)));
		if (!word)
			return glyph.X;
		var text = Word(id).ToUpperInvariant();
		Ui.Write(g, text, x + glyph.X + 2 * scale, y + height * scale / 2f, size, c, align: HorizontalAlignment.Left);
		return glyph.X + 2 * scale + Ui.Pixel.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
	}

	// ---- In text ----

	[GeneratedRegex(@"\{([a-z_]+)(?:\|([^{}|]+))?\}")]
	private static partial Regex KeywordTag();

	/// <summary>A tag, left as it is, or a value outside tags: a number and what it counts.</summary>
	[GeneratedRegex(@"\{[^{}]*\}|(?<![\w.,])[+\-−×]?\d+(?: ?%)? (?:(Mult|Base|PA|PM|PV)\b|(?=\{mult[|}]))")]
	private static partial Regex Value();

	/// <summary>
	/// A text's keyword tags as BBCode, each its pictogram then its words in its family's colour; and its values
	/// (<c>+2 Mult</c>, <c>15 Base</c>, <c>+1 PA</c>…) in the colour of what they count. For <see cref="Ui.Rich"/>.
	/// </summary>
	public static string Rich(string text)
	{
		// A number never parts from its unit or its percent sign; a value before the turn's Mult is gold like it.
		text = Value().Replace(text.Replace(" %", "\u00a0%"), m => m.Value.StartsWith('{')
			? m.Value
			: $"{{{(m.Groups[1].Success ? ValueColour(m.Groups[1].Value) : "gold")}:{m.Value.Replace(' ', '\u00a0')}}}");
		return KeywordTag().Replace(text, m =>
		{
			var id = m.Groups[1].Value;
			if (!Infos.TryGetValue(id, out var info))
				return m.Value;
			// A keyword's words stay on one line.
			var words = (m.Groups[2].Success ? m.Groups[2].Value : info.Word.ToLowerInvariant()).Replace(' ', '\u00a0');
			var c = Colour(info.Family);
			return $"[color=#{c.ToHtml(false)}][img]{Glyph(id, c).ResourcePath}[/img]\u00a0{words}[/color]";
		});
	}

	/// <summary>A text with its keywords as plain words (values keep their colour): for a definition, which names no keyword twice.</summary>
	public static string Bare(string text) => KeywordTag().Replace(text, m => m.Groups[2].Success ? m.Groups[2].Value : Infos.TryGetValue(m.Groups[1].Value, out var info) ? info.Word.ToLowerInvariant() : m.Value);

	static string ValueColour(string unit) => unit switch
	{
		"Mult" or "PA" => "gold",
		"Base" => "teal",
		"PM" => "blue",
		_ => "red",
	};
}
