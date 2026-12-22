using Arena.Core.Grid;

namespace Arena.Game.View;

/// <summary>
/// How one figurine is shown right now, as the mock-up's units: its cell position (fractional while it moves), a
/// nudge in screen pixels, and the state of its little shaders. The core's <c>Unit</c> stays the truth.
/// </summary>
sealed class UnitView(int id, string kind, bool hero)
{
	public int Id { get; } = id;
	public string Kind { get; } = kind;
	public bool IsHero { get; } = hero;
	public bool Inert { get; init; }
	public int Order { get; init; }
	public string Name { get; init; } = "";

	/// <summary>The cell it stands on, fractional while it moves.</summary>
	public float X { get; set; }
	public float Y { get; set; }
	public Cell Tile => new((int)MathF.Round(X), (int)MathF.Round(Y));

	/// <summary>A nudge in screen pixels (lean, bounce, hop).</summary>
	public float Ox { get; set; }
	public float Oy { get; set; }

	public float Lift { get; set; }

	/// <summary>How high the tile under it is lifted (stage pixels), at a victory's breath: it rides it.</summary>
	public float Ride { get; set; }
	public float Sq { get; set; }
	public float Wob { get; set; }
	public float Dis { get; set; }
	public double FlashUntil { get; set; } = -1;

	/// <summary>Until when it holds its lunge pose (a strike's or a cast's anticipation), in the fight's ms.</summary>
	public double LungeUntil { get; set; } = -1;

	/// <summary>When its HP plate was last struck (the fight's ms), for the plate's jump.</summary>
	public double PlateAt { get; set; } = double.NegativeInfinity;
	public bool Dead { get; set; }

	/// <summary>It fell into a hole: it sank and faded there, so its defeat adds no second fade.</summary>
	public bool Fell { get; set; }

	/// <summary>The build's states, as shown: the prey's mark, the shackle of a slowed unit.</summary>
	public bool Prey { get; set; }
	public bool Slowed { get; set; }
	public Direction Face { get; set; } = Direction.Down;
	public bool GuardReady { get; set; }
	public bool HasGuard { get; init; }
	public bool LookLeft => Face == Direction.Left;
	public float Hpd { get; set; }
	public long Max { get; set; }
	public float Phase { get; } = Random.Shared.NextSingle() * 2;
	public int Seed { get; } = Random.Shared.Next(1000);

	public bool Gone => Dis >= 1.25f;

	public void Put(Cell cell)
	{
		X = cell.X;
		Y = cell.Y;
	}
}
