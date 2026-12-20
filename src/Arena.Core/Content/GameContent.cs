using System.Text.Json;

namespace Arena.Core.Content;

/// <summary>
/// All game content, loaded and validated from the JSON files in <c>game/content/</c>. Loading never throws on bad
/// content: it collects every problem with its file, record and field, so one run reports them all.
/// </summary>
public sealed class GameContent
{
	public const string RulesFile = "rules.json";
	public const string SpellsFile = "spells.json";
	public const string TargetsFile = "targets.json";
	public const string ClassesFile = "classes.json";
	public const string RoundsFile = "rounds.json";

	public required Rules Rules { get; init; }
	public required IReadOnlyDictionary<string, SpellDef> Spells { get; init; }
	public required IReadOnlyDictionary<string, TargetDef> Targets { get; init; }
	public required IReadOnlyList<ClassDef> Classes { get; init; }
	public required IReadOnlyList<RoundDef> Rounds { get; init; }
	public IReadOnlyList<ContentError> Problems { get; init; } = [];

	static readonly Dictionary<string, SpellPattern> Patterns = new()
	{
		["melee"] = SpellPattern.Melee,
		["line"] = SpellPattern.Line,
		["charge"] = SpellPattern.Charge,
		["leap"] = SpellPattern.Leap,
	};

	static readonly Dictionary<string, EffectKind> EffectKinds = new()
	{
		["push"] = EffectKind.Push,
		["turn_away"] = EffectKind.TurnAway,
	};

	static readonly Dictionary<string, Behaviour> Behaviours = new()
	{
		["turn_to_hero"] = Behaviour.TurnToHero,
		["brute"] = Behaviour.Brute,
	};

	public static GameContent Load(IContentSource source)
	{
		var problems = new List<ContentError>();

		var rules = new Rules(0, 0, 0, 0, 0, 0, 0);
		if (Root(RulesFile, source, problems) is { } rulesRoot)
		{
			var f = new Fields(RulesFile, "rules", rulesRoot, problems);
			rules = new Rules(
				GridSize: f.Int("grid_size", 3, 15),
				ActionPoints: f.Int("action_points", 1, 20),
				MovementPoints: f.Int("movement_points", 0, 20),
				HandSize: f.Int("hand_size", 1, 10),
				TurnsPerRound: f.Int("turns_per_round", 1, 10),
				Hearts: f.Int("hearts", 1, 20),
				ImpactBasePerCell: f.Int("impact_base_per_cell", 0, 100));
			f.RejectUnknown();
		}

		var spells = Records(SpellsFile, "spells", source, problems, ReadSpell);
		var targets = Records(TargetsFile, "targets", source, problems, ReadTarget);
		var classes = Records(ClassesFile, "classes", source, problems, ReadClass);
		var rounds = Records(RoundsFile, "rounds", source, problems, ReadRound);

		CheckReferences(spells, targets, classes, rounds, problems);

		return new GameContent
		{
			Rules = rules,
			Spells = ById(spells, s => s.Id),
			Targets = ById(targets, t => t.Id),
			Classes = classes,
			Rounds = rounds,
			Problems = problems,
		};
	}

	static SpellDef ReadSpell(Fields f)
	{
		var id = f.String("id");
		var name = f.String("name");
		var cost = f.Int("cost", 0, 20);
		var pattern = f.Choice("pattern", Patterns) ?? SpellPattern.Melee;
		var range = f.Int("range", 1, 15);
		var damage = f.Int("base", 0, 1000);
		var effects = new List<Effect>();
		foreach (var item in f.Array("effects", required: false))
		{
			var e = new Fields(SpellsFile, $"{id}.effects", item, f.Problems);
			if (e.Choice("kind", EffectKinds) is not { } kind)
				continue;
			var distance = kind == EffectKind.Push ? e.Int("distance", 1, 15) : 0;
			e.RejectUnknown();
			effects.Add(new Effect(kind, distance));
		}
		if (pattern == SpellPattern.Melee && range != 1)
			f.Error("range", "a melee spell has range 1");
		return new SpellDef(id, name, cost, pattern, range, damage, effects);
	}

	static TargetDef ReadTarget(Fields f) =>
		new(f.String("id"), f.String("name"), f.Int("hp", 1, 10000), f.Choice("behaviour", Behaviours) ?? Behaviour.TurnToHero);

	static ClassDef ReadClass(Fields f) => new(f.String("id"), f.String("name"), f.StringList("deck"));

	static RoundDef ReadRound(Fields f) =>
		new(f.String("id"), f.Int("threshold", 1, 1_000_000), f.Int("obstacles", 0, 50), f.StringList("targets"));

	static void CheckReferences(
		IReadOnlyList<SpellDef> spells,
		IReadOnlyList<TargetDef> targets,
		IReadOnlyList<ClassDef> classes,
		IReadOnlyList<RoundDef> rounds,
		List<ContentError> problems)
	{
		var spellIds = spells.Select(s => s.Id).ToHashSet();
		var targetIds = targets.Select(t => t.Id).ToHashSet();
		foreach (var c in classes)
		{
			if (c.Deck.Count == 0)
				problems.Add(new ContentError(ClassesFile, c.Id, "deck", "must hold at least one spell"));
			foreach (var spell in c.Deck.Where(s => !spellIds.Contains(s)))
				problems.Add(new ContentError(ClassesFile, c.Id, "deck", $"unknown spell '{spell}'"));
		}
		foreach (var r in rounds)
		{
			if (r.Targets.Count == 0)
				problems.Add(new ContentError(RoundsFile, r.Id, "targets", "must hold at least one target"));
			foreach (var target in r.Targets.Where(t => !targetIds.Contains(t)))
				problems.Add(new ContentError(RoundsFile, r.Id, "targets", $"unknown target '{target}'"));
		}
		if (classes.Count == 0)
			problems.Add(new ContentError(ClassesFile, "classes", "(list)", "at least one class is needed"));
		if (rounds.Count == 0)
			problems.Add(new ContentError(RoundsFile, "rounds", "(list)", "at least one round is needed"));
	}

	/// <summary>Reads <c>{ "list": [ {...}, ... ] }</c>, one record per item, and reports duplicate ids.</summary>
	static List<T> Records<T>(
		string file,
		string list,
		IContentSource source,
		List<ContentError> problems,
		Func<Fields, T> read)
	{
		var result = new List<T>();
		if (Root(file, source, problems) is not { } root)
			return result;
		var top = new Fields(file, "(file)", root, problems);
		var ids = new HashSet<string>();
		var index = 0;
		foreach (var item in top.Array(list, required: true))
		{
			var id = item.ValueKind == JsonValueKind.Object && item.TryGetProperty("id", out var idValue)
				&& idValue.ValueKind == JsonValueKind.String ? idValue.GetString()! : $"{list}[{index}]";
			if (item.ValueKind != JsonValueKind.Object)
			{
				problems.Add(new ContentError(file, id, "(record)", "must be an object"));
				index++;
				continue;
			}
			if (!ids.Add(id))
				problems.Add(new ContentError(file, id, "id", "duplicate id"));
			var fields = new Fields(file, id, item, problems);
			result.Add(read(fields));
			fields.RejectUnknown();
			index++;
		}
		top.RejectUnknown();
		return result;
	}

	static Dictionary<string, T> ById<T>(IEnumerable<T> records, Func<T, string> id)
	{
		var map = new Dictionary<string, T>();
		foreach (var r in records)
			map.TryAdd(id(r), r);
		return map;
	}

	static JsonElement? Root(string file, IContentSource source, List<ContentError> problems)
	{
		var text = source.Read(file);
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
