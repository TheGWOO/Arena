using Arena.Core.Fights;
using Godot;

namespace Arena.Game.View;

// Reuse the turn counter and the five medallions. No overlay on the next aim.
sealed partial class Hud
{
	sealed record Pulse(string? Text, Color Ink, double Until);
	sealed record Step(string Header, string Value, string Cause, Color Ink, double Until);

	readonly Dictionary<string, Control> icons = [];
	readonly Dictionary<string, Pulse> active = [];
	double apUntil, mpUntil, hpUntil, traitUntil;
	Step? step;

	// A short reading of the last action stays available on hover, including after a skip.
	public List<string> LastAction { get; } = [];

	void ResetReactions()
	{
		EndPulses();
		icons.Clear();
		LastAction.Clear();
	}

	public void EndPulses()
	{
		foreach (var id in active.Keys)
			icons[id].QueueRedraw();
		active.Clear();
		step = null;
		apUntil = mpUntil = hpUntil = traitUntil = 0;
		trait.QueueRedraw();
		score.QueueRedraw();
	}

	public void EndStep()
	{
		if (step is null)
			return;
		step = null;
		score.QueueRedraw();
	}

	void UpdateReactions()
	{
		var now = s.Clock.Now;
		stats.ApGained = now < apUntil;
		stats.MpGained = now < mpUntil;
		stats.HpGained = now < hpUntil;
		if (traitUntil != 0 && now >= traitUntil)
		{
			traitUntil = 0;
			trait.QueueRedraw();
		}
		// Expire on the same clock as the shot. A wall clock timer can run out while the hit is frozen.
		foreach (var (id, pulse) in active)
		{
			if (now < pulse.Until)
				continue;
			active.Remove(id);
			icons[id].QueueRedraw();
		}
		if (step is not null && (now >= step.Until || !s.Busy))
			EndStep();
	}

	public void LightRelic(string? id, string? value = null, Color? ink = null)
	{
		if (id is null || !icons.TryGetValue(id, out var icon))
			return;
		active[id] = new Pulse(value, ink ?? Amber, s.Clock.Now + 490);
		icon.QueueRedraw();
	}

	static void DrawPulse(Control box, Pulse pulse)
	{
		var x = box.Size.X / 2;
		if (pulse.Text is not { } value)
		{
			Ui.R(box, x - 9, 22, 18, 2, pulse.Ink);
			return;
		}
		var size = 10;
		while (size > 7 && Detail.GetStringSize(value, fontSize: size).X > 25)
			size--;
		var width = Math.Min(28, Detail.GetStringSize(value, fontSize: size).X + 4);
		RoundBox(box, x - width / 2, 15, width, 11, pulse.Ink, 2);
		Caption(box, value, x, 20, size, Ink);
	}

	public void LightTrait()
	{
		traitUntil = s.Clock.Now + 350;
		trait.QueueRedraw();
	}

	public void LightStat(HeroStat stat)
	{
		var until = s.Clock.Now + 350;
		switch (stat)
		{
			case HeroStat.Ap: apUntil = until; break;
			case HeroStat.Mp: mpUntil = until; break;
			case HeroStat.Hp: hpUntil = until; break;
		}
	}

	public void HitStep(string header, string value, string cause, Color ink)
	{
		step = new Step(header, value, cause, ink, s.Clock.Now + 480);
		score.QueueRedraw();
	}
}
