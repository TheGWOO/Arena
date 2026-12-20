using Godot;

namespace Arena.Game.View;

/// <summary>What flies over the figurines on the stage: dust, stone chips, the explosion's ring, and embers.</summary>
sealed partial class StageFx : Node2D
{
	public FightScreen Screen { get; set; } = null!;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		Particles();
		Embers();
	}

	void R(float x, float y, float w, float h, Color c) => Ui.R(this, x, y, w, h, c);

	/// <summary>Particles live on the canvas (640×360); they are drawn here on the stage's pixels.</summary>
	void Particles()
	{
		var now = Screen.Clock.Now;
		foreach (var p in Screen.Fx.Parts)
		{
			var age = (float)(now - p.T0);
			if (age < 0 || age > p.Life)
				continue;
			var k = age / (float)p.Life;
			if (p.Type == "ring")
			{
				var r = MathF.Round(3 + 32 * (1 - MathF.Pow(1 - k, 3)));
				for (var i = 0; i < 28; i++)
				{
					var a = i / 28f * Mathf.Tau;
					R(MathF.Round(p.X / Ui.PX + MathF.Cos(a) * r), MathF.Round(p.Y / Ui.PX + MathF.Sin(a) * r), 1, 1, p.Col);
				}
				continue;
			}
			var x = (p.X + p.Vx * age) / Ui.PX;
			var y = (p.Y + p.Vy * age + 0.5f * p.G * age * age) / Ui.PX;
			var col = p.Type == "dust" ? (k < 0.5f ? p.Col : new Color("8f86a3")) : p.Col;
			var size = k < 0.4f ? 2 : 1;
			R(MathF.Round(x), MathF.Round(y), size, size, col);
		}
	}

	void Embers()
	{
		var now = Screen.Clock.Now;
		foreach (var e in Screen.Fx.Embers)
		{
			var age = (float)(now - e.T0);
			var k = age / (float)e.Life;
			if (k is < 0 or > 1)
				continue;
			var x = e.X + e.Vx * age + MathF.Sin(age * 0.004f + e.Ph) * 1.5f;
			var y = e.Y + e.Vy * age;
			var col = k < 0.3f ? new Color("fff2b0") : k < 0.6f ? Ui.Gold : k < 0.85f ? Ui.Ember : new Color("8a2b33");
			R(MathF.Round(x), MathF.Round(y), 1, 1, col);
		}
	}
}
