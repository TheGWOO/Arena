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
	public const string RelicsFile = "relics.json";
	public const string RunFile = "run.json";

	public const char Floor = '.';
	public const char Rock = '#';
	public const char HeroGlyph = 'H';

	public required Rules Rules { get; init; }
	public required IReadOnlyDictionary<string, SpellDef> Spells { get; init; }
	public required IReadOnlyDictionary<string, EnemyDef> Enemies { get; init; }
	public required IReadOnlyList<HeroDef> Heroes { get; init; }
	public required IReadOnlyList<TableauDef> Tableaux { get; init; }
	public IReadOnlyDictionary<string, RelicDef> Relics { get; init; } = new Dictionary<string, RelicDef>();
	public RunDef Run { get; init; } = new([]);

	/// <summary>The kinds of reward a tableau can offer.</summary>
	public static readonly IReadOnlySet<string> RewardKinds = new HashSet<string> { "spell", "relic", "upgrade" };
	public IReadOnlyList<ContentError> Problems { get; init; } = [];

	/// <summary>The enemy drawn with this glyph in layouts, or null.</summary>
	public EnemyDef? EnemyByGlyph(char glyph) => Enemies.Values.FirstOrDefault(e => e.Glyph == glyph);

	public TableauDef Tableau(string id) => Tableaux.First(t => t.Id == id);

	/// <summary>The object a <see cref="SpellEffect.PlaceBomb"/> spell creates.</summary>
	public const string BombId = "bomb";

	static readonly Dictionary<string, SpellShape> Shapes = new()
	{
		["melee"] = SpellShape.Melee,
		["ranged"] = SpellShape.Ranged,
		["line"] = SpellShape.Line,
		["around"] = SpellShape.Around,
		["self"] = SpellShape.Self,
	};

	static readonly Dictionary<string, SpellEffect> SpellEffects = new()
	{
		["none"] = SpellEffect.None,
		["push"] = SpellEffect.Push,
		["pull"] = SpellEffect.Pull,
		["teleport"] = SpellEffect.Teleport,
		["swap"] = SpellEffect.Swap,
		["place_rock"] = SpellEffect.PlaceRock,
		["place_bomb"] = SpellEffect.PlaceBomb,
		["bleed"] = SpellEffect.Bleed,
	};

	static readonly Dictionary<string, Attack> Attacks = new()
	{
		["none"] = Attack.None,
		["melee"] = Attack.Melee,
		["ranged"] = Attack.Ranged,
	};

	static readonly Dictionary<string, Quirk> Quirks = new()
	{
		["front_guard"] = Quirk.FrontGuard,
		["explodes"] = Quirk.Explodes,
	};

	static readonly Dictionary<string, EffectKind> EffectKinds = new()
	{
		["base"] = EffectKind.Base,
		["mult"] = EffectKind.Mult,
		["stat"] = EffectKind.Stat,
		["collision_figure"] = EffectKind.CollisionFigure,
		["runes"] = EffectKind.Runes,
		["on"] = EffectKind.On,
	};

	static readonly Dictionary<string, Per> Pers = new()
	{
		["distance"] = Per.Distance,
		["missing_hp"] = Per.MissingHp,
		["mp_left"] = Per.MpLeft,
	};

	static readonly Dictionary<string, Stat> Stats = new()
	{
		["ap"] = Stat.ActionPoints,
		["mp"] = Stat.MovementPoints,
		["max_hp"] = Stat.MaxHp,
		["push"] = Stat.Push,
	};

	static readonly Dictionary<string, TriggerEvent> Events = new()
	{
		["killed"] = TriggerEvent.Killed,
		["teleported"] = TriggerEvent.Teleported,
		["collided"] = TriggerEvent.Collided,
	};

	static readonly Dictionary<string, TriggerAction> Actions = new()
	{
		["gain_ap"] = TriggerAction.GainAp,
		["gain_mp"] = TriggerAction.GainMp,
		["place_rock"] = TriggerAction.PlaceRock,
		["push_on"] = TriggerAction.PushOn,
	};

	/// <summary>The tags a hit can carry; a modifier naming another tag is a content error.</summary>
	public static readonly IReadOnlySet<string> HitTags = new HashSet<string>
	{
		"melee", "ranged", "line", "area", "single", "spell", "collision", "explosion", "rune", "dos",
	};

	/// <summary>The synergy zones (docs/design/mechanics.md, « The synergy map »).</summary>
	public static readonly IReadOnlySet<string> Zones = new HashSet<string> { "force", "choc", "ombre", "terrain", "sang" };

	public static GameContent Load(IContentSource source)
	{
		var problems = new List<ContentError>();

		var rules = new Rules(7, true, 1, 5, 20, 8, 8, 15, 5, 5);
		if (Root(RulesFile, source, problems) is { } rulesRoot)
		{
			var f = new Fields(RulesFile, "rules", rulesRoot, problems);
			rules = new Rules(
				GridSize: f.Int("grid_size", 3, 15),
				ChainMult: f.Bool("chain_mult"),
				FigureMult: f.Int("figure_mult", 0, 100),
				CollisionBase: f.Int("collision_base", 0, 10_000),
				ExplosionBase: f.Int("explosion_base", 0, 10_000),
				ExplosionHeroDamage: f.Int("explosion_hero_damage", 0, 1000),
				HealAfterFight: f.Int("heal_after_fight", 0, 1000),
				RestHeal: f.Int("rest_heal", 0, 1000),
				MaxSpells: f.Int("max_spells", 1, 8),
				MaxRelics: f.Int("max_relics", 0, 10),
				RerollHp: f.Int("reroll_hp", 0, 1000, fallback: 4));
			f.RejectUnknown();
		}

		var spells = Records(SpellsFile, "spells", source, problems, ReadSpell);
		var enemies = Records(EnemiesFile, "enemies", source, problems, ReadEnemy);
		var heroes = Records(HeroesFile, "heroes", source, problems, ReadHero);
		var tableaux = Records(TableauxFile, "tableaux", source, problems, ReadTableau);
		// The relics and the run are optional: a content set without them is a single fight (tests, tools).
		var relics = source.Read(RelicsFile) is null ? [] : Records(RelicsFile, "relics", source, problems, ReadRelic);

		var run = new RunDef([]);
		if (source.Read(RunFile) is not null && Root(RunFile, source, problems) is { } runRoot)
		{
			var f = new Fields(RunFile, "run", runRoot, problems);
			var steps = new List<IReadOnlyList<string>>();
			foreach (var step in f.Objects("steps", required: true))
			{
				var doors = step.StringList("doors");
				if (doors.Count == 0)
					step.Error("doors", "a step needs at least one door");
				step.RejectUnknown();
				steps.Add(doors);
			}
			run = new RunDef(steps);
			f.RejectUnknown();
		}

		var content = new GameContent
		{
			Rules = rules,
			Spells = ById(spells, s => s.Id),
			Enemies = ById(enemies, e => e.Id),
			Heroes = heroes,
			Tableaux = tableaux,
			Relics = ById(relics, r => r.Id),
			Run = run,
			Problems = problems,
		};
		CheckReferences(content, enemies, problems);
		return content;
	}

	static IReadOnlyList<string> ReadZones(Fields f)
	{
		var zones = f.StringList("zones", required: false);
		foreach (var zone in zones.Where(z => !Zones.Contains(z)))
			f.Error("zones", $"unknown zone '{zone}' (expected one of: {string.Join(", ", Zones)})");
		return zones;
	}

	static SpellDef ReadSpell(Fields f)
	{
		var shape = f.Choice("shape", Shapes) ?? SpellShape.Melee;
		var (min, max) = f.Range("range", 0, 15, (1, 1));
		var spell = new SpellDef(
			f.String("id"),
			f.String("name"),
			f.Int("cost", 0, 20),
			f.Int("uses", 1, 5, fallback: 1),
			shape,
			min,
			max,
			f.Bool("line_of_sight", fallback: shape == SpellShape.Ranged),
			f.Bool("aligned", fallback: false),
			f.Int("base", 0, 1_000_000, fallback: 0),
			f.Choice("effect", SpellEffects, SpellEffect.None),
			f.Int("amount", 0, 50, fallback: 0),
			ReadZones(f),
			f.String("text"));
		if (spell.Effect is SpellEffect.Push or SpellEffect.Pull or SpellEffect.Bleed && spell.Amount == 0)
			f.Error("amount", "push, pull and bleed need an amount");
		if (spell.Effect is SpellEffect.Pull && !spell.Aligned)
			f.Error("aligned", "a pull needs an aligned target");
		if (spell.NeedsEmpty && spell.Shape != SpellShape.Ranged)
			f.Error("shape", "teleporting and placing aim at a cell: the shape must be ranged");
		if (shape is SpellShape.Ranged && min < 1)
			f.Error("range", "a ranged spell's minimum is at least 1");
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
		var isObject = f.Bool("object", fallback: false);
		var attack = f.Choice("attack", Attacks, Attack.None);
		var (min, max) = f.Range("range", 1, 15, (1, 1));
		if (isObject && attack != Attack.None)
			f.Error("attack", "an object does not attack");
		return new EnemyDef(
			f.String("id"),
			f.String("name"),
			glyph.Length > 0 ? glyph[0] : '?',
			f.Int("hp", 1, 1_000_000_000),
			isObject,
			attack,
			f.Int("steps", 0, 10, fallback: 0),
			f.Int("damage", 0, 10_000, fallback: 0),
			min,
			max,
			quirks,
			f.String("text", required: false),
			f.Int("fuse", 0, 10, fallback: 0));
	}

	static HeroDef ReadHero(Fields f) => new(
		f.String("id"),
		f.String("name"),
		f.Int("hp", 1, 10_000),
		f.Int("action_points", 1, 20),
		f.Int("movement_points", 0, 20),
		f.StringList("bar"));

	static TableauDef ReadTableau(Fields f) => new(
		f.String("id"),
		f.StringList("layout"),
		f.Int("hp_percent", 10, 1000, fallback: 100),
		f.Bool("boss", fallback: false),
		f.String("reward", required: false));

	static RelicDef ReadRelic(Fields f)
	{
		var relic = new RelicDef(f.String("id"), f.String("name"), f.String("text"), ReadZones(f), []);
		var effects = new List<RelicEffect>();
		foreach (var e in f.Objects("effects", required: true))
		{
			var kind = e.Choice("kind", EffectKinds) ?? EffectKind.Base;
			var tags = e.StringList("tags", required: false);
			foreach (var tag in tags.Where(t => !HitTags.Contains(t)))
				e.Error("tags", $"unknown tag '{tag}' (expected one of: {string.Join(", ", HitTags)})");
			var effect = new RelicEffect(
				kind,
				e.Int("amount", -1000, 1000, fallback: 0),
				tags,
				e.Choice("per", Pers, Per.None),
				kind == EffectKind.Stat ? e.Choice("stat", Stats) ?? Stat.ActionPoints : Stat.ActionPoints,
				kind == EffectKind.On ? e.Choice("event", Events) ?? TriggerEvent.Killed : TriggerEvent.Killed,
				kind == EffectKind.On ? e.Choice("do", Actions) ?? TriggerAction.GainAp : TriggerAction.GainAp);
			if (kind is EffectKind.Base or EffectKind.Mult or EffectKind.Stat or EffectKind.CollisionFigure or EffectKind.Runes
				&& effect.Amount == 0)
				e.Error("amount", "this effect needs a non-zero amount");
			e.RejectUnknown();
			effects.Add(effect);
		}
		if (effects.Count == 0)
			f.Error("effects", "a relic needs at least one effect");
		return relic with { Effects = effects };
	}

	static void CheckReferences(GameContent content, IReadOnlyList<EnemyDef> enemies, List<ContentError> problems)
	{
		foreach (var hero in content.Heroes)
		{
			if (hero.Bar.Count == 0 || hero.Bar.Count > content.Rules.MaxSpells)
				problems.Add(new ContentError(HeroesFile, hero.Id, "bar", $"must hold one to {content.Rules.MaxSpells} spells"));
			foreach (var spell in hero.Bar.Where(s => !content.Spells.ContainsKey(s)))
				problems.Add(new ContentError(HeroesFile, hero.Id, "bar", $"unknown spell '{spell}'"));
		}
		foreach (var dup in enemies.GroupBy(e => e.Glyph).Where(g => g.Count() > 1))
			problems.Add(new ContentError(EnemiesFile, dup.Last().Id, "glyph", $"'{dup.Key}' is used twice"));
		if (content.Spells.Values.Any(s => s.Effect == SpellEffect.PlaceBomb) && !content.Enemies.ContainsKey(BombId))
			problems.Add(new ContentError(EnemiesFile, BombId, "id", "a bomb spell needs an object with id 'bomb'"));
		foreach (var tableau in content.Tableaux)
			CheckLayout(content, tableau, problems);
		foreach (var tableau in content.Tableaux.Where(t => t.Reward != "" && !RewardKinds.Contains(t.Reward)))
			problems.Add(new ContentError(TableauxFile, tableau.Id, "reward", $"unknown reward '{tableau.Reward}' (expected one of: {string.Join(", ", RewardKinds)})"));
		var steps = content.Run.Steps;
		for (var i = 0; i < steps.Count; i++)
		{
			foreach (var id in steps[i])
			{
				if (content.Tableaux.FirstOrDefault(t => t.Id == id) is not { } tableau)
					problems.Add(new ContentError(RunFile, "run", "steps", $"unknown tableau '{id}'"));
				else if (i < steps.Count - 1 && tableau.Reward == "")
					problems.Add(new ContentError(TableauxFile, id, "reward", "a fight before the last needs a reward"));
			}
		}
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
		if (!cells.Any(c => content.EnemyByGlyph(c) is { IsObject: false }))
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
