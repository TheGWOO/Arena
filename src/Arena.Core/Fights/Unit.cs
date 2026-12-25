using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>An enemy or an object on the grid. Ids are unique within a fight.</summary>
public sealed class Unit(int id, EnemyDef def, Cell cell, Direction facing, int order, long hp)
{
	public int Id { get; } = id;
	public EnemyDef Def { get; } = def;
	public Cell Cell { get; internal set; } = cell;
	/// <summary>Original blast reach, even after several displacements on this turn.</summary>
	internal Cell TurnStartCell { get; set; } = cell;
	public Direction Facing { get; internal set; } = facing;
	public long Hp { get; internal set; } = hp;
	public long MaxHp { get; } = hp;

	/// <summary>Its place in the enemy phase, from 1; 0 for an object.</summary>
	public int Order { get; } = order;

	public bool IsObject => Def.IsObject;

	/// <summary>Enemy phases left before it explodes on its own (a bomb's fuse); 0 for none.</summary>
	public int Fuse { get; internal set; } = def.Fuse;

	/// <summary>The damage it deals, before the fury: its own, grown by the stage's scale.</summary>
	public int Damage { get; init; } = def.Damage;

	/// <summary>The titan mark it wears: the stage it was grown for, 0 for none (display only).</summary>
	public int Stage { get; init; }

	/// <summary>The hero's prey: one unit at a time (set by the spells, docs/design/pool.md).</summary>
	public bool Prey { get; internal set; }

	/// <summary>Takes no step in its next enemy phase (it still strikes if it can), then the state wears off.</summary>
	public bool Slowed { get; internal set; }

	/// <summary>The back starts beyond the rear edge. The guarded front is one lane wide.</summary>
	public AttackSide SideFrom(Cell origin)
	{
		var delta = origin - Cell;
		var face = Facing.Offset();
		if (delta.X * face.X + delta.Y * face.Y < 0)
			return AttackSide.Back;
		return Cell.LineTo(origin) == Facing ? AttackSide.Front : AttackSide.Flank;
	}

	public bool GuardReady { get; internal set; } = def.Has(Quirk.FrontGuard);

	/// <summary>A carapace opened by a collision, an explosion or a back hit until the next hero turn.</summary>
	public bool Open { get; internal set; }

	internal Unit Clone() => new(Id, Def, Cell, Facing, Order, MaxHp)
	{
		TurnStartCell = TurnStartCell,
		Hp = Hp, Fuse = Fuse, Damage = Damage, Stage = Stage, Prey = Prey, Slowed = Slowed, Open = Open, GuardReady = GuardReady,
	};
}

public enum FightStatus { Playing, Won, Lost }
public enum AttackSide { Front, Flank, Back }
public enum Protection { None, Guard, Shell }

/// <summary>What raises the turn's Mult (docs/design/mechanics.md §3): the three figures, and modifiers.</summary>
public enum Figure
{
	/// <summary>The hero strikes from the unit's back half-plane.</summary>
	Dos,

	/// <summary>A push or pull stopped early.</summary>
	Collision,

	/// <summary>A bomb, a barrel or a powder-carrier explodes.</summary>
	Explosion,

	/// <summary>A modifier's trigger (not a figure on a hit).</summary>
	Modifier,

	/// <summary>An enemy pushed or pulled into a hole.</summary>
	Fall,
}

/// <summary>What dealt a hit; a fall's is the unit's remaining HP, never multiplied.</summary>
public enum HitKind { Spell, Impact, Explosion, Rune, Fall }
