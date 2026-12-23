using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>Something that happened in a fight, in order. The game plays these back; tests read them.</summary>
public abstract record FightEvent;

/// <summary>The hero walked, or was teleported (<see cref="Leap"/>).</summary>
public sealed record HeroMoved(Cell From, Cell To, bool Leap = false) : FightEvent
{
	/// <summary>Part of a melee strike. Costs no MP and does not trigger teleport effects.</summary>
	public bool Crossing { get; init; }
}

public sealed record SpellCast(int Slot, SpellDef Spell, Cell Target, Direction Direction) : FightEvent;

/// <summary>One straight throw through a pair of rings. Distance excludes the jump.</summary>
public sealed record RingShot(Cell Entry, Cell Exit, Cell Target, int Distance) : FightEvent;

/// <summary>One step of the local hit calculation. Prey is a rule, the other sources are held relics.</summary>
public enum HitBonus { Base, Mult, Times, Prey }

/// <summary>The actual operand and running Base or Mult, including the stacks held when this step ran.</summary>
public readonly record struct Contribution(string? RelicId, HitBonus Bonus, long Amount, long Result, int Stacks);

/// <summary>
/// One damage instance. <see cref="Mult"/> is the Mult it used; <see cref="Figures"/> the figures it formed;
/// <see cref="Total"/> the running total against enemies: the turn's, in the hero's turn
/// (<see cref="HeroTurn"/>), else the enemy phase's. A hit on an object leaves this total unchanged.
/// </summary>
public sealed record Hit(
	int UnitId,
	Cell Cell,
	HitKind Kind,
	long Base,
	long Mult,
	long Damage,
	IReadOnlyList<Figure> Figures,
	Protection Protection,
	long HpLeft,
	long Total,
	bool HeroTurn) : FightEvent
{
	/// <summary>The prey bonus applies to this hit alone.</summary>
	public bool Prey { get; init; }

	/// <summary>Effective side at impact, for the preview. A rebound can start away from the hero.</summary>
	internal AttackSide? Side { get; init; }

	/// <summary>True only for the first hit that opened this shell this turn.</summary>
	public bool OpenedShell { get; init; }

	/// <summary>Applied in order, before protection. A single blast shares its calculation across victims.</summary>
	public IReadOnlyList<Contribution> Contributions { get; init; } = [];
}

/// <summary>A figure (or a modifier, <see cref="Figure.Modifier"/>) raised the running Mult by <see cref="By"/>, to <see cref="Mult"/>.</summary>
public sealed record MultRaised(long Mult, long By, Figure Source) : FightEvent
{
	public string? RelicId { get; init; }
}

/// <summary>The hero's turn is over: its total and the Mult it reached (after the fuses' explosions).</summary>
public sealed record TurnEnded(long Total, long Mult) : FightEvent;

/// <summary>A unit moved: walking, pushed or pulled (<see cref="Pushed"/>), or swapped (<see cref="Swapped"/>).</summary>
public sealed record UnitMoved(int UnitId, Cell From, Cell To, bool Pushed, bool Swapped = false) : FightEvent
{
	public IReadOnlyList<string> PushSources { get; init; } = [];
}

/// <summary>A push or pull stopped early at <see cref="Cell"/>, against <see cref="Against"/> (a wall, a rock or a unit).</summary>
public sealed record Impact(int UnitId, Cell Cell, Cell Against, int? OtherId, int CellsLost) : FightEvent
{
	/// <summary>A push stopped immediately, with no preceding movement.</summary>
	public IReadOnlyList<string> PushSources { get; init; } = [];
}

public sealed record UnitDefeated(int UnitId, Cell Cell) : FightEvent;

public record Exploded(int UnitId, Cell Cell) : FightEvent;

/// <summary>A marked enemy supplied a blast through a relic instead of its own powder.</summary>
public sealed record PreyExploded(int UnitId, Cell Cell, string RelicId) : Exploded(UnitId, Cell);

public sealed record UnitTurned(int UnitId, Direction Facing) : FightEvent
{
	public string? RelicId { get; init; }
}

/// <summary>What can appear on a cell.</summary>
public enum Placement { Rock, Bomb, Rune }

/// <summary>Something new on a cell: a rock, a bomb (<see cref="UnitId"/>) or a rune.</summary>
public sealed record Placed(Cell Cell, Placement What, int? UnitId = null) : FightEvent
{
	public string? RelicId { get; init; }
}

public sealed record RuneTriggered(Cell Cell) : FightEvent
{
	public string? RelicId { get; init; }
}

public sealed record BlastBlocked(Cell Cell, int Amount, string RelicId) : FightEvent;

/// <summary>What a cell of the board is made of (docs/design/board.md).</summary>
public enum Terrain { Floor, Rock, Hole, Crate }

/// <summary>A unit pushed, pulled, charging or standing on a collapsing cell fell into the hole at <see cref="Cell"/>.</summary>
public sealed record UnitFell(int UnitId, Cell Cell) : FightEvent;

/// <summary>A cell changed: a crate broke into floor, a cracked cell collapsed into a hole.</summary>
public sealed record CellChanged(Cell Cell, Terrain Now) : FightEvent;

/// <summary>These cells cracked: they collapse when the hero's next turn starts.</summary>
public sealed record Cracked(IReadOnlyList<Cell> Cells) : FightEvent;

/// <summary>What the hero can gain from a rule.</summary>
public enum HeroStat { Ap, Mp, Hp }

/// <summary>The hero gained AP, MP or HP from a rule.</summary>
public sealed record Gained(HeroStat Stat, int Amount) : FightEvent
{
	public string? RelicId { get; init; }
	public int Balance { get; init; }
}

/// <summary>The hero paid HP for a spell.</summary>
public sealed record HeroPaid(int Amount, int HpLeft) : FightEvent;

/// <summary>An enemy strikes the hero; the hurt follows.</summary>
public sealed record EnemyStruck(int UnitId, IReadOnlyList<Cell> Cells, int Damage) : FightEvent;

public sealed record HeroHurt(int Amount, int HpLeft) : FightEvent;

public sealed record EnemyPhaseStarted : FightEvent;

public sealed record TurnStarted(int Turn) : FightEvent;

public sealed record FightEnded(FightStatus Status) : FightEvent;
