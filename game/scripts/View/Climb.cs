using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>The hand shows one mark per fight. The forecast lives in Partie.</summary>
sealed partial class Climb : Control
{
	const int Pip = 7, Gap = 4, StageGap = 10;
	static readonly Color Done = new("c9a45c"), Ahead = new("885363");
	Hud hud = null!;
	StageRoute route = null!;

	public override void _Ready()
	{
		hud = GetParent<Hud>();
		Resized += QueueRedraw;
	}

	public override void _Process(double delta)
	{
		if (!Visible)
			return;
		var next = hud.Screen.Route;
		if (ReferenceEquals(next, route) && !route.Promised)
			return;
		route = next;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (route is null)
			return;
		var stages = hud.Screen.Content.Run.Stages;
		var endless = route.Stage >= stages.Count;
		var stageCount = endless ? 1 : stages.Count;
		var fights = endless ? route.StepCount : hud.Screen.Run.FightCount;
		var label = endless ? (route.Stage + 1).ToString() : "";
		var prefix = endless ? Ui.Display.GetStringSize(label, fontSize: 10).X + 16 : 0;
		var width = prefix + fights * (Pip + Gap) - Gap + (stageCount - 1) * (StageGap - Gap);
		var crates = endless ? 0 : hud.Screen.Run.CrateMask;
		if (crates != 0)
			width += 20;
		var x = MathF.Round((Size.X - width) / 2);
		var y = MathF.Round((Size.Y - Pip) / 2);
		if (endless)
		{
			Glyphs.Draw(this, "inf", x, y + 1, Hud.Quiet);
			Ui.Write(this, label, x + 10, y + 3, 10, Hud.Paper, align: HorizontalAlignment.Left);
			x += prefix;
		}
		for (var group = 0; group < stageCount; group++)
		{
			var stage = endless ? route.Stage : group;
			var steps = stages[stage % stages.Count].Steps.Count;
			for (var i = 0; i < steps; i++)
			{
				Mark(x, y, stage, i, i == steps - 1);
				x += Pip + Gap;
			}
			x += StageGap - Gap;
		}
		if (crates != 0)
			Discoveries.Seal(this, x + 3, y + 3, crates);
	}

	void Mark(float x, float y, int stage, int step, bool boss)
	{
		var done = stage < route.Stage || stage == route.Stage && step < route.Step;
		var current = stage == route.Stage && step == route.Step;
		var ink = current ? Hud.Amber : done ? Done : Ahead;
		if (step == 1 && stage < 2 && (hud.Screen.Run.CrateMask & (1 << stage)) != 0)
			ink = stage == 0 ? Ui.Gold : Ui.Teal;
		if (boss)
		{
			Glyphs.Draw(this, "skull", x, y, ink);
			if (stage == route.Stage && route.Promised)
				Prism(x + Pip - 1, y - 3);
		}
		else
		{
			Hud.Stamp(this, x, y, Pip, Pip, ink, 1);
			if (!current && !done)
				Hud.Stamp(this, x + 1, y + 1, Pip - 2, Pip - 2, Hud.Ink, 1);
		}
		if (current)
			Ui.R(this, x - 1, y + Pip + 2, Pip + 2, 1, Hud.Amber);
	}

	/// <summary>A legendary promised: a 3×3 gem in the prism's turning hue, its heart white.</summary>
	void Prism(float x, float y)
	{
		var c = Tactile.TierColour(Tactile.Tier.Legendary, Time.GetTicksMsec() / 1000.0) with { A = 1 };
		DrawRect(new Rect2(x + 1, y, 1, 1), c);
		DrawRect(new Rect2(x, y + 1, 3, 1), c);
		DrawRect(new Rect2(x + 1, y + 2, 1, 1), c);
		DrawRect(new Rect2(x + 1, y + 1, 1, 1), Colors.White);
	}
}
