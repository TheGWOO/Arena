using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The look of the flow's moments, called by <c>View/Flow</c>, which owns each tween (its speed, a click's hurry, its
/// end). Each method adds its tweeners to the tween it is given; they run in parallel, <c>Chain()</c> sequences them.
/// Every moment ends at the control's rest state. Real time. Owned by the visual; the timings are the prototype's
/// defaults, agreed with the sound (docs/design/graphic-grammar.md, "The Fx kit's timings").
/// <para>
/// The idea: everything between two fights is a piece of the diorama. A card stands up from the floor like a figurine
/// set on the board, the taken one is lifted and carried to its home, the others are laid flat, and the board's tiles
/// flip over in a wave to set the next fight.
/// </para>
/// </summary>
public static class Kit
{
	/// <summary>Durations in milliseconds, so the flow can time its cues on them.</summary>
	public const int DealMs = 180, DealStaggerMs = 50, DealLeadMs = 60, PickPunchMs = 60, PickMs = 200, LeaveMs = 150,
		LeaveStaggerMs = 30, PanelInMs = 150, PanelOutMs = 120, StampMs = 250, CoverMs = 280, RevealMs = 320,
		HoverMs = 80, GainMs = 260, GainStaggerMs = 50, DropMs = 180, DropStaggerMs = 60;

	const double DealTime = DealMs / 1000.0, DealStagger = DealStaggerMs / 1000.0, DealLead = DealLeadMs / 1000.0,
		PickPunch = PickPunchMs / 1000.0, PickTime = PickMs / 1000.0, LeaveTime = LeaveMs / 1000.0,
		LeaveStagger = LeaveStaggerMs / 1000.0, PanelInTime = PanelInMs / 1000.0, PanelOutTime = PanelOutMs / 1000.0,
		StampTime = StampMs / 1000.0, CoverTime = CoverMs / 1000.0, RevealTime = RevealMs / 1000.0,
		HoverTime = HoverMs / 1000.0, GainTime = GainMs / 1000.0, GainStagger = GainStaggerMs / 1000.0,
		DropTime = DropMs / 1000.0, DropStagger = DropStaggerMs / 1000.0;

	/// <summary>How high a hovered card rises, in canvas pixels.</summary>
	public const float Lift = 3;

	/// <summary>
	/// When card <paramref name="i"/> of a deal starts. The first waits <see cref="DealLead"/>, so cards leaving a
	/// screen are half laid down before the new ones stand up.
	/// </summary>
	public static double DealDelay(int i) => DealLead + DealStagger * i;

	/// <summary>
	/// Card <paramref name="i"/> of <paramref name="n"/> stands up from the floor, from hidden (alpha 0) to
	/// <paramref name="rest"/>: it grows from a flat line at its foot, overshoots, and lightens as it rises.
	/// </summary>
	public static void Deal(Tween t, Control card, int i, int n, Color rest)
	{
		var delay = DealDelay(i);
		var at = card.Position;
		Foot(card);
		card.Position = at + new Vector2(0, 3);
		card.Scale = new Vector2(1.06f, 0.08f);
		card.Modulate = Dark(rest, 0.35f) with { A = 0 };
		t.TweenProperty(card, "position", at, DealTime).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		t.TweenProperty(card, "scale", Vector2.One, DealTime).SetDelay(delay).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenProperty(card, "modulate", Dark(rest, 0.35f), 0.04).SetDelay(delay);
		t.TweenProperty(card, "modulate", rest, DealTime - 0.04).SetDelay(delay + 0.04);
	}

	/// <summary>
	/// The card taken is lifted (a punch), then carried along an arc to <paramref name="to"/> (a canvas point), tilting
	/// and shrinking into it; with no target, it rises and fades where it is.
	/// </summary>
	public static void Pick(Tween t, Control card, Vector2? to)
	{
		card.PivotOffset = card.Size / 2;
		var start = card.GlobalPosition;
		var target = (to ?? card.GlobalPosition + card.Size / 2 + new Vector2(0, -24)) - card.Size / 2;
		var bend = (start + target) / 2 + new Vector2(0, -Mathf.Max(24, Mathf.Abs(target.X - start.X) * 0.25f));
		var tilt = Mathf.Sign(target.X - start.X) * 0.18f;
		t.TweenProperty(card, "scale", new Vector2(1.1f, 1.1f), PickPunch).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		t.TweenProperty(card, "modulate", new Color(1.6f, 1.5f, 1.3f, 1), PickPunch);
		t.Chain();
		t.TweenMethod(Callable.From((float k) => card.GlobalPosition = Bezier(start, bend, target, k)), 0f, 1f, PickTime)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
		t.TweenProperty(card, "rotation", tilt, PickTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		t.TweenProperty(card, "scale", new Vector2(0.25f, 0.25f), PickTime).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
		t.TweenProperty(card, "modulate", new Color(1, 1, 1, 0.9f), PickTime * 0.6);
		t.TweenProperty(card, "modulate:a", 0f, PickTime * 0.35).SetDelay(PickTime * 0.65);
	}

	/// <summary>Card <paramref name="i"/> not taken is laid flat: it falls back on its foot and darkens.</summary>
	public static void Leave(Tween t, Control card, int i)
	{
		var delay = LeaveStagger * i;
		Foot(card);
		t.TweenProperty(card, "scale", new Vector2(1.06f, 0.04f), LeaveTime).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(card, "position", card.Position + new Vector2(0, 3), LeaveTime).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(card, "modulate", Dark(card.Modulate, 0.3f) with { A = 0 }, LeaveTime).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
	}

	/// <summary>A panel opens (laid out already): it rises a few pixels and settles.</summary>
	public static void PanelIn(Tween t, Control panel)
	{
		var at = panel.Position;
		panel.PivotOffset = panel.Size / 2;
		panel.Position = at + new Vector2(0, 6);
		panel.Scale = new Vector2(0.97f, 0.97f);
		panel.Modulate = Colors.Transparent;
		t.TweenProperty(panel, "position", at, PanelInTime).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenProperty(panel, "scale", Vector2.One, PanelInTime).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenProperty(panel, "modulate", Colors.White, 0.08);
	}

	/// <summary>A panel closes; the caller hides it after, and the next <see cref="PanelIn"/> resets it.</summary>
	public static void PanelOut(Tween t, Control panel)
	{
		var at = panel.Position;
		panel.PivotOffset = panel.Size / 2;
		t.TweenProperty(panel, "scale", new Vector2(0.97f, 0.97f), PanelOutTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(panel, "modulate:a", 0f, PanelOutTime);
		t.Chain();
		t.TweenProperty(panel, "position", at, 0.001);
	}

	/// <summary>The end of a fight, stamped: it lands big and bright, squashes once, and settles.</summary>
	public static void Stamp(Tween t, Control toast)
	{
		toast.PivotOffset = toast.Size / 2;
		toast.Scale = new Vector2(1.5f, 1.5f);
		var rest = toast.Modulate;
		toast.Modulate = new Color(2, 2, 2, 0);
		t.TweenProperty(toast, "scale", new Vector2(0.94f, 1.06f), StampTime * 0.4).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(toast, "modulate", new Color(1.6f, 1.6f, 1.6f, 1), StampTime * 0.4);
		t.Chain();
		t.TweenProperty(toast, "scale", Vector2.One, StampTime * 0.6).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenProperty(toast, "modulate", rest, StampTime * 0.6);
	}

	/// <summary>The wipe (full screen, over everything) covers the old fight: dark tiles flip in, row after row from the top.</summary>
	public static void Cover(Tween t, ColorRect wipe, Rect2 board)
	{
		var tiles = Tiles(wipe, board);
		wipe.Color = Colors.White;
		wipe.Modulate = Colors.White;
		tiles.SetShaderParameter("reveal", 0f);
		tiles.SetShaderParameter("progress", 0f);
		t.TweenMethod(Callable.From((float k) => tiles.SetShaderParameter("progress", k)), 0f, 1f, CoverTime);
	}

	/// <summary>The wipe uncovers the next fight: the tiles flip away in the same order. The caller hides it after.</summary>
	public static void Reveal(Tween t, ColorRect wipe, Rect2 board)
	{
		var tiles = Tiles(wipe, board);
		wipe.Color = Colors.White;
		wipe.Modulate = Colors.White;
		tiles.SetShaderParameter("reveal", 1f);
		tiles.SetShaderParameter("progress", 0f);
		t.TweenMethod(Callable.From((float k) => tiles.SetShaderParameter("progress", k)), 0f, 1f, RevealTime);
	}

	/// <summary>The wipe's tile shader, laid on the board's grid (<paramref name="board"/>: the 7×7 board, canvas pixels).</summary>
	static ShaderMaterial Tiles(ColorRect wipe, Rect2 board)
	{
		if (wipe.Material is not ShaderMaterial m)
		{
			m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/tiles.gdshader") };
			wipe.Material = m;
		}
		m.SetShaderParameter("size", wipe.Size);
		m.SetShaderParameter("origin", board.Position);
		m.SetShaderParameter("cell", board.Size.X / 7);
		return m;
	}

	/// <summary>
	/// A card under the pointer rises <see cref="Lift"/> pixels and brightens a little; it settles back when the pointer
	/// leaves. Its rest position is kept on the card, so quick in-and-outs never drift.
	/// </summary>
	public static void Hover(Tween t, Control card, bool on)
	{
		if (!card.HasMeta("fx_rest"))
			card.SetMeta("fx_rest", card.Position);
		var rest = card.GetMeta("fx_rest").AsVector2();
		t.TweenProperty(card, "position", rest + new Vector2(0, on ? -Lift : 0), HoverTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		t.TweenProperty(card, "self_modulate", on ? new Color(1.12f, 1.1f, 1.05f) : Colors.White, HoverTime);
		if (!on)
			t.Chain().TweenCallback(Callable.From(() => card.RemoveMeta("fx_rest")));
	}

	/// <summary>
	/// A gain of victory (a coin, the unhurt bonus) pops up where it is, then flies to <paramref name="to"/> (a canvas
	/// point: the gold counter), shrinking. Token <paramref name="i"/> leaves after the ones before it.
	/// </summary>
	public static void Gain(Tween t, Control token, Vector2 to, int i)
	{
		token.PivotOffset = token.Size / 2;
		var start = token.GlobalPosition;
		var target = to - token.Size / 2;
		var bend = (start + target) / 2 + new Vector2(0, -20);
		var delay = GainStagger * i;
		token.Scale = new Vector2(0.4f, 0.4f);
		t.TweenProperty(token, "scale", Vector2.One, GainTime * 0.35).SetDelay(delay).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenMethod(Callable.From((float k) => token.GlobalPosition = Bezier(start, bend, target, k)), 0f, 1f, GainTime * 0.65)
			.SetDelay(delay + GainTime * 0.35).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
		t.TweenProperty(token, "scale", new Vector2(0.5f, 0.5f), GainTime * 0.65).SetDelay(delay + GainTime * 0.35);
	}

	/// <summary>
	/// At a reveal, a figurine drops onto its base from a few cells' height, lands with a one-pixel squash, and stands.
	/// The caller orders them (enemies first, the hero last); <paramref name="i"/> staggers them.
	/// </summary>
	public static void Drop(Tween t, Node2D figurine, int i)
	{
		var at = figurine.Position;
		var delay = DropStagger * i;
		var rest = figurine.Modulate;
		figurine.Position = at + new Vector2(0, -24);
		figurine.Modulate = rest with { A = 0 };
		t.TweenProperty(figurine, "modulate", rest, DropTime * 0.4).SetDelay(delay);
		t.TweenProperty(figurine, "position", at, DropTime * 0.7).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(figurine, "scale", new Vector2(1.15f, 0.85f), DropTime * 0.12).SetDelay(delay + DropTime * 0.7);
		t.TweenProperty(figurine, "scale", Vector2.One, DropTime * 0.18).SetDelay(delay + DropTime * 0.82).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	/// <summary>Pivots a control on the middle of its bottom edge, where it stands on the board.</summary>
	static void Foot(Control c) => c.PivotOffset = new Vector2(c.Size.X / 2, c.Size.Y);

	static Color Dark(Color c, float k) => new(c.R * k, c.G * k, c.B * k, c.A);

	static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float k) => a.Lerp(b, k).Lerp(b.Lerp(c, k), k);
}
