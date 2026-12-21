using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The antechamber's lamp, hanging at the top centre between two fights: a chain, a brass cage, a flame that
/// flickers a little. Its light on the smoke is the backdrop's (<see cref="Backdrop.Lamp"/>). Slide it in and out with
/// <see cref="Kit.SlideIn"/> / <see cref="Kit.SlideOut"/> (from above). Real time; <see cref="Size"/> is 14×18.
/// </summary>
[GlobalClass]
public sealed partial class Lamp : Control
{
	static readonly Color Chain = new("3a2a1c"), Brass = new("6a4a28"), BrassLit = new("8f6431"), Dark = new("241a12"),
		Flame = new("ffb81c"), Core = new("fff1c4");

	double next;
	float flicker = 1;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(14, 18);
		Size = CustomMinimumSize;
	}

	public override void _Process(double delta)
	{
		next -= delta;
		if (next > 0)
			return;
		// A flame's small jumps, a few times a second, never a steady pulse.
		next = GD.RandRange(0.12, 0.45);
		flicker = (float)GD.RandRange(0.8, 1.0);
		QueueRedraw();
	}

	public override void _Draw()
	{
		// A short chain, so the lamp clears the shop's top row (its plates start at y 24).
		DrawRect(new Rect2(6, 0, 2, 4), Chain);
		DrawRect(new Rect2(3, 4, 8, 2), BrassLit);
		DrawRect(new Rect2(2, 6, 10, 8), Brass);
		DrawRect(new Rect2(2, 6, 1, 8), Dark);
		DrawRect(new Rect2(11, 6, 1, 8), Dark);
		DrawRect(new Rect2(4, 7, 6, 6), Dark);
		DrawRect(new Rect2(5, 9, 4, 4), Flame * new Color(flicker, flicker, flicker));
		DrawRect(new Rect2(6, 10 + (flicker < 0.88f ? 1 : 0), 2, 2), Core);
		DrawRect(new Rect2(3, 14, 8, 2), BrassLit);
		DrawRect(new Rect2(5, 16, 4, 2), Flame * new Color(1, 1, 1, 0.5f * flicker));
	}
}
