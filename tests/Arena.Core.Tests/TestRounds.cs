using Arena.Core.Content;
using Arena.Core.Grid;
using Arena.Core.Rounds;

namespace Arena.Core.Tests;

/// <summary>Content owned by the tests, so tuning the shipped JSON never breaks a rule test.</summary>
static class TestRounds
{
	public static readonly SpellDef Strike = new("strike", "Frappe", 2, SpellPattern.Melee, 1, 6, []);
	public static readonly SpellDef Shove = new("shove", "Poussée", 2, SpellPattern.Melee, 1, 2, [new Effect(EffectKind.Push, 2)]);
	public static readonly SpellDef Pierce = new("pierce", "Percée", 3, SpellPattern.Line, 3, 5, []);
	public static readonly SpellDef Rush = new("rush", "Ruée", 2, SpellPattern.Charge, 3, 5, []);
	public static readonly SpellDef Feint = new("feint", "Volte", 1, SpellPattern.Melee, 1, 0, [new Effect(EffectKind.TurnAway)]);
	public static readonly SpellDef Leap = new("leap", "Bond", 2, SpellPattern.Leap, 2, 0, []);

	public static GameContent Content(int threshold = 1000, int hp = 100) => new()
	{
		Rules = new Rules(GridSize: 7, ActionPoints: 6, MovementPoints: 3, HandSize: 5, TurnsPerRound: 3, Hearts: 3, ImpactBasePerCell: 4),
		Spells = new[] { Strike, Shove, Pierce, Rush, Feint, Leap }.ToDictionary(s => s.Id),
		Targets = new Dictionary<string, TargetDef>
		{
			["dummy"] = new("dummy", "Mannequin", hp, Behaviour.TurnToHero),
			["brute"] = new("brute", "Brute", hp, Behaviour.Brute),
		},
		Classes = [new ClassDef("test", "Test", ["strike", "strike", "shove", "pierce", "rush", "feint", "leap"])],
		Rounds = [new RoundDef("test", threshold, 0, ["dummy"])],
	};

	/// <summary>A round with the hero at <paramref name="hero"/>, the given targets and a hand in the given order.</summary>
	public static Round Make(Cell hero, TargetPlacement[] targets, string[] hand, Cell[]? obstacles = null,
		int threshold = 1000, int hp = 100) =>
		Round.Start(Content(threshold, hp), seed: 1, new RoundSetup(hero, obstacles ?? [], targets, hand));

	public static TargetPlacement Dummy(int x, int y, Direction facing = Direction.Down) => new("dummy", new Cell(x, y), facing);

	public static TargetPlacement Brute(int x, int y, Direction facing = Direction.Down) => new("brute", new Cell(x, y), facing);

	public static int Card(this Round round, string spellId) => round.Hand.ToList().FindIndex(c => c.Spell.Id == spellId);

	public static IReadOnlyList<RoundEvent> CastAt(this Round round, string spellId, int x, int y) =>
		round.Cast(round.Card(spellId), new Cell(x, y));

	public static List<Hit> Hits(this IEnumerable<RoundEvent> events) => events.OfType<Hit>().ToList();
}
