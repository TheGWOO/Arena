using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>Something that happened in a fight, in order. The game plays these back; tests read them.</summary>
public abstract record FightEvent;

public sealed record HeroMoved(Cell From, Cell To, bool Leap = false) : FightEvent;

public sealed record SpellCast(int Slot, SpellDef Spell, Cell Target, Direction Direction) : FightEvent;

/// <summary>
/// One damage instance. <see cref="Mult"/> is the Mult it used; <see cref="Figures"/> the figures it formed;
/// <see cref="CastTotal"/> the running total of the action that caused it (a cast, or one enemy's strike).
/// </summary>
public sealed record Hit(
	int UnitId,
	Cell Cell,
	HitKind Kind,
	long Base,
	long Mult,
	long Damage,
	IReadOnlyList<Figure> Figures,
	bool Blocked,
	long HpLeft,
	long CastTotal) : FightEvent;

public sealed record UnitMoved(int UnitId, Cell From, Cell To, bool Pushed) : FightEvent;

/// <summary>A push stopped early at <see cref="Cell"/>, against <see cref="Against"/> (a wall, a rock or a unit).</summary>
public sealed record Impact(int UnitId, Cell Cell, Cell Against, int? OtherId, int CellsLost) : FightEvent;

public sealed record UnitDefeated(int UnitId, Cell Cell) : FightEvent;

public sealed record Exploded(int UnitId, Cell Cell) : FightEvent;

public sealed record UnitTurned(int UnitId, Direction Facing) : FightEvent;

/// <summary>An enemy strikes these cells; what it hits follows as separate events.</summary>
public sealed record EnemyStruck(int UnitId, IReadOnlyList<Cell> Cells, int Damage) : FightEvent;

public sealed record HeroHurt(int Amount, int HpLeft) : FightEvent;

public sealed record EnemyPhaseStarted : FightEvent;

public sealed record TurnStarted(int Turn) : FightEvent;

public sealed record FightEnded(FightStatus Status) : FightEvent;
