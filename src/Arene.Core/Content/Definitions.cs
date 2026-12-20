namespace Arene.Core.Content;

/// <summary>The round's basic numbers (prototype defaults, tuned in <c>game/content/rules.json</c>).</summary>
public sealed record Rules(
	int GridSize,
	int ActionPoints,
	int MovementPoints,
	int HandSize,
	int TurnsPerRound,
	int Hearts,
	int ImpactBasePerCell);

/// <summary>How a spell picks its cells (docs/design/arena-round.md, « The first prototype's content »).</summary>
public enum SpellPattern { Melee, Line, Charge, Leap }

public enum EffectKind { Push, TurnAway }

/// <summary>An effect applied to each target a spell hits, after its damage. <see cref="Distance"/> is for pushes.</summary>
public sealed record Effect(EffectKind Kind, int Distance = 0);

public sealed record SpellDef(
	string Id,
	string Name,
	int Cost,
	SpellPattern Pattern,
	int Range,
	int Base,
	IReadOnlyList<Effect> Effects);

/// <summary>What a target does at the end of each turn.</summary>
public enum Behaviour
{
	/// <summary>Never moves; turns to face the hero.</summary>
	TurnToHero,

	/// <summary>Strikes the hero for one heart if adjacent, else steps toward them; then faces them.</summary>
	Brute,
}

public sealed record TargetDef(string Id, string Name, int Hp, Behaviour Behaviour);

public sealed record ClassDef(string Id, string Name, IReadOnlyList<string> Deck);

/// <summary>A round: its threshold, how many obstacles, and the kinds of targets it starts with.</summary>
public sealed record RoundDef(string Id, int Threshold, int Obstacles, IReadOnlyList<string> Targets);
