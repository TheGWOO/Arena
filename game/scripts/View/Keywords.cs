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

	public sealed record Info(string Word, Family Family);

	static readonly Dictionary<string, Info> Infos = new()
	{
		["dos"] = new("Dos", Family.Figure),
		["collision"] = new("Collision", Family.Figure),
		["explosion"] = new("Explosion", Family.Figure),
		["mult"] = new("Mult du tour", Family.Figure),
		["poussee"] = new("Poussée", Family.Move),
		["attraction"] = new("Attraction", Family.Move),
		["tourner"] = new("Tourner", Family.Move),
		["teleport"] = new("Téléport", Family.Move),
		["echange"] = new("Échange", Family.Move),
		["rocher"] = new("Rocher", Family.Board),
		["rune"] = new("Rune", Family.Board),
		["zone"] = new("Zone", Family.Board),
		["vue"] = new("Vue", Family.Board),
		["meche"] = new("Mèche", Family.Board),
		["objet"] = new("Objet", Family.Board),
		["garde"] = new("Garde", Family.Threat),
		["fureur"] = new("Fureur", Family.Threat),
		["proie"] = new("Proie", Family.Figure),
		["chute"] = new("Chute", Family.Figure),
		["entrave"] = new("Entravé", Family.Move),
		["differe"] = new("Différé", Family.Board),
		["trou"] = new("Trou", Family.Board),
		["caisse"] = new("Caisse", Family.Board),
		["charge"] = new("Charge", Family.Threat),
		["vole"] = new("Vole", Family.Threat),
		["lourd"] = new("Lourd", Family.Threat),
		["carapace"] = new("Carapace", Family.Threat),
	};

	/// <summary>The core's keywords that have no word, pictogram or definition here. The smoke check fails on any.</summary>
	public static IEnumerable<string> Lacking(Rules r) => KeywordText.Vocabulary
		.Where(id => !Infos.ContainsKey(id) || !Fx.Glyphs.Has($"kw_{id}") || Define(id, r) == "");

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
		"proie" => "un seul ennemi marqué à la fois ; tes coups sur lui gagnent du {mult|Mult}.",
		"entrave" => "ne marche pas à sa prochaine phase ; frappe encore à portée.",
		"differe" => "la zone frappe au début de ton prochain tour.",
		"trou" => "ni marche, ni obstacle à la vue ; poussé dedans, un ennemi tombe : {chute}.",
		"caisse" => "un {rocher} qu'une {collision} ou une {explosion} casse.",
		"chute" => $"l'ennemi tombe : +{r.FigureMult} Mult, puis un coup de ses PV restants.",
		"charge" => "aligné avec toi, fonce jusqu'à ton contact et frappe ; un {trou} sur sa route l'avale.",
		"vole" => "passe au-dessus des {trou|trous}, ne tombe jamais.",
		"lourd" => "ne tombe jamais : un {trou} l'arrête comme un mur, {collision}.",
		"carapace" => "tes sorts ne lui font rien tant qu'une figure ne l'a pas ouverte ({collision}, {explosion} ou un coup dans son {dos}) ; ouverte jusqu'à ta fin de tour.",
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

	// ---- The pictograms: art's kw_* grids in Fx.Glyphs ----

	static readonly Dictionary<(string, Color, int), ImageTexture> Textures = [];

	/// <summary>A keyword's pictogram as a texture, in its colour (or another), <paramref name="scale"/> canvas pixels a dot.</summary>
	public static Texture2D Glyph(string id, Color? colour = null, int scale = 1)
	{
		var c = colour ?? Colour(id);
		if (Textures.TryGetValue((id, c, scale), out var cached))
			return cached;
		var texture = Fx.Glyphs.Texture($"kw_{id}", c, scale);
		// A path, so BBCode's [img] finds it in the resource cache.
		texture.TakeOverPath(GlyphPath(id, c, scale));
		return Textures[(id, c, scale)] = texture;
	}

	static string GlyphPath(string id, Color c, int scale) => $"res://keywords/{id}_{c.ToHtml(false)}_{scale}.tres";

	public static Vector2 GlyphSize(string id, int scale = 1) => Fx.Glyphs.Size($"kw_{id}", scale);

	/// <summary>
	/// A keyword's pictogram drawn out of a sentence, in its family's colour, top-left at (x, y), centred on a line as
	/// high as the font's capitals (7 dots). Returns its width.
	/// </summary>
	public static float Chip(CanvasItem g, string id, float x, float y, int scale = 1)
	{
		var glyph = GlyphSize(id, scale);
		g.DrawTexture(Glyph(id, Colour(id), scale), new Vector2(x, y + MathF.Floor((7 * scale - glyph.Y) / 2)));
		return glyph.X;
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
