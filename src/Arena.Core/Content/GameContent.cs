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
	public const string EnemiesFile = "enemies.json";
	public const string HeroesFile = "heroes.json";
	public const string TableauxFile = "tableaux.json";

	public const char Floor = '.';
	public const char Rock = '#';
	public const char HeroGlyph = 'H';

	public required Rules Rules { get; init; }
	public required IReadOnlyDictionary<string, SpellDef> Spells { get; init; }
	public required IReadOnlyDictionary<string, EnemyDef> Enemies { get; init; }
	public required IReadOnlyList<HeroDef> Heroes { get; init; }
	public required IReadOnlyList<TableauDef> Tableaux { get; init; }
	public IReadOnlyList<ContentError> Problems { get; init; } = [];

	/// <summary>The enemy drawn with this glyph in layouts, or null.</summary>
	public EnemyDef? EnemyByGlyph(char glyph) => Enemies.Values.FirstOrDefault(e => e.Glyph == glyph);

	static readonly Dictionary<string, SpellPattern> Patterns = new()
	{
		["melee"] = SpellPattern.Melee,
		["line"] = SpellPattern.Line,
		["charge"] = SpellPattern.Charge,
		["leap"] = SpellPattern.Leap,
	};

	static readonly Dictionary<string, Behaviour> Behaviours = new()
	{
		["inert"] = Behaviour.Inert,
		["brute"] = Behaviour.Brute,
		["lancer"] = Behaviour.Lancer,
	};

	static readonly Dictionary<string, Quirk> Quirks = new()
	{
		["front_guard"] = Quirk.FrontGuard,
		["explodes"] = Quirk.Explodes,
		["faces_hero"] = Quirk.FacesHero,
	};

	public static GameContent Load(IContentSource source)
	{
		var problems = new List<ContentError>();

		var rules = new Rules(7, 0, true, 1, 0, 0, 0);
		if (Root(RulesFile, source, problems) is { } rulesRoot)
		{
			var f = new Fields(RulesFile, "rules", rulesRoot, problems);
			rules = new Rules(
				GridSize: f.Int("grid_size", 3, 15),
				ImpactBasePerCell: f.Int("impact_base_per_cell", 0, 10_000),
				ChainMult: f.Bool("chain_mult"),
				FigureMult: f.Int("figure_mult", 0, 100),
				CrossfirePercent: f.Int("crossfire_percent", 0, 100),
				ExplosionBase: f.Int("explosion_base", 0, 10_000),
				ExplosionHeroDamage: f.Int("explosion_hero_damage", 0, 1000));
			f.RejectUnknown();
		}

		var spells = Records(SpellsFile, "spells", source, problems, ReadSpell);
		var enemies = Records(EnemiesFile, "enemies", source, problems, ReadEnemy);
		var heroes = Records(HeroesFile, "heroes", source, problems, ReadHero);
		var tableaux = Records(TableauxFile, "tableaux", source, problems, ReadTableau);

		var content = new GameContent
		{
			Rules = rules,
			Spells = ById(spells, s => s.Id),
			Enemies = ById(enemies, e => e.Id),
			Heroes = heroes,
			Tableaux = tableaux,
			Problems = problems,
		};
		CheckReferences(content, enemies, problems);
		return content;
	}

	static SpellDef ReadSpell(Fields f)
	{
		var id = f.String("id");
		var spell = new SpellDef(
			id,
			f.String("name"),
			f.Int("cost", 0, 20),
			f.Choice("pattern", Patterns) ?? SpellPattern.Melee,
			f.Int("range", 1, 15, fallback: 1),
			f.Int("base", 0, 1_000_000),
			f.Int("push", 0, 15, fallback: 0));
		if (spell.Pattern == SpellPattern.Melee && spell.Range != 1)
			f.Error("range", "a melee spell has range 1");
		return spell;
	}

	static EnemyDef ReadEnemy(Fields f)
	{
		var glyph = f.String("glyph");
		if (glyph.Length != 1 || glyph[0] is Floor or Rock or HeroGlyph)
			f.Error("glyph", "must be one character other than '.', '#' and 'H'");
		var quirks = new HashSet<Quirk>();
		foreach (var word in f.StringList("quirks", required: false))
		{
			if (Quirks.TryGetValue(word, out var quirk))
				quirks.Add(quirk);
			else
				f.Error("quirks", $"unknown quirk '{word}' (expected one of: {string.Join(", ", Quirks.Keys)})");
		}
		return new EnemyDef(
			f.String("id"),
			f.String("name"),
			glyph.Length > 0 ? glyph[0] : '?',
			f.Int("hp", 1, 1_000_000_000),
			f.Choice("behaviour", Behaviours) ?? Behaviour.Inert,
			f.Int("steps", 0, 10, fallback: 0),
			f.Int("damage", 0, 10_000, fallback: 0),
			quirks);
	}

	static HeroDef ReadHero(Fields f) => new(
		f.String("id"),
		f.String("name"),
		f.Int("hp", 1, 10_000),
		f.Int("action_points", 1, 20),
		f.Int("movement_points", 0, 20),
		f.StringList("bar"));

	static TableauDef ReadTableau(Fields f) => new(f.String("id"), f.StringList("layout"));

	static void CheckReferences(GameContent content, IReadOnlyList<EnemyDef> enemies, List<ContentError> problems)
	{
		foreach (var hero in content.Heroes)
		{
			if (hero.Bar.Count is 0 or > 5)
				problems.Add(new ContentError(HeroesFile, hero.Id, "bar", "must hold one to five spells"));
			foreach (var spell in hero.Bar.Where(s => !content.Spells.ContainsKey(s)))
				problems.Add(new ContentError(HeroesFile, hero.Id, "bar", $"unknown spell '{spell}'"));
		}
		foreach (var dup in enemies.GroupBy(e => e.Glyph).Where(g => g.Count() > 1))
			problems.Add(new ContentError(EnemiesFile, dup.Last().Id, "glyph", $"'{dup.Key}' is used twice"));
		foreach (var tableau in content.Tableaux)
			CheckLayout(content, tableau, problems);
		if (content.Heroes.Count == 0)
			problems.Add(new ContentError(HeroesFile, "heroes", "(list)", "at least one hero is needed"));
		if (content.Tableaux.Count == 0)
			problems.Add(new ContentError(TableauxFile, "tableaux", "(list)", "at least one tableau is needed"));
	}

	static void CheckLayout(GameContent content, TableauDef tableau, List<ContentError> problems)
	{
		void Error(string reason) => problems.Add(new ContentError(TableauxFile, tableau.Id, "layout", reason));

		var size = content.Rules.GridSize;
		if (tableau.Layout.Count != size || tableau.Layout.Any(row => row.Length != size))
			Error($"must be {size} rows of {size} cells");
		var cells = string.Concat(tableau.Layout);
		if (cells.Count(c => c == HeroGlyph) != 1)
			Error("must place the hero 'H' exactly once");
		if (!cells.Any(c => content.EnemyByGlyph(c) is not null))
			Error("must place at least one enemy");
		foreach (var unknown in cells.Distinct().Where(c => c is not (Floor or Rock or HeroGlyph) && content.EnemyByGlyph(c) is null))
			Error($"unknown cell '{unknown}'");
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
