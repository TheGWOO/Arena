namespace Arena.Game.Sound;

/// <summary>A thing's rarity as the sound hears it (sound design, Rarity): the core's tiers, 0 common to 3 legendary.</summary>
static class Rarity
{
	public const int Common = 0, Uncommon = 1, Rare = 2, Legendary = 3;

	/// <summary>A tier's name (the plates', the content's) as a level; an unknown name is common.</summary>
	public static int Of(string name) => name.ToLowerInvariant() switch
	{
		"uncommon" => Uncommon,
		"rare" => Rare,
		"legendary" => Legendary,
		_ => Common,
	};
}

/// <summary>
/// The rarities' sounds (sound design, Rarity): a ladder of arrivals, from nothing for a common thing to a short
/// moment for the top tier, each a step richer, all on the chord the music is playing. They strike as the plate's
/// light does (its Reveal), so the flash and the sound land together. All numbers are prototype defaults.
/// </summary>
sealed partial class SoundEngine
{
	/// <summary>The rare plate's gold sweep (Tactile.RevealMs, 520 ms), a little shorter: the tines run along it.</summary>
	const double RevealSpan = 0.46;

	/// <summary>The legendary plate's white flash, after its arrival starts (Tactile.LegendaryPeakMs): the moment's accent.</summary>
	const double LegendaryPeak = 0.12;

	/// <summary>Until when the top tier's moment plays; another top arrival meanwhile sounds gilt (<see cref="Gilt"/>).</summary>
	double momentUntil = -9;

	/// <summary>Until when a click's hurry holds: a legendary landing hurried sounds gilt, as short as its light.</summary>
	double hurriedUntil = -9;

	/// <summary>The deal's flight after a charge (Kit.DealMs): the card lands this long after its wait ends.</summary>
	const double DealSpan = 0.18;

	/// <summary>A high tier's charge (the flow's wait): from when, until the landing, and how far the music holds its breath.</summary>
	double chargeAt = -9, chargeUntil = -9, chargeDepth;

	/// <summary>When a click cut the moment: its bus fades out in 80 ms, then its voices are dropped.</summary>
	double shineCutAt = -9;

	/// <summary>
	/// A thing shows its rarity (it lands dealt, a pack opens), at <paramref name="level"/> (<see cref="Rarity"/>).
	/// Common: nothing (its deal already sounds). Uncommon: one tine. Rare: a soft thump and a bell, three tines along
	/// the gold sweep and a breath of sparkle. Legendary: the moment (<see cref="Moment"/>), about 1.4 s, that a click
	/// cuts. Rare and legendary are drawn in before they land (<see cref="Charge"/>).
	/// </summary>
	public void Rare(int level)
	{
		if (Quiet || level <= Rarity.Common)
			return;
		voiceGain = Repeat("rare") * (Now < foregroundUntil ? 0.5 : 1);
		switch (Math.Min(level, Rarity.Legendary))
		{
			case Rarity.Uncommon:
				// The silver sweep (350 ms): one tine, a breath of air along it.
				Glint(Rarity.Uncommon, 1.48, 0.012, 0.28);
				Tone(tones, 0.092, f: LadderF(5) / 2, a: 0.019, d: 0.23, v: 0.057);
				break;
			case Rarity.Rare:
				// The gold sweep (520 ms) after its ring: a soft thump, a bell, three tines along it.
				Weight(105, 0.134, 0.177);
				Glock(LadderF(5), 0.071, 0, 0.7);
				Glint(Rarity.Rare, 1.4, 0.02, RevealSpan);
				break;
			default:
				if (Now < momentUntil || Now < hurriedUntil)
					Gilt();
				else
					Moment();
				break;
		}
		voiceGain = 1;
	}

	/// <summary>
	/// The rarity's glint: music-box tines climbing the chord from a height that rises with the level, at a level
	/// (<paramref name="v"/>, 0 to 1), a delay and a span in seconds (short on a hover, the light's sweep on a
	/// reveal), with a breath of sparkle. <paramref name="tines"/> overrides how many (1, 3, 6 by level).
	/// </summary>
	void Glint(int level, double v, double at, double span = 0.1, int tines = -1)
	{
		if (tines < 0)
			tines = level switch { <= Rarity.Uncommon => 1, Rarity.Rare => 3, _ => 6 };
		var top = 4 + level;
		for (var i = 0; i < tines; i++)
		{
			var x = (double)i / tines;
			var delay = at + (0.32 * x + 0.68 * x * x) * span;
			var f = LadderF(top + i);
			var intensity = v * (1 - 0.074 * i);
			Tone(tones, delay, f: f, a: 0.009, d: 0.46, v: 0.039 * intensity);
			Tone(tones, delay + 0.003, f: f * 2.013, a: 0.006, d: 0.22, v: 0.012 * intensity);
		}
		BrushStroke(2110, 5320, span, 0.035 * v, at, 0.41, 0.56, 307);
	}

	/// <summary>
	/// A legendary's lighter form, for a second one while the moment plays or one hurried by a click: a felt thump and
	/// two bells with the light, five tines along it, a bell, a lute fifth.
	/// </summary>
	void Gilt()
	{
		Weight(89, 0.207, 0.21);
		Glock(LadderF(5), 0.065, 0, 0.8);
		Glock(LadderF(7), 0.043, 0.012, 0.8);
		Glint(Rarity.Legendary, 1, 0.03, RevealSpan, 5);
		Strum(3, 0.02, 0.095, 0.023);
		stampAt = Now;
		stampDepth = 0.08;
		Foreground(0.5);
	}

	/// <summary>
	/// The top tier's moment (about 1.4 s, the plate's arrival 900 ms), in the theme's harmony: a breath of air rising
	/// to the flash (120 ms in); with it, a deep felt thump, a chord of bells
	/// and a bright lute strum over a warm swell, while the music bows; then, on the music's next pulse, three bells
	/// climb the chord (the theme's own leap, as the splash's signature) and the last one shimmers in a roll of tines,
	/// while the music opens around it and its tune steps aside. A click (<c>hurry</c>) fades it out in 80 ms.
	/// </summary>
	void Moment()
	{
		const double p = LegendaryPeak;
		var first = Grid(p + 0.14);
		var end = first + 2 * Eighth + 0.9;
		momentUntil = Now + end;
		shineCutAt = -9;
		Foreground(end);
		// The breath in, as the plate gathers its light; then the accent, with the flash.
		BrushStroke(1650, 4300, p, 0.11, crest: 0.73, spread: 0.52, into: shine);
		Weight(64, 0.38, 0.382, p, shine);
		BrushStroke(4520, 720, 0.59, 0.136, p, 0.11, -0.46, 187, into: shine);
		for (var k = 0; k < 3; k++)
			Glock(LadderF(3 + 2 * k), 0.051, p + 0.014 * k, 0.71, shine);
		Strum(5, p + 0.022, 0.119, 0.016, into: shine);
		Swell(p + 0.02, end - p - 0.5);
		// On the pulse: the leap up the chord, the last bell held in a roll.
		var held = 0.0;
		for (var i = 0; i < 3; i++)
		{
			// A pickup can straddle a bar or the second pulse of a split chord.
			var notes = Climb(ChordAt(tape.Time + first + i * Eighth), 3);
			var f = St(D4, notes[i]);
			held = f * 2;
			var last = i == notes.Count - 1;
			Glock(f, last ? 0.088 : 0.072, first + i * Eighth, last ? 1 : 0.8, shine);
			MusicBoxTone(f * 2, 0.018, first + i * Eighth + 0.004, shine);
		}
		for (var r = 1; r <= 4; r++)
			MusicBoxTone(r % 2 == 0 ? held : held / 2, 0.019 * (1 - r / 5.0), first + 2 * Eighth + 0.073 * r, shine);
		// The music bows to the light, then opens with the leap; its tune rests meanwhile.
		stampAt = Now + p;
		stampDepth = 0.22;
		liftAt = Now + first;
		liftDepth = 0.4;
		ClearLead(music.Now);
		phraseUntil = Math.Max(phraseUntil, tape.Time + first + 2 * Eighth + 0.5);
	}

	/// <summary>A warm swell of the chord an octave over the pad, rising in 0.3 s, held, then gone in 0.7 s.</summary>
	void Swell(double at, double hold)
	{
		var t = shine.Now + at;
		var (voicing, _) = ChordNow();
		var saws = new List<ToneVoice>();
		for (var k = 0; k < voicing.Length; k++)
		{
			foreach (var det in new[] { -8.0, 8.0 })
			{
				saws.Add(new ToneVoice
				{
					Type = "sawtooth", F = new Param(St(D4, voicing[k])), Gain = new Param(0.007 * voiceGain),
					Detune = det + Rnd(-2, 2), Panned = true, PanPos = k % 2 == 1 ? 0.4 : -0.4, Start = t, End = t + hold + 1,
				});
			}
		}
		var g = new Param(0.0001).Set(0.0001, t).Exp(1, t + 0.3).Set(1, t + hold).Exp(0.0001, t + hold + 0.7);
		shine.Add(new PadVoice { Saws = [.. saws], Gain = g, Cutoff = 2400, Rate = Rate, Start = t, End = t + hold + 1 });
	}

	/// <summary>
	/// <paramref name="count"/> tones of a chord climbing to its highest under D5 + a fifth, at least a minor third
	/// apart, as semitones above D4.
	/// </summary>
	static List<int> Climb((int[] Voicing, int Root) chord, int count)
	{
		var classes = new HashSet<int> { Mod(chord.Root) };
		foreach (var c in chord.Voicing)
			classes.Add(Mod(c));
		var picked = new List<int>();
		for (var n = 17; n >= 0 && picked.Count < count; n--)
		{
			if (classes.Contains(Mod(n)) && (picked.Count == 0 || picked[^1] - n >= 3))
				picked.Add(n);
		}
		picked.Reverse();
		return picked;
	}

	/// <summary>
	/// A high tier's charge (the flow's <c>rare_slowmo</c>, <paramref name="ms"/> of wait, then the deal's flight): the
	/// room darkens and light gathers at the card's place. The sound draws in with it: air rising to the landing, tines
	/// quickening up the chord (three for a rare's 170 ms, six for a legendary's 380), and for the legendary a low
	/// swell; the music darkens and holds its breath until the card lands.
	/// </summary>
	void Charge(int ms)
	{
		var span = Math.Clamp(ms, 0, 1000) / 1000.0 + DealSpan;
		var deep = Math.Clamp(ms / 380.0, 0, 1);
		chargeAt = Now;
		chargeUntil = Now + span;
		chargeDepth = 0.3 + 0.4 * deep;
		shineCutAt = -9;
		BrushStroke(620, 2970, span, 0.046 + 0.041 * deep, crest: 0.83, spread: -0.42, into: shine);
		var count = deep > 0.9 ? 6 : 3;
		for (var i = 0; i < count; i++)
		{
			var x = (i + 1.0) / (count + 1);
			Tone(shine, span * (1 - (1 - x) * (1 - x)), f: LadderF(3 + i), a: 0.021, d: 0.254, v: 0.013 + 0.003 * i);
		}
		if (deep > 0.9)
			Tone(shine, f: 55, f2: 82, a: span - 0.02, d: 0.06, v: 0.12);
	}

	/// <summary>How far the music holds its breath under a charge: rising to the landing, then let go in 0.12 s.</summary>
	double ChargeHold(double t)
	{
		if (t < chargeAt)
			return 0;
		if (t < chargeUntil)
			return chargeDepth * (t - chargeAt) / Math.Max(0.01, chargeUntil - chargeAt);
		return chargeDepth * Math.Exp(-(t - chargeUntil) / 0.04);
	}

	/// <summary>
	/// A click while a rarity's moment plays (the flow's <c>skip</c>): its charge or its moment fades out in 80 ms, the
	/// music lets its breath go and the tune comes back; a legendary landing hurried sounds gilt.
	/// </summary>
	void Hurry()
	{
		hurriedUntil = Now + 0.6;
		if (Now < chargeUntil)
			chargeUntil = Now;
		shineCutAt = Now;
		momentUntil = Now;
		phraseUntil = Math.Min(phraseUntil, tape.Time);
	}

	/// <summary>Renders the moment's bus into the tones, fading it out after a cut.</summary>
	void MixShine(int n)
	{
		shine.Render(shineL.AsSpan(0, n), shineR.AsSpan(0, n));
		var cut = shineCutAt > -9;
		for (var i = 0; i < n; i++)
		{
			var g = cut ? Math.Max(0, 1 - (Now - shineCutAt + (double)i / Rate) / 0.08) : 1;
			tonesL[i] += (float)(shineL[i] * g);
			tonesR[i] += (float)(shineR[i] * g);
		}
		if (cut && Now - shineCutAt >= 0.08)
		{
			shine.Clear();
			shineCutAt = -9;
		}
	}

	/// <summary>A rare thing hovered: a tine (a legendary, three), at a third of a reveal's level; plainer tiers are plain.</summary>
	void HoverShine(int level)
	{
		if (level < Rarity.Rare)
			return;
		Glint(level, 0.35, 0.02, 0.1, level >= Rarity.Legendary ? 3 : 1);
	}

	/// <summary>
	/// A thing taken lands in its slot (the kit's lift and flight, 260 ms, where its catch flashes): it glints by its
	/// rarity, and from rare up its flight's trail is heard.
	/// </summary>
	void TakeShine(int level)
	{
		if (level <= Rarity.Common)
			return;
		// From rare up, its trail of light in flight is heard as a thin, rising air.
		if (level >= Rarity.Rare)
			Noise(sfx, 0.06, ft: "highpass", f: 4000, f2: 8000, a: 0.18, d: 0.03, v: 0.012 * (level - 1));
		Glint(level, 0.7, 0.27, 0.12, Math.Min(level * 2 - 1, 5));
		if (level >= Rarity.Legendary)
		{
			Glock(LadderF(6), 0.058, 0.265, 0.8);
			Strum(4, 0.28, 0.08);
		}
	}
}
