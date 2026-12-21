using Godot;

namespace Arena.Game.View;

/// <summary>
/// Light, drawn additively over the stage: the chain adds a glow over
/// the arena. It shakes with the board.
/// </summary>
sealed partial class Glow : Node2D
{
	static readonly Texture2D Spot = new GradientTexture2D
	{
		Width = 64,
		Height = 64,
		Fill = GradientTexture2D.FillEnum.Radial,
		FillFrom = new Vector2(0.5f, 0.5f),
		FillTo = new Vector2(1, 0.5f),
		Gradient = new Gradient { Colors = [new Color(1, 1, 1, 1), new Color(1, 1, 1, 0)], Offsets = [0, 1] },
	};

	public FightScreen Screen { get; set; } = null!;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		var s = Screen;
		DrawSetTransform(s.ShakeNow + s.WorldShift);
		if (s.Heat > 0.02f)
		{
			var c = Ui.CellCentre(3, 3);
			DrawTextureRect(Spot, new Rect2(c.X - 210, c.Y - 210, 420, 420), false, new Color(1, 120 / 255f, 40 / 255f, 0.12f * s.Heat));
		}
	}
}
