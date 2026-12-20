using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Core.Tests;

/// <summary>Content owned by the tests, so tuning the shipped JSON never breaks a rule test.</summary>
static class TestFights
{
	public static readonly SpellDef Strike = new("strike", "Frappe", 1, SpellPattern.Melee, 1, 10, 0);
	public static readonly SpellDef Shove = new("shove", "Poussée", 2, SpellPattern.Melee, 1, 10, 2);
	public static readonly SpellDef Pierce = new("pierce", "Percée", 3, SpellPattern.Line, 3, 10, 0);
	public static readonly SpellDef Rush = new("rush", "Ruée", 2, SpellPattern.Charge, 3, 10, 0);
	public static readonly SpellDef Leap = new("leap", "Bond", 2, SpellPattern.Leap, 2, 0, 0);

	public static Rules Rules(bool chain = true) => new(
		GridSize: 7, ImpactBasePerCell: 20, ChainMult: chain, FigureMult: 1, CrossfirePercent: 25, ExplosionBase: 40,
		ExplosionHeroDamage: 10);

	public static GameContent Content(bool chain = true) => new()
	{
		Rules = Rules(chain),
		Spells = new[] { Strike, Shove, Pierce, Rush, Leap }.ToDictionary(s => s.Id),
		Enemies = new Dictionary<string, EnemyDef>
		{
			// Huge HP unless a test is about kills, so numbers read plainly.
			["dummy"] = new("dummy", "Mannequin", 'M', 10_000, Behaviour.Inert, 0, 0, new HashSet<Quirk>()),
			["facer"] = new("facer", "Facer", 'F', 10_000, Behaviour.Inert, 0, 0, new HashSet<Quirk> { Quirk.FacesHero }),
			["weak"] = new("weak", "Weak", 'W', 10, Behaviour.Inert, 0, 0, new HashSet<Quirk>()),
			["brute"] = new("brute", "Brute", 'B', 10_000, Behaviour.Brute, 2, 10, new HashSet<Quirk>()),
			["lancer"] = new("lancer", "Lancer", 'L', 10_000, Behaviour.Lancer, 1, 8, new HashSet<Quirk>()),
			["shield"] = new("shield", "Shield", 'S', 10_000, Behaviour.Brute, 1, 10, new HashSet<Quirk> { Quirk.FrontGuard }),
			["keg"] = new("keg", "Keg", 'K', 10, Behaviour.Inert, 0, 0, new HashSet<Quirk> { Quirk.Explodes }),
			["target"] = new("target", "Target", 'T', 100, Behaviour.Inert, 0, 0, new HashSet<Quirk>()),
		},
		Heroes = [new HeroDef("hero", "Hero", 60, 6, 3, ["strike", "shove", "pierce", "rush", "leap"])],
		Tableaux = [],
	};

	/// <summary>A fight from a 7×7 layout; inert units face down unless they face the hero.</summary>
	public static Fight Make(bool chain = true, params string[] layout) =>
		Fight.Start(Content(chain), new TableauDef("test", layout));

	public static Fight Make(params string[] layout) => Make(true, layout);

	public const int StrikeSlot = 0, ShoveSlot = 1, PierceSlot = 2, RushSlot = 3, LeapSlot = 4;

	public static IReadOnlyList<FightEvent> CastAt(this Fight fight, int slot, int x, int y) => fight.Cast(slot, new Cell(x, y));

	public static List<Hit> Hits(this IEnumerable<FightEvent> events) => events.OfType<Hit>().ToList();

	public static Unit At(this Fight fight, int x, int y) => fight.UnitAt(new Cell(x, y))!;
}
