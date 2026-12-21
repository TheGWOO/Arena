using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The stage above the turn counter and the purse (docs/design/stage-route.md).
/// Gold underlines the fight in progress or the next one to prepare. The skull keeps its prism.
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

	/// <summary>The stage's boss will offer a legendary: its skull wears a prism gem.</summary>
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

		// The skull starts the second line, well away from the skull on the live enemies' HP bar.
		Glyphs.Draw(this, "skull", 0, 15, Ui.Red);
		if (route.Promised)
			Prism(6, 12);
		Write(route.Boss, 11, 18, boss ? Ui.Gold : BossColour);
		if (boss)
			Ui.R(this, 11, 23, Width(route.Boss), 1, Ui.Gold);
		var hint = $" · {route.Hint}";
		var x = 11 + Width(route.Boss);
		if (route.Hint.Length > 0 && x + Width(hint) <= Size.X)
			Write(hint, x, 18, Ui.Text);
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
