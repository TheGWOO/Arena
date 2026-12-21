using Godot;

namespace Arena.Game.View;

/// <summary>
/// Light, drawn additively over the stage: the braziers throw warm, flickering pools in hard rings, and the chain adds a glow over
/// the arena. It shakes with the board.
/// </summary>
sealed partial class Glow : Node2D
{
	static readonly Texture2D Spot = new GradientTexture2D
	{
		// flat pixel art: the pool in three hard rings, not a smooth falloff, a texel a stage pixel
		Width = 58,
		Height = 58,
		Fill = GradientTexture2D.FillEnum.Radial,
		FillFrom = new Vector2(0.5f, 0.5f),
		FillTo = new Vector2(1, 0.5f),
		Gradient = new Gradient
		{
			Colors = [new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0.3f), new Color(1, 1, 1, 0)],
			Offsets = [0, 0.3f, 0.6f, 0.9f],
			InterpolationMode = Gradient.InterpolationModeEnum.Constant,
		},
	};

	public FightScreen Screen { get; set; } = null!;

	public override void _Ready() => TextureFilter = TextureFilterEnum.Nearest;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		var s = Screen;
		DrawSetTransform(s.ShakeNow + s.WorldShift);
		var i = 0;
		foreach (var (x, y) in Stage.BrazierSpots)
		{
			var f = Stage.Flick(i++, s.Clock.Now);
			var px = (x + 2.5f) * Ui.PX;
			var py = y * Ui.PX;
			var r = 115 * (0.92f + 0.08f * f);
			var a = 0.08f + 0.05f * f + s.Heat * 0.06f;
			DrawTextureRect(Spot, new Rect2(px - r, py - r, 2 * r, 2 * r), false, new Color(1, 150 / 255f, 70 / 255f, a));
		}
		if (s.Heat > 0.02f)
		{
			var c = Ui.CellCentre(3, 3);
			DrawTextureRect(Spot, new Rect2(c.X - 210, c.Y - 210, 420, 420), false, new Color(1, 120 / 255f, 40 / 255f, 0.12f * s.Heat));
		}
	}
}
