using System.Text.Json;

namespace Arena.Core.Content;

/// <summary>
/// All game content, loaded and validated from the JSON files in <c>game/content/</c>. Loading never throws on bad
/// content: it collects every problem with its file, record and field, so one run reports them all.
/// </summary>
public sealed partial class GameContent
{
	public const string RulesFile = "rules.json";
	public const string SpellsFile = "spells.json";
	public const string EnemiesFile = "enemies.json";
	public const string HeroesFile = "heroes.json";
	public const string TableauxFile = "tableaux.json";
	public const string RelicsFile = "relics.json";
	public const string RunFile = "run.json";
	public const string ShopFile = "shop.json";
	public const string ArchetypesFile = "archetypes.json";

	public required Rules Rules { get; init; }
	public required IReadOnlyDictionary<string, SpellDef> Spells { get; init; }
	public required IReadOnlyDictionary<string, EnemyDef> Enemies
	{
		get;
		init
		{
			field = value;
			// CheckBoard reports duplicate glyphs. The rest of validation can still inspect the first record.
			foreach (var enemy in value.Values)
				byGlyph.TryAdd(enemy.Glyph, enemy);
		}
	}
	public required IReadOnlyList<HeroDef> Heroes { get; init; }
	public required IReadOnlyList<TableauDef> Tableaux { get; init; }
	public IReadOnlyDictionary<string, RelicDef> Relics { get; init; } = new Dictionary<string, RelicDef>();
	public RunDef Run { get; init; } = new([]);
	public ShopDef Shop { get; init; } = ShopDef.None;

	/// <summary>The archetypes, as zones of the synergy map, in their file's order.</summary>
	public IReadOnlyDictionary<string, ArchetypeDef> Archetypes { get; init; } = new Dictionary<string, ArchetypeDef>();

	public IReadOnlyList<ContentError> Problems { get; init; } = [];

	public static GameContent Load(IContentSource source)
	{
		var problems = new List<ContentError>();

		// A missing file is one problem, not one per field: its record is read from nothing, its errors dropped.
		Fields Read(string file, string record) => Root(file, source, problems) is { } root
			? new Fields(file, record, root, problems)
			: new Fields(file, record, Fields.Empty, []);

		var rules = ReadRules(Read(RulesFile, "rules"));
		var spells = Records(SpellsFile, "spells", source, problems, ReadSpell);
		var enemies = Records(EnemiesFile, "enemies", source, problems, ReadEnemy);
		var heroes = Records(HeroesFile, "heroes", source, problems, ReadHero);
		var tableaux = Records(TableauxFile, "tableaux", source, problems, ReadTableau);
		var relics = Records(RelicsFile, "relics", source, problems, ReadRelic);
		var run = ReadRun(Read(RunFile, "run"));
		var shop = ReadShop(Read(ShopFile, "shop"));
		var archetypes = Records(ArchetypesFile, "archetypes", source, problems, ReadArchetype);

		var content = new GameContent
		{
			Rules = rules,
			Spells = ById(spells, s => s.Id),
			Enemies = ById(enemies, e => e.Id),
			Heroes = heroes,
			Tableaux = tableaux,
			Relics = ById(relics, r => r.Id),
			Run = run,
			Shop = shop,
			Archetypes = ById(archetypes, a => a.Id),
			Problems = problems,
		};
		CheckReferences(content, enemies, problems);
		// A keyword the texts name must be one the vocabulary knows, as an effect must be.
		problems.AddRange(KeywordText.Check(content));
		return content;
	}

	static void CheckReferences(GameContent content, IReadOnlyList<EnemyDef> enemies, List<ContentError> problems)
	{
		CheckBuild(content, problems);
		CheckBoard(content, enemies, problems);
		CheckRun(content, problems);
	}

	/// <summary>Reads <c>{ "list": [ {...}, ... ] }</c>, one record per item, and reports duplicate ids.</summary>
	static List<T> Records<T>(string file, string list, IContentSource source, List<ContentError> problems, Func<Fields, T> read)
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
			index++;
			if (item.ValueKind != JsonValueKind.Object)
			{
				problems.Add(new ContentError(file, id, "(record)", "must be an object"));
				continue;
			}
			if (!ids.Add(id))
				problems.Add(new ContentError(file, id, "id", "duplicate id"));
			var fields = new Fields(file, id, item, problems);
			result.Add(read(fields));
			fields.RejectUnknown();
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
