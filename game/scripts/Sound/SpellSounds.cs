namespace Arena.Game.Sound;

/// <summary>
/// A spell's preparation fits the existing lunge. Use the picture on the print for colour, and
/// the effect as the family fallback for new content. Travel and contact follow on their own events.
/// </summary>
sealed partial class SoundEngine
{
	void CastSound(string? spell, string? effect, int windupMs)
	{
		var span = Math.Clamp(windupMs > 0 ? windupMs : 85, 40, 200) / 1000.0;
		Foreground(span);
		switch (spell)
		{
			case "grappin" or "harpon" or "etau":
				Tension(spell == "harpon" ? 6 : 4, 0.079, 0.165, 0.012);
				Reel(span, spell == "harpon");
				break;
			case "entaille" or "estoc" or "tourbillon" or "moulinet":
				var round = spell is "moulinet" or "tourbillon";
				var edge = spell switch { "estoc" => 1.28, "tourbillon" => 0.73, "moulinet" => 0.88, _ => 1 };
				BrushStroke(780 * edge, 4550 * edge, span, 0.23, crest: 0.65, spread: 0.64);
				BrushStroke(1880, 340, span * 0.7, 0.18, span * 0.3, 0.58, 0.28);
				if (round)
					BrushStroke(4600, 610, span, 0.18, span * 0.64, 0.45, -0.62);
				else
					Noise(sfx, span * 0.49, f: 4200 * edge, q: 4, d: 0.086, v: 0.15);
				Tension(spell == "estoc" ? 9 : 7, 0.063, 0.23, span * 0.34);
				break;
			case "javelot" or "carreau" or "percee":
				// Bowstring, a tightly stopped harmonic, and the finger leaving the cord.
				var f = LadderF(spell switch { "carreau" => 2, "percee" => 3, _ => 0 });
				Tone(sfx, f: f * 1.032, f2: f, a: 0.003, d: 0.184, v: 0.133);
				Tone(sfx, 0.006, f: f * 3.04, f2: f * 2.96, a: 0.001, d: 0.145, v: 0.079);
				BrushStroke(820, 3200, span, 0.156, crest: 0.42, spread: -0.45, grain: 221);
				if (spell == "carreau")
					Knock("caisse", 0.07, 0.01);
				break;
			case "flair" or "hallali":
				Tension(spell == "hallali" ? 5 : 6, 0.071, 0.25, 0.018);
				BrushStroke(710, 2800, span, 0.24, crest: 0.72, grain: 40, q: 4);
				BrushStroke(1470, 3900, span, 0.11, crest: 0.49, spread: -0.3);
				if (spell == "hallali")
					BrushStroke(460, 1100, span, 0.34, crest: 0.45, q: 3.1);
				break;
			case "glas" or "entrave" or "retour":
				// Rewind the escapement on Retour.
				for (var i = 0; i < 3; i++)
				{
					var k = spell == "retour" ? 2 - i : i;
					Tone(sfx, i * span * 0.34, f: 2200 - k * 430, a: 0.001, d: 0.042, v: 0.067);
					Noise(sfx, i * span * 0.34, f: 3200, d: 0.01, v: 0.166);
				}
				BrushStroke(2250, 400, span, 0.132, crest: 0.67, spread: -0.34);
				break;
			case "feinte" or "echange" or "ombre" or "appat":
				Tone(tones, f: LadderF(2) / 2, a: span * 0.76, d: 0.117, v: 0.103);
				BrushStroke(3200, 440, span, 0.22, crest: 0.8, spread: -0.44, grain: 73);
				if (spell != "ombre")
					BrushStroke(820, 2400, span * 0.64, 0.123, spread: 0.48);
				break;
			case "mortier" or "petard" or "amorce" or "bombe":
				BrushStroke(1540, 5300, span, 0.115, crest: 0.45, grain: 350);
				for (var t = 0.0; t < span; t += Rnd(0.008, 0.018))
					Noise(sfx, t, f: Rnd(2000, 6100), q: 1.8, a: 0.0007, d: 0.025, v: Rnd(0.11, 0.26));
				if (spell == "mortier")
					BrushStroke(720, 210, span, 0.37, crest: 0.61, q: 1.9);
				break;
			case "fracas" or "rempart" or "eclat":
				Tension(1, 0.087, 0.26, 0.016);
				BrushStroke(860, 290, span, 0.38, crest: 0.65, grain: 61);
				for (var g = Rnd(0, 0.01); g < span; g += Rnd(0.013, 0.027))
					Noise(sfx, g, f: Rnd(1400, 3000), a: 0.0008, d: 0.025, v: 0.135);
				break;
			default:
				switch (effect)
				{
					case "Push":
						Tone(sfx, f: 181, f2: 410, a: 0.003, d: span * 1.52, v: 0.123);
						var size = spell switch { "onde" => 0.62, "poussee" => 0.84, _ => 1 };
						BrushStroke(580 * size, 1300 * size, span, 0.3, crest: 0.7, grain: 46);
						BrushStroke(220 * size, 850 * size, span, 0.35, crest: 0.6, spread: 0.22, q: 2);
						break;
					case "Pull":
						Reel(span, false);
						break;
					case "Bleed" or "Drain" or "Rage":
						Tone(sfx, f: 131, f2: 251, a: 0.026, d: span * 1.32, v: 0.15);
						BrushStroke(380, 1150, span, 0.32, crest: 0.77, grain: 30, q: 2.4);
						BrushStroke(1130, 180, span, 0.24, crest: 0.22, spread: 0.23);
						break;
					default:
						BrushStroke(840, 2900, span, 0.19, crest: 0.63, spread: 0.32);
						break;
				}
				break;
		}
	}

	// A flexible edge speaks just behind the air and settles onto the band's chord.
	void Tension(int step, double v, double span, double at)
	{
		var f = LadderF(step);
		var t = tones.Now + at;
		tones.Add(new ToneVoice
		{
			Start = t, End = t + span, Type = "sine",
			F = new Param(f).Set(f * 0.84, t).Exp(f, t + 0.027),
			Gain = new Param(0).Set(0, t).Exp(v * voiceGain, t + 0.009).Exp(0.00005, t + span),
		});
		Tone(tones, at, f: f * 2.03, a: 0.003, d: span * 0.48, v: 0.39 * v);
	}

	void Reel(double span, bool barbed)
	{
		for (var i = 0; i < 4; i++)
		{
			var at = i * (0.34 - 0.035 * i) * span;
			Noise(sfx, at, f: 2200 + 300 * i, a: 0.001, d: 0.027, v: 0.16);
			Tone(sfx, at, f: 810 + i * (barbed ? 350 : 180), a: 0.001, d: 0.041, v: 0.072);
		}
		BrushStroke(430, 2250, span, 0.16, crest: 0.78, spread: -0.32);
	}
}
