using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>
/// A single request for the current position. Checking it never spends anything. Even an undo or a new fight
/// with the same positions and unit numbers invalidates the request. A spell can never turn into a walk.
/// </summary>
public sealed class FightIntent
{
	readonly Fight origin;
	readonly int version;
	readonly int? occupant;

	FightIntent(Fight fight, int? slot, Cell target)
	{
		origin = fight;
		version = fight.Version;
		occupant = fight.UnitAt(target)?.Id;
		Slot = slot;
		Target = target;
	}

	public int? Slot { get; }
	public Cell Target { get; }

	public static FightIntent? TryCreate(Fight fight, int? slot, Cell target)
	{
		var intent = new FightIntent(fight, slot, target);
		return intent.CanPlay(fight) ? intent : null;
	}

	public bool CanPlay(Fight fight) =>
		fight == origin && fight.Version == version && fight.Status == FightStatus.Playing
		&& fight.UnitAt(Target)?.Id == occupant
		&& (Slot is { } slot ? fight.CanCastAt(slot, Target) : fight.ReachableCells().ContainsKey(Target));
}
