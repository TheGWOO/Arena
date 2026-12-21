using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// An enemy's health in the queue, as the hero's: a flat red slab on its dark trough, cut in ten so the tenths still
/// count at a glance.
/// </summary>
sealed partial class HpBar : Control
{
	const int Segments = 10;
	static readonly Color Trough = new("3e2731"), Red = new("e43b44");

	float ratio = 1;

	public float Ratio { get => ratio; set { if (Math.Abs(ratio - value) > 0.001f) { ratio = value; QueueRedraw(); } } }

	public override void _Draw()
	{
		var w = MathF.Round(Size.X);
		var h = MathF.Round(Size.Y);
		if (w < 4 || h < 1)
			return;
		Ui.R(this, 0, 0, w, h, Trough);
		var full = (int)Math.Ceiling(Segments * Math.Clamp(ratio, 0, 1));
		var lit = MathF.Round(w * full / Segments);
		if (lit >= 1)
			Ui.R(this, 0, 0, lit, h, Red);
		for (var i = 1; i < Segments; i++)
		{
			var x = MathF.Round(w * i / Segments);
			if (x < lit)
				Ui.R(this, x, 0, 1, h, Trough);
		}
	}
}
