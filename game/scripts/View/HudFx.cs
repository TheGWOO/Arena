using Godot;

namespace Arena.Game.View;

/// <summary>
/// Labels that belong to the board and move with it, drawn over the interface: each enemy's HP plate and turn badge,
/// the damage each intent will deal on its target cell, the pop-ups of a cast, and the flames of a hot total.
/// </summary>
sealed partial class HudFx : Node2D
{
	public FightScreen Screen { get; set; } = null!;

	FightScreen S => Screen;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		DrawSetTransform(S.ShakeNow);
		Plates();
		Intents();
		Pops();
		DrawSetTransform(Vector2.Zero);
		Flames();
	}

	void Plates()
	{
		foreach (var u in S.AllViews())
		{
			if (u.Dead || u.IsHero)
				continue;
			var foot = Stage.Foot(u) * Ui.PX;
			var x = foot.X;
			var y = foot.Y + 2;
			var text = Ui.Number((long)MathF.Round(u.Hpd));
			var w = Ui.Pixel.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X + 3;
			Ui.R(this, x - w / 2 + 1, y - 4, w, 10, Ui.Shadow);
			Ui.R(this, x - w / 2, y - 5, w, 10, Ui.Ink);
			Ui.R(this, x - w / 2, y - 5, w, 1, Ui.Line2);
			Ui.Write(this, text, x, y, 10, Ui.Text);
			if (u.Order <= 0)
				continue;
			var bx = x - w / 2 - 9;
			Ui.R(this, bx, y - 5, 8, 10, Ui.Text);
			Ui.Write(this, u.Order.ToString(), bx + 4, y, 10, Ui.Ink);
		}
	}

	void Intents()
	{
		if (!S.ShowIntents)
			return;
		foreach (var unit in S.Fight.Units)
		{
			if (unit.Intent is not { } intent)
				continue;
			var (_, strike) = S.Fight.IntentCells(unit);
			if (strike.Count == 0)
				continue;
			var c = strike[0];
			var a = S.IntentAlpha(unit.Id);
			var text = intent.Damage.ToString();
			var w = Ui.Pixel.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X + 2;
			var x = Ui.BX + c.X * Ui.C + 1;
			var y = Ui.BY + c.Y * Ui.C + 1;
			Ui.R(this, x, y, w, 10, Ui.A(Ui.Red, a));
			Ui.Write(this, text, x + 2, y + 5, 10, Ui.A(Ui.White, a), align: HorizontalAlignment.Left);
		}
	}

	void Pops()
	{
		var now = S.Clock.Now;
		foreach (var p in S.Fx.Pops)
		{
			var k = (float)((now - p.T0) / p.Life);
			if (k is < 0 or > 1)
				continue;
			var rise = p.Rise * (1 - MathF.Pow(1 - Math.Min(1, k * 1.6f), 3));
			var pop = k < 0.12f ? 1 + 0.5f * (1 - k / 0.12f) : 1;
			var a = k > 0.7f ? 1 - (k - 0.7f) / 0.3f : 1;
			var size = (int)(p.Size * pop / 10) * 10;
			Ui.Write(this, p.Text, p.X, MathF.Round(p.Y - rise), Math.Max(10, size), Ui.A(p.Color, a), Ui.A(Ui.Ink, a));
		}
	}

	void Flames()
	{
		var now = S.Clock.Now;
		foreach (var f in S.Fx.Flames)
		{
			var k = (float)((now - f.T0) / f.Life);
			if (k is < 0 or > 1)
				continue;
			var size = k < 0.4f ? 4 : 2;
			var x = MathF.Round((f.X + MathF.Sin((float)(now - f.T0) * 0.02f + f.X) * 2) / 2) * 2;
			var y = MathF.Round((f.Y + f.Vy * (float)(now - f.T0)) / 2) * 2;
			Ui.R(this, x, y, size, size, k < 0.2f ? new Color("fff2b0") : k < 0.45f ? Ui.Gold : k < 0.75f ? Ui.Ember : new Color("9a2a22"));
		}
	}
}
