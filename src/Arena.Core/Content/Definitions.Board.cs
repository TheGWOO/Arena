using Arena.Core.Grid;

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
	int UnmarkedRicochetPercent,
	int MissingHpStep,
	int PreyMult,
	int ProtectionPercent,
	bool SharedRicochet = false);

/// <summary>What a unit does in the enemy phase.</summary>
public enum Attack
{
	/// <summary>Nothing: an object.</summary>
	None,

	/// <summary>Moves next to the hero, then strikes.</summary>
	Melee,

	/// <summary>Moves to a cell in range with line of sight, then strikes.</summary>
	Ranged,

	/// <summary>Aligned with the hero and a clear line: runs straight next to the hero and strikes; else walks into line.</summary>
	Charge,
}

public enum Quirk
{
	/// <summary>Reduces the first spell hit in the lane straight ahead each turn.</summary>
	FrontGuard,

	/// <summary>Explodes when it dies, hurting its eight neighbours.</summary>
	Explodes,

	/// <summary>Walks over holes and may stop on one; never falls.</summary>
	Flies,

	/// <summary>Never falls: a hole stops its push like a wall.</summary>
	Heavy,

	/// <summary>Reduces Base until a collision, explosion or back hit opens it for this turn.</summary>
	Carapace,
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
	int Fuse = 0,
	int AllySteps = 0,
	int AllyRange = 0)
{
	public bool Has(Quirk quirk) => Quirks.Contains(quirk);
}

/// <summary>
/// One fight's board: one string per row. <c>.</c> floor, <c>#</c> rock, <c>_</c> hole, <c>X</c> crate, <c>H</c> the
/// hero, two <c>@</c> ends of a passage, any enemy's glyph. Enemies' HP is scaled by <see cref="HpPercent"/>; <see cref="Reward"/> is what winning it
/// offers (none for the last fight); <see cref="Par"/> overrides the rules' par if above 0; <see cref="Crumble"/> makes
/// the board's edge collapse each turn (a boss's sentence, docs/design/board.md).
/// </summary>
public sealed record TableauDef(string Id, IReadOnlyList<string> Layout, int HpPercent = 100, bool Boss = false, Reward Reward = Reward.None, int Par = 0, bool Crumble = false)
{
	/// <summary>A boss gives rare loot unless the room specifies another reward.</summary>
	public Reward LootKind => Boss && Reward == Reward.None ? Reward.Rare : Reward;

	public Challenge Challenge { get; init; }
	public (Cell A, Cell B)? Passage { get; init; }
	public string? PassageSpell { get; init; }
}

public enum Challenge { None, Pair, Back, Impact }
