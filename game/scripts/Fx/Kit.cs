using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The look of the flow's moments, called by <c>View/Flow</c>, which owns each tween (its speed, a click's hurry, its
/// end). Each method adds its tweeners to the tween it is given; they run in parallel, <c>Chain()</c> sequences them.
/// Every moment must end at the control's rest state. Real time; the budgets below are the prototype's defaults.
/// Seeded plain by the implementation; owned by the visual.
/// </summary>
public static class Kit
{
	/// <summary>The moments' budgets in milliseconds (prototype defaults); the sound's cues are timed on them.</summary>
	public const int DealMs = 180, DealStaggerMs = 50, PickMs = 200, LeaveMs = 150, CoverMs = 220, RevealMs = 260;

	/// <summary>When card <paramref name="i"/> of a deal starts.</summary>
	public static double DealDelay(int i) => DealStaggerMs / 1000.0 * i;

	/// <summary>Card <paramref name="i"/> of <paramref name="n"/> arrives, from hidden (alpha 0) to <paramref name="rest"/>.</summary>
	public static void Deal(Tween t, Control card, int i, int n, Color rest)
	{
		var delay = DealDelay(i);
		var at = card.Position;
		card.PivotOffset = card.Size / 2;
		card.Position = at + new Vector2(0, 12);
		card.Scale = new Vector2(0.92f, 0.92f);
		t.TweenProperty(card, "position", at, 0.18).SetDelay(delay).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenProperty(card, "scale", Vector2.One, 0.18).SetDelay(delay).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenProperty(card, "modulate", rest, 0.1).SetDelay(delay);
	}

	/// <summary>The card taken punches, then flies to <paramref name="to"/> (a canvas point) shrinking, or fades where it is.</summary>
	public static void Pick(Tween t, Control card, Vector2? to)
	{
		card.PivotOffset = card.Size / 2;
		t.TweenProperty(card, "scale", new Vector2(1.08f, 1.08f), 0.06).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		t.Chain();
		if (to is { } target)
			t.TweenProperty(card, "global_position", target - card.Size / 2, 0.2).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
		t.TweenProperty(card, "scale", new Vector2(0.3f, 0.3f), 0.2).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
		t.TweenProperty(card, "modulate:a", 0f, 0.2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
	}

	/// <summary>Card <paramref name="i"/> not taken leaves.</summary>
	public static void Leave(Tween t, Control card, int i)
	{
		var delay = 0.02 * i;
		t.TweenProperty(card, "position", card.Position + new Vector2(0, 10), 0.15).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(card, "modulate:a", 0f, 0.15).SetDelay(delay);
	}

	/// <summary>A panel opens (laid out already).</summary>
	public static void PanelIn(Tween t, Control panel)
	{
		panel.PivotOffset = panel.Size / 2;
		panel.Scale = new Vector2(0.96f, 0.96f);
		panel.Modulate = Colors.Transparent;
		t.TweenProperty(panel, "scale", Vector2.One, 0.15).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenProperty(panel, "modulate", Colors.White, 0.1);
	}

	/// <summary>A panel closes; the caller hides it after, and the next <see cref="PanelIn"/> resets it.</summary>
	public static void PanelOut(Tween t, Control panel)
	{
		panel.PivotOffset = panel.Size / 2;
		t.TweenProperty(panel, "scale", new Vector2(0.97f, 0.97f), 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(panel, "modulate:a", 0f, 0.12);
	}

	/// <summary>The end of a fight, stamped.</summary>
	public static void Stamp(Tween t, Control toast)
	{
		toast.PivotOffset = toast.Size / 2;
		toast.Scale = new Vector2(1.3f, 1.3f);
		t.TweenProperty(toast, "scale", Vector2.One, 0.25).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	/// <summary>The wipe (full screen, over everything) covers the old fight; <paramref name="board"/> is the board's rect on the canvas.</summary>
	public static void Cover(Tween t, ColorRect wipe, Rect2 board)
	{
		wipe.Color = new Color("0b0810");
		wipe.Modulate = Colors.Transparent;
		t.TweenProperty(wipe, "modulate", Colors.White, 0.22).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
	}

	/// <summary>The wipe uncovers the next fight; the caller hides it after.</summary>
	public static void Reveal(Tween t, ColorRect wipe, Rect2 board)
	{
		wipe.Modulate = Colors.White;
		t.TweenProperty(wipe, "modulate", Colors.Transparent, 0.26).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
	}
}
