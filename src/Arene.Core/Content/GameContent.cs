using System.Text.Json;

namespace Arene.Core.Content;

/// <summary>
/// The round's basic numbers. Every value is a prototype default from <c>docs/design/arena-round.md</c>, tuned in
/// <c>game/content/rules.json</c>, never in code.
/// </summary>
public sealed record Rules(int GridSize, int ActionPoints, int TurnsPerRound);

/// <summary>
/// All game content, loaded and validated from JSON. Loading never throws on bad content: it collects every
/// problem with its file and field, so one run reports them all.
/// </summary>
public sealed class GameContent
{
	public const string RulesFile = "rules.json";

	public required Rules Rules { get; init; }
	public required IReadOnlyList<ContentError> Problems { get; init; }

	public static GameContent Load(IContentSource source)
	{
		var problems = new List<ContentError>();
		var rules = LoadRules(source.Read(RulesFile), problems);
		return new GameContent { Rules = rules, Problems = problems };
	}

	static Rules LoadRules(string? text, List<ContentError> problems)
	{
		var fallback = new Rules(GridSize: 0, ActionPoints: 0, TurnsPerRound: 0);
		var root = Parse(RulesFile, text, problems);
		if (root is not { } obj)
			return fallback;

		void Error(string field, string reason) => problems.Add(new ContentError(RulesFile, "rules", field, reason));

		int Int(string field, int min, int max)
		{
			if (!obj.TryGetProperty(field, out var value))
			{
				Error(field, "missing");
				return 0;
			}
			if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var n))
			{
				Error(field, "must be an integer");
				return 0;
			}
			if (n < min || n > max)
				Error(field, $"must be between {min} and {max}, got {n}");
			return n;
		}

		var known = new[] { "grid_size", "action_points", "turns_per_round" };
		foreach (var property in obj.EnumerateObject())
		{
			if (!known.Contains(property.Name))
				Error(property.Name, "unknown field");
		}

		return new Rules(
			GridSize: Int("grid_size", 3, 15),
			ActionPoints: Int("action_points", 1, 20),
			TurnsPerRound: Int("turns_per_round", 1, 10));
	}

	static JsonElement? Parse(string file, string? text, List<ContentError> problems)
	{
		if (text is null)
		{
			problems.Add(new ContentError(file, "(file)", "(file)", "missing file"));
			return null;
		}
		try
		{
			using var document = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
			if (document.RootElement.ValueKind != JsonValueKind.Object)
			{
				problems.Add(new ContentError(file, "(file)", "(json)", "the root must be an object"));
				return null;
			}
			return document.RootElement.Clone();
		}
		catch (JsonException e)
		{
			problems.Add(new ContentError(file, "(file)", "(json)", e.Message));
			return null;
		}
	}
}
