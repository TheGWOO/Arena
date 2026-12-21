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
	/// left to right; <paramref name="rare"/> (0 common, 1 rare, 2 above) adds a glint; <paramref name="who"/> names a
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
				// A card's edge brushed: a papery flick, its brightness by variant, and a felt tick.
				Noise(sfx, f: (2600 + 700 * v) * up, f2: (3800 + 500 * v) * up, q: 1.6, a: 0.003, d: 0.022, v: 0.08);
				Tone(sfx, 0.004, f: (1500 + 120 * v) * up, a: 0.001, d: 0.018, v: 0.022);
				break;
			case Thing.Relic:
				// A trinket touched: a small, bright clink.
				Tone(sfx, f: (2350 + 160 * v) * up, a: 0.001, d: 0.12, v: 0.03);
				Tone(sfx, f: (2350 + 160 * v) * up * 2.76, a: 0.001, d: 0.05, v: 0.012);
				Noise(sfx, f: 7000, q: 2, a: 0.001, d: 0.006, v: 0.025);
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
		if (rare > 0)
			Glint(rare, 0.35, 0.02);
	}

	/// <summary>A figurine aimed at: its knock and a muted mallet on the chord; a lethal aim adds a low fifth.</summary>
	void AimNow(string? who, bool lethal)
	{
		Knock(who, 0.06, 0, 0.2);
		Mallet(LadderF(2), 0.035, 0.008);
		if (lethal)
			Lute(tones, LadderF(0) / 2, tones.Now + 0.03, 0.1, false);
	}

	/// <summary>
	/// A thing lifted from the table (a card picked up, a token taken). <paramref name="slot"/> and
	/// <paramref name="rare"/> as for <see cref="Hover"/>.
	/// </summary>
	public void Lift(Thing thing, int slot = 0, int rare = 0, string? who = null)
	{
		if (Quiet)
			return;
		pending = null;
		voiceGain = Repeat("lift") * TouchLevel();
		var up = SlotUp(slot) * Rnd(0.97, 1.03);
		switch (thing)
		{
			case Thing.Card or Thing.Pack or Thing.Door:
				// Unstuck from the felt, then a rising swish.
				Noise(sfx, ft: "lowpass", f: 900, a: 0.002, d: 0.02, v: 0.05);
				Noise(sfx, 0.01, f: 1300 * up, f2: 3000 * up, q: 1.1, a: 0.03, d: 0.05, v: 0.06);
				break;
			case Thing.Relic or Thing.Token:
				Knock(thing == Thing.Relic ? "bomb" : "lanceur", 0.06, 0, 0.3);
				Noise(sfx, 0.01, f: 1800 * up, f2: 3600 * up, q: 1.2, a: 0.025, d: 0.04, v: 0.04);
				break;
			default:
				Knock(who, 0.08, 0, 0.3);
				break;
		}
		MusicBoxTone(LadderF(4 + Math.Clamp(slot, 0, 6)) * 2, 0.025, 0.02);
		if (rare > 0)
			Glint(rare, 0.6, 0.04);
		voiceGain = 1;
	}

	/// <summary>
	/// A thing set down: <paramref name="placed"/> where it goes (a slot, the bar: a clack and a lute note of the
	/// chord), or back where it was (a softer slap, no note).
	/// </summary>
	public void Drop(Thing thing, int slot = 0, int rare = 0, bool placed = true, string? who = null)
	{
		if (Quiet)
			return;
		voiceGain = Repeat("drop") * TouchLevel();
		var v = placed ? 1 : 0.6;
		switch (thing)
		{
			case Thing.Card or Thing.Pack or Thing.Door:
				// A card slapped flat onto felt: a soft air push and a tap.
				Noise(sfx, ft: "lowpass", f: 1400, f2: 400, a: 0.002, d: 0.05, v: 0.09 * v);
				Knock("dummy", 0.07 * v, 0.004);
				break;
			case Thing.Relic or Thing.Token:
				Knock(thing == Thing.Relic ? "bomb" : "lanceur", 0.1 * v, 0, 0.5);
				Knock(thing == Thing.Relic ? "bomb" : "lanceur", 0.04 * v, 0.045);
				break;
			default:
				Knock(who, 0.14 * v, 0, 0.6);
				Knock(who, 0.05 * v, 0.05);
				break;
		}
		if (placed)
			Lute(tones, LadderF(2 + Math.Clamp(slot, 0, 6)), tones.Now + 0.01, 0.13, false);
		if (placed && rare > 0)
			Glint(rare, 0.7, 0.03);
		voiceGain = 1;
	}

	/// <summary>
	/// A thing pressed (the mouse button down on it, before it is taken): a low, short click, as the plate sinks (40 ms).
	/// The taking itself is the flow's <c>take</c>.
	/// </summary>
	public void Press(Thing thing, int rare = 0)
	{
		if (Quiet)
			return;
		pending = null;
		voiceGain = Repeat("press") * TouchLevel();
		var low = thing is Thing.Door ? 0.8 : 1;
		Tone(sfx, f: 520 * low * Rnd(0.97, 1.03), f2: 380 * low, a: 0.001, d: 0.035, v: 0.07);
		Noise(sfx, ft: "lowpass", f: 1500, a: 0.001, d: 0.012, v: 0.06);
		voiceGain = 1;
	}

	/// <summary>
	/// A rare thing shows itself (it lands dealt, a pack opens): its glint, at once, spread along the plate's light
	/// sweep (420 ms). 1: three music-box tines up the chord and a breath of sparkle; 2: five tines, a bell, a longer tail.
	/// </summary>
	public void Rare(int rare)
	{
		if (Quiet || rare <= 0)
			return;
		voiceGain = Repeat("rare") * (Now < foregroundUntil ? 0.5 : 1);
		Glint(rare, 1, 0, 0.38);
		voiceGain = 1;
	}

	/// <summary>
	/// The rarity's glint, at a level (<paramref name="v"/>, 0 to 1), a delay and a span in seconds (its tines spread
	/// across it: short on a hover, the light sweep's length on a reveal).
	/// </summary>
	void Glint(int rare, double v, double at, double span = 0.1)
	{
		var tines = rare >= 2 ? 5 : 3;
		var top = rare >= 2 ? 9 : 7;
		for (var i = 0; i < tines; i++)
			MusicBoxTone(LadderF(top + i) * 2, 0.03 * v * (1 - 0.1 * i), at + i * span / tines * Rnd(0.9, 1.1));
		Noise(sfx, at, ft: "highpass", f: 6000, f2: 9000, a: span * 0.4, d: span * 0.6 + 0.1 * rare, v: 0.02 * v);
		if (rare >= 2)
			Glock(LadderF(top + tines) * 2, 0.04 * v, at + span + 0.02, 0.9);
	}

	/// <summary>
	/// The small generic cues for feel's new feedback (cues that need no sound of their own yet): <c>pop</c> (a thing
	/// appears or bounces, n = size 0–2), <c>swish</c> (a thing flies, n = its flight in ms), <c>thud</c> (a weight
	/// lands or the screen shakes, n = 1–3), <c>tick</c> (a counter steps, n = the step, climbing the chord).
	/// </summary>
	void TouchCue(string name, int n)
	{
		switch (name)
		{
			case "pop":
				var s = Math.Clamp(n, 0, 2);
				Tone(sfx, type: "sine", f: 520 * Rnd(0.95, 1.05) / (1 + 0.3 * s), f2: 880 / (1 + 0.3 * s), a: 0.002, d: 0.05 + 0.02 * s, v: 0.05 + 0.02 * s);
				Noise(sfx, f: 2500, q: 1.5, a: 0.001, d: 0.008, v: 0.03);
				break;
			case "swish":
				var d = Math.Clamp(n > 0 ? n / 1000.0 : 0.15, 0.05, 0.6);
				Noise(sfx, f: 900 * Rnd(0.9, 1.1), f2: 2600, q: 1, a: d * 0.6, d: d * 0.4, v: 0.05);
				break;
			case "thud":
				var w = Math.Clamp(n, 1, 3);
				Tone(sfx, f: 110, f2: 50, a: 0.003, d: 0.12 + 0.05 * w, v: 0.12 * w);
				Noise(sfx, ft: "lowpass", f: 600, f2: 200, a: 0.002, d: 0.08, v: 0.08 * w);
				break;
			case "tick":
				Tone(sfx, f: 1600 * Rnd(0.98, 1.02), a: 0.001, d: 0.012, v: 0.03);
				MusicBoxTone(LadderF(3 + Math.Clamp(n, 0, 12)) * 2, 0.018);
				break;

			// ---- feel's cues, by its names (feel's moments, lot 1 and 2, and the menus' slabs) ----
			case "slab_down":
				// A menu slab pressed: it sinks 1 px in n ms (40): the wooden key's knock as it bottoms, on a felt pad.
				slabDownAt = Now;
				Knock("hero", 0.09, Math.Clamp(n, 0, 60) / 1000.0 * 0.5, 0.4);
				Noise(sfx, ft: "lowpass", f: 800, a: 0.002, d: 0.025, v: 0.04);
				break;
			case "figure_hover":
				// n: 0 the hero, 1 an enemy (no sprite named: a wooden knock). Hover(Thing.Figurine, who: kind) is better.
				Hover(Thing.Figurine, who: n == 0 ? "hero" : null);
				break;
			case "aim_lock":
				// The gold brackets close on a cell (90 ms): a dry metal click; n = 1, a unit stands there: a muted mallet.
				// Aim(who, lethal) is better: the figurine's own material.
				pending = null;
				voiceGain *= TouchLevel();
				Tone(sfx, f: 3100 * Rnd(0.97, 1.03), a: 0.001, d: 0.03, v: 0.03);
				Tone(sfx, 0.05, f: 4200 * Rnd(0.97, 1.03), a: 0.001, d: 0.025, v: 0.025);
				if (n > 0)
					Mallet(LadderF(2), 0.03, 0.06);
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
			case "undo":
				// The hero forms again on the key (140 ms, from a ghost): a reversed shimmer, two tines falling, a soft
				// knock as it stands.
				Noise(sfx, ft: "highpass", f: 5000, f2: 2000, a: 0.11, d: 0.03, v: 0.03);
				MusicBoxTone(LadderF(9) * 2, 0.02, 0.0);
				MusicBoxTone(LadderF(7) * 2, 0.02, 0.06);
				Knock("hero", 0.07, 0.14, 0.2);
				break;
		}
	}
}
