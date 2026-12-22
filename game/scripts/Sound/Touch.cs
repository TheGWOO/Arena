namespace Arena.Game.Sound;

/// <summary>What the pointer touches: each answers in its own material (sound design, Touch).</summary>
enum Thing { Card, Relic, Pack, Door, Token, Figurine, Button }

/// <summary>
/// The touch sounds (sound design, Touch): the pointer reaching, lifting and setting down the table's things, a
/// rare thing's glint, a figurine aimed at. Discreet and never tiring: a hover sounds only once the pointer rests on
/// a thing (35 ms), a fast sweep plays the last thing only, and every repeat changes its pitch and timbre a little.
/// The hit and the total keep the front: touches fade under a cast. All numbers are prototype defaults.
/// </summary>
sealed partial class SoundEngine
{
	/// <summary>How long the pointer must rest on a thing before it answers, in seconds.</summary>
	const double Dwell = 0.035;

	/// <summary>The shortest gap between two hover sounds, in seconds.</summary>
	const double HoverGap = 0.06;

	/// <summary>A thing hovered again this soon (the pointer trembling on its edge) stays silent.</summary>
	const double Rehover = 0.4;

	(Thing Thing, int Slot, int Rare, string? Who, bool Aim, bool Lethal, double At)? pending;
	(Thing Thing, int Slot, string? Who, double At) lastHover = (Thing.Button, -1, null, -9);
	double hoverRunAt = -9;
	int hoverRun, lastVariant = -1;

	/// <summary>When a menu slab last went down: its release (click, back) is then only the key coming up.</summary>
	double slabDownAt = -9;

	/// <summary>Whether a slab went down for this release (once: the next Escape knocks whole).</summary>
	bool SlabWasDown()
	{
		var down = Now - slabDownAt < 1.5;
		slabDownAt = -9;
		return down;
	}

	/// <summary>Until when touches stay under a hit or a stamp, and how far down.</summary>
	double foregroundUntil = -9;

	/// <summary>A hit or a stamp is sounding: touches step back under it for a moment.</summary>
	void Foreground(double seconds) => foregroundUntil = Math.Max(foregroundUntil, Now + seconds);

	/// <summary>How loud a touch may be now: softer in a hot chain, much softer under a hit or a stamp.</summary>
	double TouchLevel() => (Now < foregroundUntil ? 0.3 : 1) * (1 - 0.6 * Math.Clamp(Context.Heat, 0, 1));

	/// <summary>
	/// The pointer reaches a thing. <paramref name="slot"/> (its place in a row, 0 on) sets its pitch so a row reads
	/// left to right; <paramref name="rare"/> (its rarity, 0 common to 3 legendary) adds a glint from rare up; <paramref name="who"/> names a
	/// figurine by sprite. It sounds after the pointer rests 35 ms; a newer hover replaces it.
	/// </summary>
	public void Hover(Thing thing, int slot = 0, int rare = 0, string? who = null)
	{
		if (Quiet)
			return;
		pending = (thing, slot, rare, who, false, false, Now + Dwell);
	}

	/// <summary>The pointer left every thing: a hover not yet heard stays silent.</summary>
	public void Unhover() => pending = null;

	/// <summary>A figurine aimed at by a spell (the cell under the pointer targets it), with the hover's dwell and throttle.</summary>
	public void Aim(string? who, bool lethal = false)
	{
		if (Quiet)
			return;
		pending = (Thing.Figurine, 0, 0, who, true, lethal, Now + Dwell);
	}

	void TouchDue()
	{
		if (pending is not { } p || Now < p.At)
			return;
		pending = null;
		if (Quiet)
			return;
		if (p.Thing == lastHover.Thing && p.Slot == lastHover.Slot && p.Who == lastHover.Who && Now - lastHover.At < Rehover)
		{
			lastHover.At = Now;
			return;
		}
		if (Now - lastHover.At < HoverGap)
			return;
		// A run of hovers close together (the pointer sweeping fast) grows softer, down to a third.
		hoverRun = Now - hoverRunAt < 0.15 ? hoverRun + 1 : 0;
		hoverRunAt = Now;
		lastHover = (p.Thing, p.Slot, p.Who, Now);
		voiceGain = Math.Max(0.35, Math.Pow(0.82, hoverRun)) * TouchLevel();
		if (p.Aim)
			AimNow(p.Who, p.Lethal);
		else
			HoverNow(p.Thing, p.Slot, p.Rare, p.Who);
		voiceGain = 1;
	}

	/// <summary>One of three timbres, never the last one twice: the hundredth hover still sounds new.</summary>
	int Variant()
	{
		var v = rnd.Next(2);
		if (v >= lastVariant && lastVariant >= 0)
			v++;
		v %= 3;
		lastVariant = v;
		return v;
	}

	/// <summary>A row's slot as a small pitch step, so the eye's sweep is heard.</summary>
	static double SlotUp(int slot) => Math.Pow(2, Math.Clamp(slot, 0, 8) / 24.0);

	void HoverNow(Thing thing, int slot, int rare, string? who)
	{
		var up = SlotUp(slot) * Rnd(0.97, 1.03);
		var v = Variant();
		switch (thing)
		{
			case Thing.Card:
				// The face bends and the fingertips catch on a fibre.
				BrushStroke((1600 + 300 * v) * up, 3620 * up, 0.039, 0.079, crest: 0.29, grain: 230);
				Noise(sfx, 0.009, f: 1960 * up, a: 0.001, d: 0.015, v: 0.089);
				break;
			case Thing.Relic:
				Knock("bomb", 0.039, hard: 0.08 * v);
				Noise(sfx, 0.015, f: 3880 * up, q: 1.8, a: 0.001, d: 0.018, v: 0.062);
				break;
			case Thing.Pack:
				// A pouch of cards: a soft rustle.
				Noise(sfx, f: 1500 * up, f2: 2400 * up, q: 0.8, a: 0.008, d: 0.04, v: 0.07);
				Noise(sfx, 0.018, f: 2800, q: 1.4, a: 0.002, d: 0.015, v: 0.02 + 0.01 * v);
				break;
			case Thing.Door:
				// A wooden door plate: a knuckle's light knock.
				Knock("hero", 0.035, 0, 0.1 * v);
				break;
			case Thing.Token:
				// A token: two chips touching.
				Knock("lanceur", 0.035 * up, 0, 0.1);
				Knock("lanceur", 0.02, 0.022 + 0.006 * v);
				break;
			case Thing.Figurine:
				// A figurine touched: its own material, very softly.
				Knock(who, 0.035);
				break;
			default:
				// A button: a small wooden key, no tone.
				Tone(sfx, f: (1250 + 90 * v) * up, a: 0.001, d: 0.02, v: 0.035);
				Noise(sfx, f: 4200, q: 1.8, a: 0.001, d: 0.006, v: 0.03);
				break;
		}
		HoverShine(rare);
	}

	/// <summary>The brackets close with a dry catch. Keep the target's full voice for a hit.</summary>
	void AimNow(string? who, bool lethal)
	{
		Knock(who, 0.044);
		Noise(sfx, 0.021, f: lethal ? 850 : 1930, q: 1.3, a: 0.001, d: 0.037, v: lethal ? 0.132 : 0.087);
	}

	/// <summary>
	/// A thing pressed (the mouse button down on it, before it is taken): a low, short click, as the plate sinks (40 ms).
	/// The taking itself is the flow's <c>take</c>.
	/// </summary>
	public void Press(Thing thing)
	{
		if (Quiet)
			return;
		pending = null;
		voiceGain = Repeat("press") * TouchLevel();
		if (thing is Thing.Card or Thing.Pack)
			BrushStroke(3140, 1200, 0.039, 0.091, crest: 0.25, grain: 205);
		Knock(thing switch { Thing.Door => "caisse", Thing.Relic => "bomb", _ => "hero" }, 0.077);
		Noise(sfx, 0.006, ft: "lowpass", f: 1350, a: 0.001, d: 0.029, v: 0.162);
		voiceGain = 1;
	}

	/// <summary>The cues of feel's moments and the menus' slabs, by name.</summary>
	void TouchCue(string name, int n)
	{
		switch (name)
		{
			case "slab_down":
				// A menu slab pressed: it sinks 1 px in n ms (40): the wooden key's knock as it bottoms, on a felt pad.
				slabDownAt = Now;
				Knock("hero", 0.09, Math.Clamp(n, 0, 60) / 1000.0 * 0.5, 0.4);
				Noise(sfx, ft: "lowpass", f: 800, a: 0.002, d: 0.025, v: 0.04);
				break;
			case "aim_lock":
				// Do not ring the hit ladder over a preview.
				pending = null;
				voiceGain *= TouchLevel();
				Noise(sfx, f: 3100 * Rnd(0.94, 1.06), a: 0.001, d: 0.017, v: 0.079);
				Noise(sfx, 0.03, f: 1850, a: 0.001, d: 0.024, v: 0.059);
				break;
			case "cell_press":
				// The cell sinks 1 px before the step or the cast, whose own sound follows at once: a stone's soft give only.
				Noise(sfx, ft: "lowpass", f: 700, a: 0.002, d: 0.03, v: n > 0 ? 0.035 : 0.02);
				break;
			case "slowmo":
				// A peak hit's slow motion (300 ms at 0.4 after the hit-stop): the music's breath held low and a falling sub.
				breathAt = Now;
				breathDepth = Math.Max(breathDepth, 0.9);
				Tone(sfx, f: 120, f2: 45, a: 0.01, d: 0.3, v: 0.18);
				Noise(sfx, ft: "lowpass", f: 1200, f2: 200, a: 0.02, d: 0.28, v: 0.05);
				break;
			case "whoosh":
				// A ranged spell's trail (60–90 ms, n = its flight in ms): a short, rising air cut that lands with the hit.
				var fly = Math.Clamp(n > 0 ? n / 1000.0 : 0.075, 0.04, 0.2);
				Noise(sfx, f: 1600 * Rnd(0.9, 1.1), f2: 4200, q: 1.3, a: fly * 0.8, d: 0.03, v: 0.06);
				break;
			case "rare_slowmo":
				// A high tier's charge before it lands (the flow's wait, n ms; the deal's flight follows): drawn in.
				Charge(n);
				break;
			case "skip" or "hurry":
				// A click hurries a rarity's moment (the flow): its charge or its moment fades out in 80 ms.
				Hurry();
				break;
			case "undo":
				// A reversed step under the reforming silhouette, 140 ms.
				BrushStroke(2320, 500, 0.14, 0.139, crest: 0.82, spread: -0.36);
				Knock("hero", 0.07, 0.14, 0.2);
				break;
		}
	}
}
