using Arena.Core.Grid;

namespace Arena.Core.Fights;

// The events of the build's own verbs (docs/design/pool.md); the board's are in Events.cs.

/// <summary>A rock burst (a burst spell): it is gone, and an explosion follows at its cell.</summary>
public sealed record RockBurst(Cell Cell) : FightEvent;
