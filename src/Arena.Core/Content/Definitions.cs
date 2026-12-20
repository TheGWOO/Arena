namespace Arena.Core.Content;

/// <summary>The fight's basic numbers (prototype defaults, in <c>game/content/rules.json</c>; docs/design/fight.md).</summary>
public sealed record Rules(
	int GridSize,
	int ImpactBasePerCell,
	bool ChainMult,
	int FigureMult,
	int CrossfirePercent,
	int ExplosionBase,
	int ExplosionHeroDamage);

/// <summary>How a spell picks its cells.</summary>
public enum SpellPattern
{
	/// <summary>An adjacent unit.</summary>
	Melee,

	/// <summary>Every unit in a line of <see cref="SpellDef.Range"/> cells, stopped by rocks.</summary>
	Line,

	/// <summary>The hero dashes up to <see cref="SpellDef.Range"/> cells and hits the unit in front.</summary>
	Charge,

	/// <summary>The hero lands exactly <see cref="SpellDef.Range"/> cells away, over anything.</summary>
	Leap,
}

public sealed record SpellDef(string Id, string Name, int Cost, SpellPattern Pattern, int Range, int Base, int Push);

/// <summary>How an enemy plans its intent.</summary>
public enum Behaviour
{
	/// <summary>No intent.</summary>
	Inert,

	/// <summary>Steps toward the hero, then strikes the adjacent cell toward them.</summary>
	Brute,

	/// <summary>Steps to align with the hero, then strikes its whole line, through units.</summary>
	Lancer,
}

public enum Quirk
{
	/// <summary>Spell hits from its front deal nothing.</summary>
	FrontGuard,

	/// <summary>Explodes when it dies, hurting its eight neighbours.</summary>
	Explodes,

	/// <summary>Turns to face the hero after each enemy phase.</summary>
	FacesHero,
}

public sealed record EnemyDef(
	string Id,
	string Name,
	char Glyph,
	long Hp,
	Behaviour Behaviour,
	int Steps,
	int Damage,
	IReadOnlySet<Quirk> Quirks)
{
	public bool Has(Quirk quirk) => Quirks.Contains(quirk);
}

public sealed record HeroDef(string Id, string Name, int Hp, int ActionPoints, int MovementPoints, IReadOnlyList<string> Bar);

/// <summary>
/// An authored fight: one string per row. <c>.</c> floor, <c>#</c> rock, <c>H</c> the hero, any enemy's glyph.
/// </summary>
public sealed record TableauDef(string Id, IReadOnlyList<string> Layout);
