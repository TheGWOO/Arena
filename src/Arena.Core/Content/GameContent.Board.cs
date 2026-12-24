using Arena.Core.Grid;

namespace Arena.Core.Content;

// The board: the rules' numbers, the enemies, the tableaux and their layouts.
public sealed partial class GameContent
{
	public const char Floor = '.';
	public const char Rock = '#';
	public const char Hole = '_';
	public const char Crate = 'X';
	public const char HeroGlyph = 'H';
	public const char PassageGlyph = '@';

	readonly Dictionary<char, EnemyDef> byGlyph = [];

	/// <summary>The enemy drawn with this glyph in layouts, or null.</summary>
	public EnemyDef? EnemyByGlyph(char glyph) => byGlyph.GetValueOrDefault(glyph);

	public TableauDef Tableau(string id) => Tableaux.First(t => t.Id == id);

	static readonly Dictionary<string, Attack> Attacks = new()
	{
		["none"] = Attack.None,
		["melee"] = Attack.Melee,
		["ranged"] = Attack.Ranged,
		["charge"] = Attack.Charge,
	};

	static readonly Dictionary<string, Quirk> Quirks = new()
	{
		["front_guard"] = Quirk.FrontGuard,
		["explodes"] = Quirk.Explodes,
		["flies"] = Quirk.Flies,
		["heavy"] = Quirk.Heavy,
		["carapace"] = Quirk.Carapace,
	};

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
			UnmarkedRicochetPercent: f.Int("unmarked_ricochet_percent", 1, 100),
			MissingHpStep: f.Int("missing_hp_step", 1, 1000),
			PreyMult: f.Int("prey_mult", 0, 100, fallback: 1),
			ProtectionPercent: f.Int("protection_percent", 1, 99),
			SharedRicochet: f.Bool("shared_ricochet", fallback: false));
		if (rules.ChainMult > rules.BlazeMult)
			f.Error("blaze_mult", "must be at least chain_mult");
		if (rules.GoodTurn > rules.BigTurn || rules.BigTurn > rules.HugeTurn)
			f.Error("huge_turn", "good_turn, big_turn and huge_turn must rise");
		f.RejectUnknown();
		return rules;
	}

	static EnemyDef ReadEnemy(Fields f)
	{
		var glyph = f.String("glyph");
		if (glyph.Length != 1 || IsBoardGlyph(glyph[0]))
			f.Error("glyph", "must be one character other than '.', '#', '_', 'X', 'H' and '@'");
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
			f.Int("fuse", 0, 10, fallback: 0),
			f.Int("ally_steps", 0, 10, fallback: 0),
			f.Int("ally_range", 0, 10, fallback: 0));
		if (isObject && (enemy.Steps != 0 || enemy.Damage != 0))
			f.Error("steps", "an object neither walks nor deals damage");
		if (isObject && enemy.AllySteps != 0)
			f.Error("ally_steps", "an object cannot lead enemies");
		if (isObject && enemy.AllyRange != 0)
			f.Error("ally_range", "an object cannot spot for shooters");
		return enemy;
	}

	static readonly Dictionary<string, Challenge> Challenges = new()
	{
		["pair"] = Challenge.Pair,
		["back"] = Challenge.Back,
		["impact"] = Challenge.Impact,
	};

	static TableauDef ReadTableau(Fields f)
	{
		var tableau = new TableauDef(
			f.String("id"),
			f.StringList("layout"),
			f.Int("hp_percent", 10, 1000, fallback: 100),
			f.Bool("boss", fallback: false),
			f.Choice("reward", Rewards, Reward.None),
			f.Int("par", 0, 50, fallback: 0),
			f.Bool("crumble", fallback: false))
		{
			Challenge = f.Choice("challenge", Challenges, Challenge.None),
			PassageSpell = f.Has("passage_spell") ? f.String("passage_spell") : null,
		};
		if (tableau.Crumble && !tableau.Boss)
			f.Error("crumble", "only a boss's tableau crumbles");
		var ends = tableau.Layout.SelectMany((row, y) => row.Select((glyph, x) => (glyph, cell: new Cell(x, y))))
			.Where(p => p.glyph == PassageGlyph).Select(p => p.cell).ToArray();
		if (ends.Length == 0)
			return tableau;
		if (ends.Length == 2 && !ends[0].IsAdjacent(ends[1]))
			return tableau with { Passage = (ends[0], ends[1]) };
		f.Error("layout", "a passage needs two nonadjacent '@' cells");
		return tableau;
	}

	static bool IsBoardGlyph(char c) => c is Floor or Rock or Hole or Crate or HeroGlyph or PassageGlyph;

	static void CheckBoard(GameContent content, IReadOnlyList<EnemyDef> enemies, List<ContentError> problems)
	{
		foreach (var dup in enemies.GroupBy(e => e.Glyph).Where(g => g.Count() > 1))
			problems.Add(new ContentError(EnemiesFile, dup.Last().Id, "glyph", $"'{dup.Key}' is used twice"));
		foreach (var tableau in content.Tableaux)
			CheckLayout(content, tableau, problems);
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
		if (tableau.PassageSpell is { } id && (tableau.Passage is null || !content.Spells.TryGetValue(id, out var spell)
			|| spell is not { IsArea: false, Aim: Aim.Unit, Base: > 0, IsMelee: false, Effect: SpellEffect.None, Delay: false }))
			problems.Add(new ContentError(TableauxFile, tableau.Id, "passage_spell", "needs a passage and a direct ranged strike"));
		if (cells.Count(c => c == HeroGlyph) != 1)
			Error("must place the hero 'H' exactly once");
		if (!cells.Any(c => content.EnemyByGlyph(c) is { IsObject: false }))
			Error("must place at least one enemy");
		foreach (var unknown in cells.Distinct().Where(c => !IsBoardGlyph(c) && content.EnemyByGlyph(c) is null))
			Error($"unknown cell '{unknown}'");
	}
}
