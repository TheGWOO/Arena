using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A stone shelf of the antechamber, where the offers stand between two fights (docs/design/graphic-grammar.md,
/// "Between fights: the antechamber"): a lit top, a dark front, a shadow under it, the lamp's light warmer towards the
/// screen's centre. Give it a width; it is <see cref="Height"/> tall, and a plate stands with its foot on its top edge.
/// Doors stand on one too, as their sill.
/// </summary>
[GlobalClass]
public sealed partial class Shelf : Control
{
	/// <summary>Its height in canvas pixels: 2 lit top, 4 front, 1 lip, 3 shadow.</summary>
	public const float Height = 10;

	static readonly Color Top = new("6a4a28"), TopLit = new("8f6431"), Front = new("3a2a1c"), Lip = new("241a12"),
		Shadow = new(0, 0, 0, 0.35f);

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(CustomMinimumSize.X, Height);
	}

	public override void _Draw()
	{
		var w = Size.X;
		DrawRect(new Rect2(2, 7, w - 4, 3), Shadow);
		DrawRect(new Rect2(0, 2, w, 4), Front);
		DrawRect(new Rect2(0, 6, w, 1), Lip);
		// The top, lit by the lamp: warmer where it is nearest the screen's centre, in 4-pixel steps.
		var centre = GetViewportRect().Size.X / 2 - GlobalPosition.X;
		for (var x = 0f; x < w; x += 4)
		{
			var k = Mathf.Clamp(1 - Mathf.Abs(x + 2 - centre) / 150, 0, 1);
			DrawRect(new Rect2(x, 0, Mathf.Min(4, w - x), 2), Top.Lerp(TopLit, Mathf.Round(k * 3) / 3));
		}
		DrawRect(new Rect2(0, 0, 1, 7), Lip);
		DrawRect(new Rect2(w - 1, 0, 1, 7), Lip);
	}
}
