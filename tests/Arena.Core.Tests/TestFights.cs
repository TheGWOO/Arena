using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Core.Tests;

/// <summary>Content owned by the tests, so tuning the shipped JSON never breaks a rule test.</summary>
static class TestFights
{
	static SpellDef Spell(string id, SpellShape shape, int cost = 1, int @base = 10, SpellEffect effect = SpellEffect.None,
		int amount = 0, int min = 1, int max = 1, bool los = false, bool aligned = false, int uses = 1) =>
		new(id, id, cost, uses, shape, min, max, los, aligned, @base, effect, amount, [], "");

	public static readonly SpellDef Strike = Spell("strike", SpellShape.Melee, uses: 2);
	public static readonly SpellDef Shove = Spell("shove", SpellShape.Melee, effect: SpellEffect.Push, amount: 2);
	public static readonly SpellDef Throw = Spell("throw", SpellShape.Ranged, min: 2, max: 4, los: true);
	public static readonly SpellDef Hook = Spell("hook", SpellShape.Ranged, @base: 0, effect: SpellEffect.Pull, amount: 3, min: 2, max: 4, los: true, aligned: true);
	public static readonly SpellDef Blink = Spell("blink", SpellShape.Ranged, @base: 0, effect: SpellEffect.Teleport, min: 1, max: 3);
	public static readonly SpellDef Swap = Spell("swap", SpellShape.Ranged, @base: 0, effect: SpellEffect.Swap, min: 1, max: 4);
	public static readonly SpellDef Bomb = Spell("bomb", SpellShape.Ranged, @base: 0, effect: SpellEffect.PlaceBomb, min: 1, max: 3);
	public static readonly SpellDef Wall = Spell("wall", SpellShape.Ranged, @base: 0, effect: SpellEffect.PlaceRock, min: 1, max: 2);
	public static readonly SpellDef Pierce = Spell("pierce", SpellShape.Line, max: 3);
	public static readonly SpellDef Whirl = Spell("whirl", SpellShape.Around);
	public static readonly SpellDef Bleed = Spell("bleed", SpellShape.Self, cost: 0, @base: 0, effect: SpellEffect.Bleed, amount: 6, uses: 2);

	public static readonly SpellDef[] All = [Strike, Shove, Throw, Hook, Blink, Swap, Bomb, Wall, Pierce, Whirl, Bleed];

	public const int StrikeSlot = 0, ShoveSlot = 1, ThrowSlot = 2, HookSlot = 3, BlinkSlot = 4, SwapSlot = 5, BombSlot = 6,
		WallSlot = 7, PierceSlot = 8, WhirlSlot = 9, BleedSlot = 10;

	static EnemyDef Enemy(string id, char glyph, long hp, Attack attack = Attack.None, int steps = 0, int damage = 0,
		int min = 1, int max = 1, bool isObject = false, params Quirk[] quirks) =>
		new(id, id, glyph, hp, isObject, attack, steps, damage, min, max, quirks.ToHashSet(), "");

	public static Rules Rules(bool chain = true) => new(
		GridSize: 7, ChainMult: chain, FigureMult: 1, CollisionBase: 5, ExplosionBase: 20, ExplosionHeroDamage: 8,
		HealAfterFight: 8, RestHeal: 15, MaxSpells: 11, MaxRelics: 5);

	public static GameContent Content(bool chain = true) => new()
	{
		Rules = Rules(chain),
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
			[GameContent.BombId] = Enemy(GameContent.BombId, 'O', 1, isObject: true, quirks: Quirk.Explodes) with { Fuse = 1 },
		},
		Heroes = [new HeroDef("hero", "Hero", 60, 6, 3, All.Select(s => s.Id).ToList())],
		Tableaux = [],
	};

	public static RelicDef Relic(params RelicEffect[] effects) => new("r", "r", "", [], effects);

	public static RelicEffect Number(EffectKind kind, int amount, Per per = Per.None, params string[] tags) =>
		new(kind, amount, tags, per, Stat.ActionPoints, TriggerEvent.Killed, TriggerAction.GainAp);

	public static RelicEffect StatTrade(Stat stat, int amount) =>
		new(EffectKind.Stat, amount, [], Per.None, stat, TriggerEvent.Killed, TriggerAction.GainAp);

	public static RelicEffect On(TriggerEvent @event, TriggerAction action, int amount = 1) =>
		new(EffectKind.On, amount, [], Per.None, Stat.ActionPoints, @event, action);

	public static RelicEffect Rule(EffectKind kind, int amount) =>
		new(kind, amount, [], Per.None, Stat.ActionPoints, TriggerEvent.Killed, TriggerAction.GainAp);

	/// <summary>A fight from a 7×7 layout, with the test bar and these relics; enemies start facing the hero.</summary>
	public static Fight Make(string[] layout, params RelicDef[] relics) => Make(true, layout, relics);

	public static Fight Make(bool chain, string[] layout, params RelicDef[] relics)
	{
		var content = Content(chain);
		var loadout = new Loadout(content.Heroes[0], All, relics, 60);
		return Fight.Start(content, new TableauDef("test", layout), loadout);
	}

	public static IReadOnlyList<FightEvent> CastAt(this Fight fight, int slot, int x, int y) => fight.Cast(slot, new Cell(x, y));

	public static List<Hit> Hits(this IEnumerable<FightEvent> events) => events.OfType<Hit>().ToList();

	public static Unit At(this Fight fight, int x, int y) => fight.UnitAt(new Cell(x, y))!;
}
