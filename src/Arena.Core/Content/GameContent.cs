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
	public const string ShopFile = "shop.json";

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
	public ShopDef Shop { get; init; } = ShopDef.None;

	public IReadOnlyList<ContentError> Problems { get; init; } = [];

	/// <summary>The enemy drawn with this glyph in layouts, or null.</summary>
	public EnemyDef? EnemyByGlyph(char glyph) => Enemies.Values.FirstOrDefault(e => e.Glyph == glyph);

	public TableauDef Tableau(string id) => Tableaux.First(t => t.Id == id);

	/// <summary>The object a <see cref="SpellEffect.PlaceBomb"/> spell creates.</summary>
	public const string BombId = "bomb";

	static readonly Dictionary<string, Pattern> Patterns = new()
	{
		["any"] = Pattern.Any,
		["line"] = Pattern.Line,
		["diagonal"] = Pattern.Diagonal,
	};

	static readonly Dictionary<string, Area> Areas = new()
	{
		["cell"] = Area.Cell,
		["cross"] = Area.Cross,
		["circle"] = Area.Circle,
		["line"] = Area.Line,
	};

	static readonly Dictionary<string, Aim> Aims = new()
	{
		["unit"] = Aim.Unit,
		["cell"] = Aim.Cell,
		["empty"] = Aim.Empty,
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

	static readonly Dictionary<string, Reward> Rewards = new()
	{
		["spell"] = Reward.Spell,
		["relic"] = Reward.Relic,
		["upgrade"] = Reward.Upgrade,
	};

	static readonly Dictionary<string, Reward> PactGains = new()
	{
		["relic"] = Reward.Relic,
		["upgrade"] = Reward.Upgrade,
	};

	static readonly Dictionary<string, PackKind> PackKinds = new()
	{
		["any"] = PackKind.Any,
		["spell"] = PackKind.Spell,
		["relic"] = PackKind.Relic,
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
		["times"] = EffectKind.Times,
		["collision_figure"] = EffectKind.CollisionFigure,
		["runes"] = EffectKind.Runes,
		["push_turns"] = EffectKind.PushTurns,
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
		["range"] = Stat.Range,
	};

	static readonly Dictionary<string, TriggerEvent> Events = new()
	{
		["killed"] = TriggerEvent.Killed,
		["killed_dos"] = TriggerEvent.KilledFromBehind,
		["teleported"] = TriggerEvent.Teleported,
		["collided"] = TriggerEvent.Collided,
		["exploded"] = TriggerEvent.Exploded,
		["cast"] = TriggerEvent.Cast,
		["rune"] = TriggerEvent.Rune,
	};

	static readonly Dictionary<string, TriggerAction> Actions = new()
	{
		["gain_ap"] = TriggerAction.GainAp,
		["gain_mp"] = TriggerAction.GainMp,
		["place_rock"] = TriggerAction.PlaceRock,
		["push_on"] = TriggerAction.PushOn,
		["add_mult"] = TriggerAction.AddMult,
		["heal"] = TriggerAction.Heal,
	};

	/// <summary>The tags a hit can carry; a modifier naming another tag is a content error.</summary>
	public static readonly IReadOnlySet<string> HitTags = new HashSet<string>
	{
		"melee", "ranged", "line", "area", "single", "spell", "collision", "explosion", "rune", "dos", "far",
	};

	/// <summary>The archetypes, as zones of the synergy map (docs/design/mechanics.md §5).</summary>
	public static readonly IReadOnlySet<string> Zones = new HashSet<string>
	{
		"choc", "ombre", "rafale", "artificier", "geomancien", "tireur", "sang",
	};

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
			Problems = problems,
		};
		CheckReferences(content, enemies, problems);
		// A keyword the texts name must be one the vocabulary knows, as an effect must be.
		problems.AddRange(KeywordText.Check(content));
		return content;
	}

	static Rules ReadRules(Fields f)
	{
		var rules = new Rules(
			GridSize: f.Int("grid_size", 3, 15),
			FigureMult: f.Int("figure_mult", 0, 100),
			CollisionBase: f.Int("collision_base", 0, 10_000),
			ExplosionBase: f.Int("explosion_base", 0, 10_000),
			ExplosionHeroDamage: f.Int("explosion_hero_damage", 0, 1000),
			HealAfterFight: f.Int("heal_after_fight", 0, 1000),
			MaxSpells: f.Int("max_spells", 1, 8),
			MaxRelics: f.Int("max_relics", 0, 10),
			Par: f.Int("par", 1, 50),
			FuryDamage: f.Int("fury_damage", 0, 1000),
			ChainMult: f.Int("chain_mult", 2, 1000),
			BlazeMult: f.Int("blaze_mult", 2, 1000),
			GoodTurn: f.Int("good_turn", 1, 10_000),
			BigTurn: f.Int("big_turn", 1, 10_000),
			HugeTurn: f.Int("huge_turn", 1, 10_000),
			RecordGain: f.Int("record_gain", 100, 10_000),
			BleedAp: f.Int("bleed_ap", 0, 20),
			FarDistance: f.Int("far_distance", 1, 15),
			MissingHpStep: f.Int("missing_hp_step", 1, 1000));
		if (rules.ChainMult > rules.BlazeMult)
			f.Error("blaze_mult", "must be at least chain_mult");
		if (rules.GoodTurn > rules.BigTurn || rules.BigTurn > rules.HugeTurn)
			f.Error("huge_turn", "good_turn, big_turn and huge_turn must rise");
		f.RejectUnknown();
		return rules;
	}

	static RunDef ReadRun(Fields f)
	{
		var steps = new List<IReadOnlyList<string>>();
		foreach (var step in f.Objects("steps", required: true))
		{
			var doors = step.StringList("doors");
			if (doors.Count == 0)
				step.Error("doors", "a step needs at least one door");
			step.RejectUnknown();
			steps.Add(doors);
		}
		if (steps.Count == 0)
			f.Error("steps", "a run needs at least one step");
		f.RejectUnknown();
		return new RunDef(steps);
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
		var (min, max) = f.Range("range", 0, 15, (1, 1));
		var effect = f.Choice("effect", SpellEffects, SpellEffect.None);
		var area = f.Choice("area", Areas, Area.Cell);
		var places = effect is SpellEffect.Teleport or SpellEffect.PlaceRock or SpellEffect.PlaceBomb;
		var aim = f.Choice("aim", Aims, places ? Aim.Empty : area != Area.Cell || max == 0 ? Aim.Cell : Aim.Unit);
		var spell = new SpellDef(
			f.String("id"),
			f.String("name"),
			f.Int("cost", 0, 20),
			f.Int("uses", 0, 5, fallback: 1),
			min,
			max,
			f.Choice("pattern", Patterns, Pattern.Any),
			f.Bool("line_of_sight", fallback: max >= 2),
			aim,
			area,
			f.Int("base", 0, 1_000_000, fallback: 0),
			effect,
			f.Int("amount", 0, 50, fallback: 0),
			f.Bool("turns", fallback: false),
			ReadZones(f),
			f.String("text"));
		if (spell.Effect is SpellEffect.Push or SpellEffect.Pull or SpellEffect.Bleed && spell.Amount == 0)
			f.Error("amount", "push, pull and bleed need an amount");
		if (spell.Effect is SpellEffect.Pull && spell.Pattern != Pattern.Line)
			f.Error("pattern", "a pull needs a target in line");
		if (spell.Area == Area.Line && spell.Pattern != Pattern.Line)
			f.Error("pattern", "a line area needs a target in line");
		if (places && (spell.Aim != Aim.Empty || spell.Area != Area.Cell || spell.OnSelf))
			f.Error("aim", "teleporting and placing aim at one free cell");
		if (spell.Effect is SpellEffect.Bleed != spell.OnSelf && spell.Area == Area.Cell)
			f.Error("range", "a bleed, and only a bleed, is cast on the hero alone (range [0, 0])");
		if (spell.OnSelf && spell.Aim != Aim.Cell)
			f.Error("aim", "a spell cast on the hero aims at its cell");
		if (!spell.OnSelf && min < 1)
			f.Error("range", "a spell cast away from the hero has a minimum of at least 1");
		if (spell.Amount != 0 && spell.Effect is not (SpellEffect.Push or SpellEffect.Pull or SpellEffect.Bleed))
			f.Error("amount", "only push, pull and bleed have an amount");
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
		if (attack != Attack.Ranged && f.Has("range"))
			f.Error("range", "only a ranged enemy has a range");
		var enemy = new EnemyDef(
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
		if (isObject && (enemy.Steps != 0 || enemy.Damage != 0))
			f.Error("steps", "an object neither walks nor deals damage");
		return enemy;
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
		f.Choice("reward", Rewards, Reward.None),
		f.Int("par", 0, 50, fallback: 0));

	static RelicDef ReadRelic(Fields f)
	{
		var relic = new RelicDef(f.String("id"), f.String("name"), f.String("text"), ReadZones(f), [], f.Bool("rare", fallback: false));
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
			if (kind is EffectKind.Times && effect.Amount < 2)
				e.Error("amount", "a ×Mult needs an amount of at least 2");
			if (kind is not (EffectKind.Base or EffectKind.Mult) && effect.Per != Per.None)
				e.Error("per", "only base and mult scale with a stat");
			if (kind is not (EffectKind.Base or EffectKind.Mult or EffectKind.Times) && tags.Count > 0)
				e.Error("tags", "only base, mult and times pick hits by tags");
			if (kind is EffectKind.On && effect.Do is TriggerAction.GainAp or TriggerAction.GainMp or TriggerAction.AddMult
				or TriggerAction.Heal && effect.Amount <= 0)
				e.Error("amount", "this trigger needs an amount above 0");
			if ((kind is EffectKind.PushTurns || kind is EffectKind.On && effect.Do is TriggerAction.PlaceRock) && effect.Amount != 0)
				e.Error("amount", "this effect takes no amount");
			e.RejectUnknown();
			effects.Add(effect);
		}
		if (effects.Count == 0)
			f.Error("effects", "a relic needs at least one effect");
		return relic with { Effects = effects };
	}

	static ShopDef ReadShop(Fields f)
	{
		var ids = new HashSet<string>();
		void Unique(Fields p, string id)
		{
			if (!ids.Add(id))
				p.Error("id", "duplicate id");
		}

		var packs = new List<PackDef>();
		foreach (var p in f.Objects("packs", required: true))
		{
			var kind = p.Choice("kind", PackKinds, PackKind.Any);
			var zone = p.String("zone", required: false);
			if (zone != "" && !Zones.Contains(zone))
				p.Error("zone", $"unknown zone '{zone}'");
			var id = p.String("id");
			Unique(p, id);
			packs.Add(new PackDef(id, p.String("name"), p.Int("price", 0, 100), kind, zone, p.Int("size", 1, 5), p.Bool("rare", fallback: false)));
			p.RejectUnknown();
		}
		var pacts = new List<PactDef>();
		foreach (var p in f.Objects("pacts", required: true))
		{
			var gain = p.Choice("gain", PactGains, Reward.None);
			var pactId = p.String("id");
			Unique(p, pactId);
			var pact = new PactDef(pactId, p.String("name"), p.Int("hp", 0, 100, fallback: 0), p.Int("max_hp", 0, 100, fallback: 0),
				p.Int("enemy_hp", 0, 500, fallback: 0), p.Int("gold", 0, 100, fallback: 0), gain);
			if (pact.Hp + pact.MaxHp + pact.EnemyHp == 0)
				p.Error("hp", "a pact costs something: hp, max_hp or enemy_hp");
			if (pact.Gold == 0 && gain == Reward.None)
				p.Error("gold", "a pact gives something: gold or a gain");
			pacts.Add(pact);
			p.RejectUnknown();
		}
		var shop = new ShopDef(
			f.Int("gold_start", 0, 100),
			f.Int("gold_per_fight", 0, 100),
			f.Int("gold_clean", 0, 100),
			f.Int("spell_price", 0, 100),
			f.Int("relic_price", 0, 100),
			f.Int("rare_price", 0, 100),
			f.Int("reroll_price", 0, 100),
			f.Int("reroll_step", 0, 100),
			f.Int("rest_price", 0, 100),
			f.Int("rest_heal", 0, 1000),
			f.Int("cards", 0, 5),
			f.Int("loot_size", 0, 5),
			f.Int("rare_odds", 1, 100),
			f.Int("pact_max_hp_floor", 1, 1000),
			ReadUpgrades(f.Object("upgrades")),
			packs,
			pacts);
		f.RejectUnknown();
		return shop;
	}

	static UpgradeRules ReadUpgrades(Fields f)
	{
		var upgrades = new UpgradeRules(
			f.Int("offers", 0, 5),
			f.Int("base_min", 0, 1000),
			f.Int("base_percent", 0, 1000),
			f.Int("max_uses", 1, 5),
			f.Int("max_range", 1, 15));
		f.RejectUnknown();
		return upgrades;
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
		if (content.Spells.Values.Any(s => s.Effect == SpellEffect.PlaceBomb) && content.Enemies.GetValueOrDefault(BombId) is not { IsObject: true })
			problems.Add(new ContentError(EnemiesFile, BombId, "id", "a bomb spell needs an object with id 'bomb'"));
		foreach (var tableau in content.Tableaux)
			CheckLayout(content, tableau, problems);
		var steps = content.Run.Steps;
		for (var i = 0; i < steps.Count; i++)
		{
			foreach (var id in steps[i])
			{
				if (content.Tableaux.FirstOrDefault(t => t.Id == id) is not { } tableau)
					problems.Add(new ContentError(RunFile, "run", "steps", $"unknown tableau '{id}'"));
				else if (i < steps.Count - 1 && tableau.Reward == Reward.None)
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
