namespace Arena.Core.Content;

/// <summary>The game's basic numbers (prototype defaults, in <c>game/content/rules.json</c>; docs/design/mechanics.md).</summary>
public sealed record Rules(
	int GridSize,
	int FigureMult,
	int CollisionBase,
	int ExplosionBase,
	int ExplosionHeroDamage,
	int HealAfterFight,
	int MaxSpells,
	int MaxRelics,
	int Par,
	int FuryDamage,
	int ChainMult,
	int BlazeMult,
	int GoodTurn,
	int BigTurn,
	int HugeTurn,
	int RecordGain,
	int BleedAp,
	int FarDistance,
	int MissingHpStep,
	int PreyMult);

/// <summary>What a unit does in the enemy phase.</summary>
public enum Attack
{
	/// <summary>Nothing: an object.</summary>
	None,

	/// <summary>Moves next to the hero, then strikes.</summary>
	Melee,

	/// <summary>Moves to a cell in range with line of sight, then strikes.</summary>
	Ranged,
}

public enum Quirk
{
	/// <summary>Spell hits from its front deal nothing.</summary>
	FrontGuard,

	/// <summary>Explodes when it dies, hurting its eight neighbours.</summary>
	Explodes,
}

public sealed record EnemyDef(
	string Id,
	string Name,
	char Glyph,
	long Hp,
	bool IsObject,
	Attack Attack,
	int Steps,
	int Damage,
	int RangeMin,
	int RangeMax,
	IReadOnlySet<Quirk> Quirks,
	string Text,
	int Fuse = 0)
{
	public bool Has(Quirk quirk) => Quirks.Contains(quirk);
}

/// <summary>
/// One fight's board: one string per row. <c>.</c> floor, <c>#</c> rock, <c>H</c> the hero, any enemy's glyph.
/// Enemies' HP is scaled by <see cref="HpPercent"/>; <see cref="Reward"/> is what winning it offers (none for the
/// last fight); <see cref="Par"/> overrides the rules' par if above 0.
/// </summary>
public sealed record TableauDef(string Id, IReadOnlyList<string> Layout, int HpPercent = 100, bool Boss = false, Reward Reward = Reward.None, int Par = 0);
