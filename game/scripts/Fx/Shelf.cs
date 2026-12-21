using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A stone shelf of the antechamber, where the offers stand between two fights (docs/design/graphic-grammar.md,
/// "Between fights: the antechamber"), flat: a top, a darker front, an outline a shade darker still, a hard
/// shadow under it. Give it a width; it is <see cref="Height"/> tall, and a plate stands with its foot on its top edge.
/// Doors stand on one too, as their sill.
/// </summary>
[GlobalClass]
public sealed partial class Shelf : Control
{
	/// <summary>Its height in canvas pixels: 2 top, 4 front, 1 lip, 3 shadow.</summary>
	public const float Height = 10;

	static readonly Color Top = new("733e39"), Front = new("3e2731"), Lip = new("2a1a22"),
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
		DrawRect(new Rect2(0, 0, w, 2), Top);
		DrawRect(new Rect2(0, 0, 1, 7), Lip);
		DrawRect(new Rect2(w - 1, 0, 1, 7), Lip);
	}
}
