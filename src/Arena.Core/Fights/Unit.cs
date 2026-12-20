using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>An enemy or an object on the grid. Ids are unique within a fight.</summary>
public sealed class Unit(int id, EnemyDef def, Cell cell, Direction facing, int order, long hp)
{
	public int Id { get; } = id;
	public EnemyDef Def { get; } = def;
	public Cell Cell { get; internal set; } = cell;
	public Direction Facing { get; internal set; } = facing;
	public long Hp { get; internal set; } = hp;
	public long MaxHp { get; } = hp;

	/// <summary>Its place in the enemy phase, from 1; 0 for an object.</summary>
	public int Order { get; } = order;

	public bool IsObject => Def.IsObject;

	/// <summary>Enemy phases left before it explodes on its own (a bomb's fuse); 0 for none.</summary>
	public int Fuse { get; internal set; } = def.Fuse;

	internal Unit Clone() => new(Id, Def, Cell, Facing, Order, MaxHp) { Hp = Hp, Fuse = Fuse };
}

public enum FightStatus { Playing, Won, Lost }

/// <summary>The placement figures (docs/design/mechanics.md, « Hits, Base × Mult »).</summary>
public enum Figure
{
	/// <summary>The hero strikes from the unit's back half-plane (the core's only figure).</summary>
	Dos,

	/// <summary>A collision, once a modifier makes it a figure.</summary>
	Mur,
}

public enum HitKind { Spell, Impact, Explosion, Rune }
