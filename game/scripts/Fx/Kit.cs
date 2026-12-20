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
		LeaveStaggerMs = 30, PanelInMs = 150, PanelOutMs = 120, StampMs = 250,
		HoverMs = 80, GainMs = 260, GainStaggerMs = 50, DropMs = 180, DropStaggerMs = 60, DropBeatMs = 80;

	/// <summary>
	/// The board turning over, row by row: a row starts every <c>RowMs</c>, each tile a little after its row (up to
	/// <c>JitterMs</c>, its own), and tips over in <c>FlipMs</c>. One stone clack of the sound per row, at
	/// <see cref="CoverRowMs"/>/<see cref="RevealRowMs"/>.
	/// </summary>
	public const int CoverRowMs = 35, CoverFlipMs = 70, RevealRowMs = 40, RevealFlipMs = 80, TileJitterMs = 30,
		CoverMs = (Rows - 1) * CoverRowMs + TileJitterMs + CoverFlipMs,
		RevealMs = (Rows - 1) * RevealRowMs + TileJitterMs + RevealFlipMs;

	/// <summary>
	/// The victory, ~1.3 s, on the sound's timeline (0 = the fight is won). The word lands at <c>VictoryLandMs</c>, the
	/// sound's cue "victory" with it; the build bobs and the foil sweeps when the music opens; the gains pop and fly; the
	/// board turns over under them. A click hurries it all.
	/// </summary>
	public const int VictoryLandMs = 120, VictoryHopMs = 150, VictoryBobMs = 500, BobStaggerMs = 30, VictoryFoilMs = 620,
		VictoryGainsMs = 820, VictoryCoverMs = 1000, BreathMs = 360, BreathRingMs = 45, BreathJitterMs = 70;

	const int Rows = 7;

	/// <summary>How far a figurine falls and how high the hero hops, in the stage's pixels (320×180, ×2 on screen).</summary>
	const float DropHeight = 14, HopHeight = 5;

	const double DealTime = DealMs / 1000.0, DealStagger = DealStaggerMs / 1000.0, DealLead = DealLeadMs / 1000.0,
		PickPunch = PickPunchMs / 1000.0, PickTime = PickMs / 1000.0, LeaveTime = LeaveMs / 1000.0,
		LeaveStagger = LeaveStaggerMs / 1000.0, PanelInTime = PanelInMs / 1000.0, PanelOutTime = PanelOutMs / 1000.0,
		StampTime = StampMs / 1000.0, CoverTime = CoverMs / 1000.0, RevealTime = RevealMs / 1000.0,
		HoverTime = HoverMs / 1000.0, GainTime = GainMs / 1000.0, GainStagger = GainStaggerMs / 1000.0,
		DropTime = DropMs / 1000.0;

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

	/// <summary>
	/// The board turns over: each tile, with what stands on it, tips onto its dark back, row after row from the top.
	/// The backs, and the <paramref name="table"/> beside them (canvas pixels; none if empty), are where the choices
	/// are laid, so the wipe must sit under the offers and over the board. It stays covered until <see cref="Reveal"/>.
	/// </summary>
	public static void Cover(Tween t, ColorRect wipe, Rect2 board, Rect2 table = default)
	{
		var tiles = Tiles(wipe, board, table, CoverRowMs, CoverFlipMs);
		tiles.SetShaderParameter("reveal", 0f);
		tiles.SetShaderParameter("progress", 0f);
		t.TweenMethod(Callable.From((float k) => tiles.SetShaderParameter("progress", k)), 0f, 1f, CoverTime);
	}

	/// <summary>The backs tip over the other way onto the next fight, live under them. The caller hides the wipe after.</summary>
	public static void Reveal(Tween t, ColorRect wipe, Rect2 board, Rect2 table = default)
	{
		var tiles = Tiles(wipe, board, table, RevealRowMs, RevealFlipMs);
		tiles.SetShaderParameter("reveal", 1f);
		tiles.SetShaderParameter("progress", 0f);
		t.TweenMethod(Callable.From((float k) => tiles.SetShaderParameter("progress", k)), 0f, 1f, RevealTime);
	}

	/// <summary>When row <paramref name="row"/> of a cover (or reveal) lands, for its clack.</summary>
	public static int CoverRowLandMs(int row) => row * CoverRowMs + CoverFlipMs;
	public static int RevealRowLandMs(int row) => row * RevealRowMs + RevealFlipMs;

	/// <summary>The wipe's tile shader, laid on the board's grid (<paramref name="board"/>: the 7×7 board, canvas pixels).</summary>
	static ShaderMaterial Tiles(ColorRect wipe, Rect2 board, Rect2 table, int rowMs, int flipMs)
	{
		if (wipe.Material is not ShaderMaterial m || m.Shader.ResourcePath != "res://shaders/tiles.gdshader")
		{
			m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/tiles.gdshader") };
			wipe.Material = m;
		}
		wipe.Color = Colors.White;
		wipe.Modulate = Colors.White;
		m.SetShaderParameter("size", wipe.Size);
		m.SetShaderParameter("origin", board.Position);
		m.SetShaderParameter("cell", board.Size.X / Rows);
		m.SetShaderParameter("cells", (float)Rows);
		m.SetShaderParameter("row_ms", (float)rowMs);
		m.SetShaderParameter("flip_ms", (float)flipMs);
		m.SetShaderParameter("jitter_ms", (float)TileJitterMs);
		m.SetShaderParameter("table", new Vector4(table.Position.X, table.Position.Y, table.Size.X, table.Size.Y));
		return m;
	}

	/// <summary>
	/// The board breathes out at a victory: <paramref name="ms"/> after the win, how high (canvas pixels) the tile at
	/// <paramref name="cell"/> is lifted and how much brighter it is (1 = as is). Each tile rises and settles on its own
	/// beat, rings outward from <paramref name="kill"/>, the last foe's cell. The board's drawing asks each frame until
	/// <see cref="BreathEndMs"/>; the figurines standing on a tile ride it.
	/// </summary>
	public static (float Lift, float Light) Breath(double ms, Vector2I cell, Vector2I kill)
	{
		var ring = Mathf.Max(Mathf.Abs(cell.X - kill.X), Mathf.Abs(cell.Y - kill.Y));
		var start = ring * BreathRingMs + Jitter(cell.X * 7 + cell.Y + 50) * BreathJitterMs;
		var k = (ms - start) / BreathMs;
		if (k <= 0 || k >= 1)
			return (0, 1);
		var up = 2 + Mathf.Round(Jitter(cell.X * 7 + cell.Y) * 3);
		var peak = ring == 0 ? 0.8f : 0.3f;
		// Up to the top at 35%, a pixel under rest at 72%, then home.
		float lift, light;
		if (k < 0.35) { var e = Ease((float)(k / 0.35)); lift = up * e; light = 1 + peak * e; }
		else if (k < 0.72) { var e = Ease((float)((k - 0.35) / 0.37)); lift = Mathf.Lerp(up, -1, e); light = Mathf.Lerp(1 + peak, 1, e); }
		else { var e = Ease((float)((k - 0.72) / 0.28)); lift = Mathf.Lerp(-1, 0, e); light = 1; }
		return (lift, light);
	}

	/// <summary>When the last tile of a breath has settled.</summary>
	public static int BreathEndMs => (Rows - 1) * BreathRingMs + BreathJitterMs + BreathMs;

	/// <summary>
	/// The victory's word: it falls from big and lands squashed at <see cref="VictoryLandMs"/> (the cue), settles, a foil
	/// glint sweeps it at <paramref name="openMs"/> if given (else call <see cref="Foil"/> once the music's opening is known), and it lies down at <paramref name="endMs"/>. A Label, or a control
	/// holding one: the foil goes on the first.
	/// </summary>
	public static void Victory(Tween t, Control word, int endMs, int? openMs = null)
	{
		word.PivotOffset = word.Size / 2;
		var rest = word.Modulate;
		word.Scale = new Vector2(2.4f, 2.4f);
		word.Modulate = rest with { A = 0 };
		var land = VictoryLandMs / 1000.0;
		t.TweenProperty(word, "scale", new Vector2(0.94f, 1.06f), land).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(word, "modulate", rest, land * 0.6);
		t.TweenProperty(word, "scale", Vector2.One, 0.13).SetDelay(land).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		if (openMs is { } open)
			Foil(t, word, open);
		var end = endMs / 1000.0;
		t.TweenProperty(word, "scale", new Vector2(1.06f, 0.04f), LeaveTime).SetDelay(end).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(word, "modulate:a", 0f, LeaveTime).SetDelay(end);
	}

	/// <summary>
	/// The foil glint sweeps the victory's word, <paramref name="delayMs"/> after this call: call it when the music's
	/// opening is known (with <see cref="Bob"/>). A Label, or a control holding one.
	/// </summary>
	public static void Foil(Tween t, Control word, int delayMs = 0)
	{
		var label = word as Label ?? word.FindChildren("*", nameof(Label), true, false).OfType<Label>().FirstOrDefault();
		if (label == null)
			return;
		var foil = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/foil.gdshader") };
		foil.SetShaderParameter("width", label.Size.X);
		foil.SetShaderParameter("sweep", -0.3f);
		label.Material = foil;
		t.TweenMethod(Callable.From((float k) => foil.SetShaderParameter("sweep", k)), -0.3f, 1.3f, 0.38)
			.SetDelay(delayMs / 1000.0).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
	}

	/// <summary>When the victory's word lies down, given how many gains fly: once the last has reached the purse.</summary>
	public static int VictoryEndMs(int gains) => VictoryGainsMs + GainStaggerMs * Mathf.Max(0, gains - 1) + GainMs;

	/// <summary>
	/// A piece of the build (a relic, a bar slot, the purse) answers the victory: a three-pixel bob, piece
	/// <paramref name="i"/> after the ones before it, from the music's opening (<paramref name="openMs"/>, by default <see cref="VictoryBobMs"/>).
	/// </summary>
	public static void Bob(Tween t, Control piece, int i, int openMs = VictoryBobMs)
	{
		var at = piece.Position;
		var delay = (openMs + BobStaggerMs * i) / 1000.0;
		t.TweenProperty(piece, "position", at + new Vector2(0, -3), 0.1).SetDelay(delay).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		t.TweenProperty(piece, "position", at, 0.16).SetDelay(delay + 0.1).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
	}

	/// <summary>The hero hops at a victory (its stand-in node, the figurine following its offset and scale).</summary>
	public static void Hop(Tween t, Node2D hero)
	{
		var at = hero.Position;
		var d = VictoryHopMs / 1000.0;
		t.TweenProperty(hero, "position", at + new Vector2(0, -HopHeight), 0.12).SetDelay(d).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		t.TweenProperty(hero, "position", at, 0.1).SetDelay(d + 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.TweenProperty(hero, "scale", new Vector2(1.08f, 0.92f), 0.04).SetDelay(d + 0.22);
		t.TweenProperty(hero, "scale", Vector2.One, 0.08).SetDelay(d + 0.26).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	/// <summary>
	/// A card under the pointer rises <see cref="Lift"/> pixels and brightens a little; it settles back when the pointer
	/// leaves. Its rest position is kept on the card, so quick in-and-outs never drift.
	/// </summary>
	public static void Hover(Tween t, Control card, bool on)
	{
		if (!card.HasMeta("fx_rest"))
		{
			card.SetMeta("fx_rest", card.Position);
			card.SetMeta("fx_tint", card.Modulate);
		}
		var rest = card.GetMeta("fx_rest").AsVector2();
		var tint = card.GetMeta("fx_tint").AsColor();
		t.TweenProperty(card, "position", rest + new Vector2(0, on ? -Lift : 0), HoverTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		// modulate, so the plate drawn as the card's child brightens too; over the card's own tint (a dimmed card stays dim)
		t.TweenProperty(card, "modulate", on ? tint * new Color(1.12f, 1.1f, 1.05f) : tint, HoverTime);
		if (!on)
		{
			t.Chain().TweenCallback(Callable.From(() =>
			{
				card.RemoveMeta("fx_rest");
				card.RemoveMeta("fx_tint");
			}));
		}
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
	/// When figurine <paramref name="i"/> of <paramref name="n"/> starts to drop. Foes one after the other; the hero,
	/// last when <paramref name="heroLast"/>, waits for the last foe to land and a beat of silence (<c>DropBeatMs</c>):
	/// the sound's strong beat, "ready".
	/// </summary>
	public static int DropDelayMs(int i, int n, bool heroLast) =>
		heroLast && n > 1 && i == n - 1 ? DropStaggerMs * (n - 2) + DropMs + DropBeatMs : DropStaggerMs * i;

	/// <summary>When figurine <paramref name="i"/> lands, for its cue.</summary>
	public static int DropLandMs(int i, int n, bool heroLast) => DropDelayMs(i, n, heroLast) + (int)(DropMs * 0.7);

	/// <summary>
	/// At a reveal, a figurine drops onto its base from a few cells' height, lands with a squash, and stands. The caller
	/// orders them (foes first, the hero last).
	/// </summary>
	public static void Drop(Tween t, Node2D figurine, int i, int n = 0, bool heroLast = false)
	{
		var at = figurine.Position;
		var delay = DropDelayMs(i, Mathf.Max(n, i + 1), heroLast) / 1000.0;
		var rest = figurine.Modulate;
		figurine.Position = at + new Vector2(0, -DropHeight);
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

	static float Ease(float k) => k * k * (3 - 2 * k);

	/// <summary>A stable 0..1 per index: a tile's own small delay, so a wave never looks mechanical.</summary>
	static float Jitter(int k)
	{
		var v = Mathf.Sin(k * 127.1f + 311.7f) * 43758.5453f;
		return v - Mathf.Floor(v);
	}
}
