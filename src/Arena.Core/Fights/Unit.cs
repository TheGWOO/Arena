using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>
/// What an enemy will do in the next enemy phase, relative to where it stands: the steps it will try, then the
/// direction it strikes. Pushed, it keeps the same shape from its new cell.
/// </summary>
public sealed record Intent(IReadOnlyList<Direction> Steps, Direction Strike, int Damage);

/// <summary>An enemy on the grid. Ids are unique within a fight.</summary>
public sealed class Unit(int id, EnemyDef def, Cell cell, Direction facing, int order)
{
	public int Id { get; } = id;
	public EnemyDef Def { get; } = def;
	public Cell Cell { get; internal set; } = cell;
	public Direction Facing { get; internal set; } = facing;
	public long Hp { get; internal set; } = def.Hp;
	public long MaxHp => Def.Hp;

	/// <summary>Its place in the enemy phase, from 1; 0 for an inert unit.</summary>
	public int Order { get; } = order;

	public Intent? Intent { get; internal set; }

	internal Unit Clone() => new(Id, Def, Cell, Facing, Order) { Hp = Hp, Intent = Intent };
}

public enum FightStatus { Playing, Won, Lost }

/// <summary>The core's placement figures (docs/design/fight.md).</summary>
public enum Figure
{
	/// <summary>The hero strikes from the unit's back half-plane.</summary>
	Dos,

	/// <summary>A push stopped early by a wall, a rock or a unit.</summary>
	Mur,
}

public enum HitKind { Spell, Impact, Explosion, Crossfire }
