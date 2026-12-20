using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Rounds;

/// <summary>A target on the grid. Ids are unique within a round and never reused.</summary>
public sealed class Target(int id, TargetDef def, Cell cell, Direction facing)
{
	public int Id { get; } = id;
	public TargetDef Def { get; } = def;
	public Cell Cell { get; internal set; } = cell;
	public Direction Facing { get; internal set; } = facing;
	public int Hp { get; internal set; } = def.Hp;

	internal Target Clone() => new(Id, Def, Cell, Facing) { Hp = Hp };
}

/// <summary>A spell in the deck, the hand or the discard. Two copies of a spell are two cards.</summary>
public sealed record Card(int Id, SpellDef Spell);

/// <summary>What a target will do at the end of the turn, from the current state.</summary>
public enum Intention { None, Turn, Step, Strike }

public enum RoundStatus { Playing, Won, Lost }

public enum LossReason { None, Threshold, Hearts }

public sealed record TargetPlacement(string Kind, Cell Cell, Direction Facing);

/// <summary>A fixed layout and deck order, for tests and replays; without it the seed decides both.</summary>
public sealed record RoundSetup(
	Cell Hero,
	IReadOnlyList<Cell> Obstacles,
	IReadOnlyList<TargetPlacement> Targets,
	IReadOnlyList<string>? DeckOrder = null);
