using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The stage above the turn counter and the purse (docs/design/stage-route.md).
/// Gold underlines the fight in progress or the next one to prepare. The crest carries the prism.
/// </summary>
sealed partial class Climb : Control
{
	const int Gap = 8;
	static readonly Color BossColour = new("ff8774");
	Hud hud = null!;
	StageRoute route = null!;
	(Run Run, RunStatus Status, int Stage, int Step, bool Promised) shown;

	/// <summary>The stages, the fights of a stage, where the run is (stage and step, from 0).</summary>
	public int Stages { get; set; } = 3;
	public int Steps { get; set; } = 3;
	public int Stage { get; set; }
	public int Step { get; set; }

	/// <summary>The stage's boss will offer a legendary.</summary>
	public bool Promised { get; set; }

	public override void _Ready()
	{
		hud = GetParent<Hud>();
		// Use the full space above the turn panel. The tooltip's anchor includes both lines.
		Position = new Vector2(8, 1);
		Size = new Vector2(160, 24);
	}

	public override void _Process(double delta)
	{
		var run = hud.Screen.Run;
		var state = (run, run.Status, Stage, Step, Promised);
		if (shown != state)
		{
			shown = state;
			route = StageRoute.Read(hud.Screen.Content, run);
			QueueRedraw();
		}
		else if (route.Promised)
			QueueRedraw();
	}

	static float Width(string text) => Ui.Pixel.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X;

	public override void _Draw()
	{
		if (route is null)
			return;
		var stage = route.Stage + 1;
		var endless = route.Stage >= Stages;
		var number = endless ? stage.ToString() : $"Étage {stage}/{Stages}";
		var offset = endless ? 10 : 0;
		if (endless)
			Glyphs.Draw(this, "inf", 0, 4, Ui.Gold);
		Write(number, offset, 6, Ui.Text);
		var boss = route.Step == route.Labels.Count - 1;
		Path(offset + Width(number) + 4, boss);

		BossCrest.Draw(this, route.Stage, 0, 13, boss ? Ui.Gold : BossColour);
		if (route.Promised)
			Prism(8, 12);
		Write(route.Boss, 13, 18, boss ? Ui.Gold : BossColour);
		if (boss)
			Ui.R(this, 13, 23, Width(route.Boss), 1, Ui.Gold);
		var hint = $" · {route.Hint}";
		var x = 13 + Width(route.Boss);
		if (route.Hint.Length > 0 && x + Width(hint) <= Size.X)
			Write(hint, x, 18, Ui.Text);
		if (route.Plan is { } plan)
			Budget(plan);
	}

	// The counter has folded into the purse. Its right side is free for the next win and the two price points.
	void Budget(StageRoute.Budget plan)
	{
		var fork = plan.Forge is not null || plan.RarePack is not null;
		Ui.R(this, 65, 26, 95, fork ? 64 : 31, Ui.A(Ui.Ink, 0.88f));
		Line("Victoire", 34, $"+{plan.Win}");
		if (plan.Clean > 0)
			Line("Sans perte", 46, $"+{plan.Clean}");
		if (!fork)
			return;
		Ui.R(this, 69, 53, 87, 1, Ui.Line2);
		Write("Prix possibles", 69, 60, Ui.Dim);
		if (plan.Forge is { } forge)
			Line("Forge", 72, forge.ToString());
		if (plan.RarePack is { } pack)
			Line("Paquet rare", 84, pack.ToString());

		void Line(string label, float y, string value)
		{
			Write(label, 69, y, Ui.Text);
			Ui.Write(this, value, 146, y, 10, Ui.Gold, align: HorizontalAlignment.Right);
			Glyphs.Draw(this, "coin", 149, y - 3, Ui.Gold);
		}
	}

	void Write(string text, float x, float y, Color colour) =>
		Ui.Write(this, text, x, y, 10, colour, align: HorizontalAlignment.Left);

	void Path(float left, bool boss)
	{
		// Once the fork is behind us, do not show a choice the player can no longer make.
		var count = route.Labels.Count - 1;
		var x = Size.X - route.Labels.Take(count).Sum(Width) - Gap * (count - 1);
		if (boss || x < left)
		{
			var progress = boss && route.Stage == Stages - 1 ? "Boss final" : $"Combat {route.Step + 1}/{route.Labels.Count}";
			Write(progress, Size.X - Width(progress), 6, Ui.Text);
			return;
		}
		for (var i = 0; i < count; i++)
		{
			var label = route.Labels[i];
			var width = Width(label);
			if (i > 0)
			{
				for (var j = -2; j <= 2; j++)
					Ui.R(this, x - 4 - Math.Abs(j), 6 + j, 1, 1, Ui.Dim);
			}
			Write(label, x, 6, i == route.Step ? Ui.Gold : i < route.Step ? Ui.Dim : Ui.Text);
			if (i == route.Step)
				Ui.R(this, x, 11, width, 1, Ui.Gold);
			x += width + Gap;
		}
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
