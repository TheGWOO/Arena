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
			if (ratio == value)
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
		// Draw the whole gauge in one sheared frame. Its marks, current HP and afterimage
		// then have exactly the same slope, including at the first and last point.
		const float h = 8, lean = 4;
		var w = Size.X - lean;
		DrawSetTransformMatrix(new Transform2D(Vector2.Right, new Vector2(-lean / h, 1),
			new Vector2(lean, (Size.Y - h) / 2)));
		Ui.R(this, 0, 0, w, h, new Color("3a1c20"));
		float Extent(float hp) => hp > 0 ? Math.Max(1f, w * hp) : 0;
		var lit = Extent(ratio);
		var trail = Extent(ghost);
		var fresh = Time.GetTicksMsec() - flashAt < 160;
		Ui.R(this, lit, 0, trail - lit, h, fresh ? Ui.White : new Color("ffd56b"));
		Ui.R(this, 0, 0, lit, h, Hud.Hot);
		Ui.R(this, 0, 0, lit, 1, new Color("ff9766"));
		for (var i = 1; i < 5; i++)
		{
			var x = w * i / 5;
			DrawLine(new Vector2(x, 0), new Vector2(x, h), Hud.Ink, 1, true);
		}
	}
}
