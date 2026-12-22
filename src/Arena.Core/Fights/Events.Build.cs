using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

// The events of the build's own verbs (docs/design/pool.md); the board's are in Events.cs.

/// <summary>A rock or crate burst. The obstacle is gone and its explosion follows.</summary>
public sealed record RockBurst(Cell Cell) : FightEvent
{
	public string? RelicId { get; init; }
}

/// <summary>A shot from the prey's impact cell, with its neighbour fixed before the original hit.</summary>
public sealed record Ricochet(Cell From, Cell To, bool Missed) : FightEvent;

/// <summary>A spell left a state on a unit: it became the prey, or it is slowed.</summary>
public sealed record StatusApplied(int UnitId, SpellStatus Status) : FightEvent
{
	public string? RelicId { get; init; }
	public Cell? PassedFrom { get; init; }
}

/// <summary>A delayed spell was cast: its cells wait for the start of the hero's next turn.</summary>
public sealed record DelayedPlaced(IReadOnlyList<Cell> Cells, SpellDef Spell) : FightEvent;

/// <summary>A delayed spell lands, at the start of the hero's turn; its hits follow.</summary>
public sealed record DelayedLanded(IReadOnlyList<Cell> Cells, SpellDef Spell) : FightEvent;

/// <summary>What the last turn handed this one: the starting Mult (above 1) and the AP carried over.</summary>
public sealed record Carried(long Mult, int Ap) : FightEvent
{
	public IReadOnlyList<string> MultSources { get; init; } = [];
	public IReadOnlyList<string> ApSources { get; init; } = [];
}

/// <summary>A growing relic grew during the fight: it has now grown <paramref name="Stacks"/> times in the run.</summary>
public sealed record Grew(string RelicId, int Stacks) : FightEvent;
