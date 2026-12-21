using Godot;

namespace Arena.Game.View;

/// <summary>
/// The stage's light, now none: flat pixel art lights nothing (the owner, 2026-12-21). The braziers' fire and the
/// chain's heat speak through their flames, embers and the smoke's colour instead. Kept as the scene's node.
/// </summary>
sealed partial class Glow : Node2D
{
	public FightScreen Screen { get; set; } = null!;
}
