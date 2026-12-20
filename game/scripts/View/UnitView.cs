using Arena.Core.Grid;
using Godot;

namespace Arena.Game.View;

/// <summary>How one figurine looks right now: where it stands (in cells, fractional while it moves) and its effects.</summary>
sealed class UnitView(int id, string kind, bool hero)
{
	public int Id { get; } = id;
	public string Kind { get; } = kind;
	public bool IsHero { get; } = hero;
	public bool Inert { get; set; }
	public int Order { get; set; }

	public Vector2 Pos { get; set; }

	/// <summary>A small offset in stage pixels: the lean before a strike, the bounce after an impact.</summary>
	public Vector2 Nudge { get; set; }

	public float Lift { get; set; }
	public Direction Facing { get; set; } = Direction.Down;
	public bool LookLeft { get; set; }
	public double FlashUntil { get; set; } = -1;
	public float Squash { get; set; }
	public float Wobble { get; set; }

	/// <summary>The burning dissolve, from 0 to 1.25 when gone.</summary>
	public float Dissolve { get; set; }

	public bool Dead { get; set; }
	public long Hp { get; set; }
	public long MaxHp { get; set; }
	public float HpShown { get; set; }
	public float Phase { get; } = (id * 0.37f) % 2;
	public int Seed { get; } = id * 131 + 7;

	public bool Gone => Dead && Dissolve >= 1.25f;
}
