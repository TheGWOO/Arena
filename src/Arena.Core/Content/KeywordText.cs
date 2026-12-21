using System.Text.RegularExpressions;

namespace Arena.Core.Content;

/// <summary>
/// The keywords of shown texts (docs/design/keywords.md): a closed vocabulary, like the effects. A text names one as
/// <c>{dos}</c>, or <c>{dos|coups de dos}</c> to show other words for it; <c>{gold:…}</c> is a colour, not a keyword.
/// An unknown keyword is a content error, never a plain word.
/// </summary>
public static partial class KeywordText
{
	/// <summary>Every keyword, by id.</summary>
	public static readonly IReadOnlyList<string> Vocabulary =
	[
		"dos", "collision", "explosion", "mult",
		"poussee", "attraction", "tourner", "teleport", "echange",
		"rocher", "rune", "zone", "vue", "meche", "objet",
		"garde", "fureur",
		"proie", "entrave", "differe",
		"trou", "caisse", "chute", "charge", "vole", "lourd", "carapace",
	];

	/// <summary>The colour tags of <c>{colour:text}</c>, which are not keywords.</summary>
	public static readonly IReadOnlySet<string> Colours = new HashSet<string> { "gold", "red", "teal", "blue", "dim" };

	/// <summary>One keyword in a text: its id and the words shown for it.</summary>
	public readonly record struct Mark(string Id, string Words);

	[GeneratedRegex(@"\{([a-z_]+)(?:\|([^{}|]+))?\}")]
	private static partial Regex KeywordTag();

	[GeneratedRegex(@"\{(\w+):([^{}]+)\}")]
	private static partial Regex ColourTag();

	/// <summary>The keyword tags of a text, in order, known or not.</summary>
	public static IEnumerable<Mark> Marks(string text) =>
		KeywordTag().Matches(text).Select(m => new Mark(m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : m.Groups[1].Value));

	public static bool IsKeyword(string id) => Vocabulary.Contains(id);

	/// <summary>What is wrong with a text's tags: unknown keywords, and braces that open no tag.</summary>
	public static IEnumerable<string> Problems(string text)
	{
		foreach (var mark in Marks(text))
		{
			if (!IsKeyword(mark.Id))
				yield return $"unknown keyword '{mark.Id}' (expected one of: {string.Join(", ", Vocabulary)})";
		}
		var untagged = KeywordTag().Replace(text, "");
		foreach (Match colour in ColourTag().Matches(untagged))
		{
			if (!Colours.Contains(colour.Groups[1].Value))
				yield return $"unknown colour '{colour.Groups[1].Value}' (expected one of: {string.Join(", ", Colours)})";
		}
		var bare = ColourTag().Replace(untagged, "");
		if (bare.Contains('{') || bare.Contains('}'))
			yield return "a brace that is not a keyword {id} or {id|words}";
	}

	/// <summary>The problems of every text the game shows from the content.</summary>
	public static IReadOnlyList<ContentError> Check(GameContent content)
	{
		var problems = new List<ContentError>();
		void Text(string file, string id, string? text)
		{
			foreach (var reason in Problems(text ?? ""))
				problems.Add(new ContentError(file, id, "text", reason));
		}
		foreach (var spell in content.Spells.Values)
			Text(GameContent.SpellsFile, spell.Id, spell.Text);
		foreach (var enemy in content.Enemies.Values)
			Text(GameContent.EnemiesFile, enemy.Id, enemy.Text);
		foreach (var relic in content.Relics.Values)
			Text(GameContent.RelicsFile, relic.Id, relic.Text);
		return problems;
	}

	/// <summary>A text as plain words: each tag gives way to its words.</summary>
	public static string Plain(string text) =>
		ColourTag().Replace(KeywordTag().Replace(text, m => m.Groups[2].Success ? m.Groups[2].Value : m.Groups[1].Value), "$2");
}
