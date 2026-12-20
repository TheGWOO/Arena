using Godot;

namespace Arena.Game.View;

/// <summary>Ten segments of health; the bar turns from red to a hot red under a third.</summary>
sealed partial class HpBar : Control
{
	float ratio = 1;

	public float Ratio { get => ratio; set { if (Math.Abs(ratio - value) > 0.001f) { ratio = value; QueueRedraw(); } } }

	public override void _Draw()
	{
		const int segments = 10;
		var w = (Size.X - (segments - 1)) / segments;
		var full = (int)Math.Ceiling(segments * Math.Clamp(ratio, 0, 1));
		for (var i = 0; i < segments; i++)
		{
			var x = MathF.Round(i * (w + 1));
			var lit = i < full;
			Ui.R(this, x, 0, MathF.Round(w), Size.Y, lit ? new Color("c9433b") : Ui.Line);
			if (lit)
				Ui.R(this, x, 0, MathF.Round(w), 1, new Color("ff8a7a"));
		}
	}
}
