using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Core.Tests;

/// <summary>Content owned by the tests, so tuning the shipped JSON never breaks a rule test.</summary>
static class TestFights
{
	static SpellDef Spell(string id, int cost = 1, int @base = 10, SpellEffect effect = SpellEffect.None, int amount = 0,
		int min = 1, int max = 1, bool los = false, Pattern pattern = Pattern.Any, Area area = Area.Cell, bool turns = false,
		int uses = 1)
	{
		var places = effect is SpellEffect.Teleport or SpellEffect.PlaceRock or SpellEffect.PlaceBomb;
		var aim = places ? Aim.Empty : area != Area.Cell || max == 0 ? Aim.Cell : Aim.Unit;
		return new(id, id, cost, uses, min, max, pattern, los, aim, area, @base, effect, amount, turns, [], "");
	}

	public static readonly SpellDef Strike = Spell("strike", uses: 2);
	public static readonly SpellDef Shove = Spell("shove", effect: SpellEffect.Push, amount: 2);
	public static readonly SpellDef Throw = Spell("throw", min: 2, max: 4, los: true);
	public static readonly SpellDef Hook = Spell("hook", @base: 0, effect: SpellEffect.Pull, amount: 3, min: 2, max: 4, los: true, pattern: Pattern.Line);
	public static readonly SpellDef Blink = Spell("blink", @base: 0, effect: SpellEffect.Teleport, min: 1, max: 3);
	public static readonly SpellDef Swap = Spell("swap", @base: 0, effect: SpellEffect.Swap, min: 1, max: 4);
	public static readonly SpellDef Bomb = Spell("bomb", @base: 0, effect: SpellEffect.PlaceBomb, min: 1, max: 3);
	public static readonly SpellDef Wall = Spell("wall", @base: 0, effect: SpellEffect.PlaceRock, min: 1, max: 2);
	public static readonly SpellDef Pierce = Spell("pierce", max: 3, pattern: Pattern.Line, area: Area.Line);
	public static readonly SpellDef Whirl = Spell("whirl", min: 0, max: 0, area: Area.Circle);
	public static readonly SpellDef Bleed = Spell("bleed", cost: 0, @base: 0, effect: SpellEffect.Bleed, amount: 6, min: 0, max: 0, uses: 2);
	public static readonly SpellDef Feint = Spell("feint", @base: 0, max: 3, turns: true);
	public static readonly SpellDef Burst = Spell("burst", min: 2, max: 4, los: true, area: Area.Cross);
	public static readonly SpellDef Jab = Spell("jab", cost: 2, uses: 0);
	public static readonly SpellDef Bash = Spell("bash", effect: SpellEffect.Push, amount: 1, turns: true);
	public static readonly SpellDef Bolt = Spell("bolt", max: 3, pattern: Pattern.Diagonal, los: true);

	public static readonly SpellDef[] All = [Strike, Shove, Throw, Hook, Blink, Swap, Bomb, Wall, Pierce, Whirl, Bleed, Feint, Burst, Jab, Bash, Bolt];

	public const int StrikeSlot = 0, ShoveSlot = 1, ThrowSlot = 2, HookSlot = 3, BlinkSlot = 4, SwapSlot = 5, BombSlot = 6,
		WallSlot = 7, PierceSlot = 8, WhirlSlot = 9, BleedSlot = 10, FeintSlot = 11, BurstSlot = 12, JabSlot = 13, BashSlot = 14,
		BoltSlot = 15;

	static EnemyDef Enemy(string id, char glyph, long hp, Attack attack = Attack.None, int steps = 0, int damage = 0,
		int min = 1, int max = 1, bool isObject = false, params Quirk[] quirks) =>
		new(id, id, glyph, hp, isObject, attack, steps, damage, min, max, quirks.ToHashSet(), "");

	public static Rules Rules() => new(
		GridSize: 7, FigureMult: 1, CollisionBase: 5, ExplosionBase: 20, ExplosionHeroDamage: 8, HealAfterFight: 8,
		MaxSpells: 16, MaxRelics: 5, Par: 4, FuryDamage: 50, ChainMult: 4, BlazeMult: 7, GoodTurn: 25, BigTurn: 50, HugeTurn: 100,
		RecordGain: 150, BleedAp: 2, FarDistance: 4, UnmarkedRicochetPercent: 50, MissingHpStep: 10, PreyMult: 1, ProtectionPercent: 50);

	public static GameContent Content() => new()
	{
		Rules = Rules(),
		Spells = All.ToDictionary(s => s.Id),
		Enemies = new Dictionary<string, EnemyDef>
		{
			// Huge HP unless a test is about kills, so numbers read plainly.
			["dummy"] = Enemy("dummy", 'M', 10_000),
			["weak"] = Enemy("weak", 'W', 10),
			["brute"] = Enemy("brute", 'B', 10_000, Attack.Melee, steps: 2, damage: 7),
			["slinger"] = Enemy("slinger", 'L', 10_000, Attack.Ranged, steps: 1, damage: 5, min: 2, max: 4),
			["guard"] = Enemy("guard", 'G', 10_000, quirks: Quirk.FrontGuard),
			["keg"] = Enemy("keg", 'K', 1, isObject: true, quirks: Quirk.Explodes),
			["powder"] = Enemy("powder", 'P', 40, quirks: Quirk.Explodes),
			["bird"] = Enemy("bird", 'V', 10_000, Attack.Melee, steps: 3, damage: 4, quirks: Quirk.Flies),
			["golem"] = Enemy("golem", 'Y', 10_000, quirks: Quirk.Heavy),
			["shell"] = Enemy("shell", 'S', 10_000, quirks: [Quirk.Carapace, Quirk.Heavy]),
			["bull"] = Enemy("bull", 'T', 10_000, Attack.Charge, steps: 2, damage: 8),
			[GameContent.BombId] = Enemy(GameContent.BombId, 'O', 1, isObject: true, quirks: Quirk.Explodes) with { Fuse = 1 },
		},
		Heroes = [new HeroDef("hero", "Hero", 60, 6, 3, All.Select(s => s.Id).ToList())],
		Tableaux = [],
	};

	public static RelicDef Relic(params RelicEffect[] effects) => new("r", "r", "", [], effects);

	public static RelicEffect Number(EffectKind kind, int amount, Per per = Per.None, HitTag tags = HitTag.None) =>
		new(kind, amount, tags, per, Stat.ActionPoints, TriggerEvent.Killed, TriggerAction.GainAp);

	public static RelicEffect StatTrade(Stat stat, int amount) =>
		new(EffectKind.Stat, amount, HitTag.None, Per.None, stat, TriggerEvent.Killed, TriggerAction.GainAp);

	public static RelicEffect On(TriggerEvent @event, TriggerAction action, int amount = 1) =>
		new(EffectKind.On, amount, HitTag.None, Per.None, Stat.ActionPoints, @event, action);

	public static RelicEffect Rule(EffectKind kind, int amount) =>
		new(kind, amount, HitTag.None, Per.None, Stat.ActionPoints, TriggerEvent.Killed, TriggerAction.GainAp);

	/// <summary>A fight from a 7×7 layout, with the test bar and these relics; enemies start facing the hero.</summary>
	public static Fight Make(string[] layout, params RelicDef[] relics) => Make(layout, Scale.One, relics);

	/// <summary>The same, with the enemies grown by a stage's scale.</summary>
	public static Fight Make(string[] layout, Scale scale, params RelicDef[] relics) =>
		Make(new TableauDef("test", layout), scale, relics);

	/// <summary>A fight on this tableau (its flags, such as a crumbling edge), with the test bar.</summary>
	public static Fight Make(TableauDef tableau, Scale scale, params RelicDef[] relics)
	{
		var content = Content();
		var loadout = new Loadout(content.Heroes[0], All, relics, 60);
		return Fight.Start(content, tableau, loadout, scale);
	}

	public static IReadOnlyList<FightEvent> CastAt(this Fight fight, int slot, int x, int y) => fight.Cast(slot, new Cell(x, y));

	public static List<Hit> Hits(this IEnumerable<FightEvent> events) => events.OfType<Hit>().ToList();

	public static Unit At(this Fight fight, int x, int y) => fight.UnitAt(new Cell(x, y))!;
}
