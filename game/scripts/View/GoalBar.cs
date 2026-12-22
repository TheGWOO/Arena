using Godot;

namespace Arena.Game.View;

/// <summary>
/// The fight's goal, the one fixed home of the numbers (B2, docs/design/graphic-grammar.md): the enemies' remaining HP
/// as one bar over the board. A hit flashes the part it took off in white before the bar settles.
/// </summary>
sealed partial class GoalBar : Control
{
	float ratio = 1, ghost = 1;
	double flashAt = -1e9;

	/// <summary>The share of the enemies' HP left.</summary>
	public float Ratio
	{
		get => ratio;
		set
		{
			value = Math.Clamp(value, 0, 1);
			if (Math.Abs(ratio - value) < 0.0005f)
				return;
			if (value < ratio)
				flashAt = Time.GetTicksMsec();
			ratio = value;
			QueueRedraw();
		}
	}

	public override void _Process(double delta)
	{
		var target = ratio;
		var age = Time.GetTicksMsec() - flashAt;
		if (age > 220 && ghost > target)
			ghost = Math.Max(target, ghost - (float)delta * 0.8f);
		if (ghost < target)
			ghost = target;
		QueueRedraw();
	}

	public override void _Draw()
	{
		var w = Size.X;
		var h = 8f;
		DrawSetTransform(new Vector2(0, (Size.Y - h) / 2));
		Ui.R(this, 0, 0, w, h, new Color("3a1c20"));
		var lit = MathF.Round(w * ratio);
		var trail = MathF.Round(w * ghost);
		var fresh = Time.GetTicksMsec() - flashAt < 160;
		Ui.R(this, lit, 0, trail - lit, h, fresh ? Ui.White : new Color("ffd56b"));
		Ui.R(this, 0, 0, lit, h, Hud.Hot);
		Ui.R(this, 0, 0, lit, 1, new Color("ff9766"));
		// Thin slanted cuts across a continuous fill. Even the last point stays visible.
		for (var i = 1; i < 5; i++)
		{
			var x = MathF.Round(w * i / 5);
			DrawLine(new Vector2(x + 2, 0), new Vector2(x - 2, h), Hud.Ink, 1.5f, true);
		}
	}
}
