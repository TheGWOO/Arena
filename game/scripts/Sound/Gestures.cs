namespace Arena.Game.Sound;

/// <summary>The hand, the ink and the weight under a struck tile. See docs/design/gestures.md.</summary>
sealed partial class SoundEngine
{
	double collisionAt = -9, hitAt = -9, passAt = -9;
	bool heel;

	void BrushStroke(double from, double to, double length, double volume, double at = 0, double crest = 0.4,
		double spread = 0, double grain = 105, double q = 1.1, Synth? into = null)
	{
		var bus = into ?? sfx;
		var start = bus.Now + at;
		bus.Add(new Brush(noise, rnd.Next(noise.Length), Rate, from * Rnd(0.9, 1.1), to * Rnd(0.93, 1.07),
			crest, volume * voiceGain, spread, grain * Rnd(0.86, 1.14), q)
		{
			Start = start,
			End = start + length,
		});
	}

	/// <summary>Weight arriving under a tile. The head bends fast, the body drops slowly through the tail.</summary>
	void Weight(double hz, double v, double span, double at = 0, Synth? into = null)
	{
		var bus = into ?? sfx;
		var t = bus.Now + at;
		var f = hz * Rnd(0.96, 1.04);
		bus.Add(new ToneVoice
		{
			Start = t, End = t + span, Type = "sine",
			F = new Param(f * 2.45).Set(f * 2.45, t).Exp(f, t + 0.014).Exp(f * 0.72, t + span),
			Gain = new Param(0).Set(0, t).Exp(v * voiceGain, t + 0.0016).Exp(v * voiceGain * 0.42, t + span * 0.24)
				.Exp(0.00005, t + span),
		});
	}

	/// <summary>Feet contact the floor with the soft edge of the base. The shell can ring when struck.</summary>
	void Foot(string? who, double at = 0, bool running = false)
	{
		heel = !heel;
		var (_, size) = Foley.Of(who);
		var pitch = (heel ? 0.94 : 1.08) / Math.Sqrt(size);
		var level = (running ? 1.25 : who == null ? 1.0 : 0.79) * Rnd(0.87, 1.12);
		BrushStroke(3400, 750, 0.045, 0.12 * level, at, 0.16, heel ? 0.2 : -0.2);
		Tone(sfx, at + 0.005, f: 385 * pitch, f2: 295 * pitch, a: 0.001, d: 0.067, v: 0.093 * level);
		Noise(sfx, at + 0.006, "lowpass", 1350 * pitch, a: 0.001, d: 0.084, v: 0.21 * level);
		if (!running)
		{
			// A soft heel-to-toe weight shift, below the page's register.
			Weight(128 * pitch, 0.101 * level, 0.069, at + 0.009);
			Noise(sfx, at + 0.042, "lowpass", 1100 * pitch, a: 0.002, d: 0.048, v: 0.12 * level);
		}
		if (running)
			Weight(102 * pitch, 0.18, 0.08, at + 0.006);
	}

	/// <summary>One page drawn across the board. Even a warned pass has no scoring note.</summary>
	void Pass(bool risk = false, bool lethal = false)
	{
		passAt = Now;
		pending = null;
		BrushStroke(2000, 470, 0.27, 0.16, crest: 0.32, spread: 0.56, grain: 52);
		BrushStroke(4400, 940, 0.13, 0.057, 0.021, 0.64, 0.4, 240);
		if (!risk)
			return;
		BrushStroke(740, 180, 0.33, lethal ? 0.63 : 0.41, crest: 0.24, grain: 32, q: 1.8);
		if (lethal)
		{
			Weight(60, 0.25, 0.21, 0.16);
			Weight(56, 0.17, 0.19, 0.32);
		}
	}

	/// <summary>A turn's sum, already heard on the casts. Give the ink a soft landing.</summary>
	void Tally(int tier)
	{
		var up = Math.Clamp(tier, 0, 3);
		BrushStroke(770, 380, 0.11, 0.15 + 0.03 * up, crest: 0.28);
		Noise(sfx, 0.026, "lowpass", 580, a: 0.005, d: 0.17, v: 0.17 + 0.05 * up);
	}

	void Collision(string? who, string? other)
	{
		Foreground(0.35);
		collisionAt = Now;
		Knock(who, 0.23, hard: 0.7);
		Knock(other ?? "wall", 0.35, 0.049, 1);
		BrushStroke(1500, 350, 0.13, 0.29, 0.012, 0.25, -0.35);
		BrushStroke(4300, 1800, 0.068, 0.21, 0.032, 0.14, 0.38, 228);
		Weight(78, Now - hitAt < 0.085 ? 0.19 : 0.42, 0.22, 0.027);
		Breath(3);
	}

	void Wound()
	{
		Foreground(0.45);
		// A collapsing, two-stage pressure. Keep a rough midrange layer for small speakers.
		Weight(98, 0.41, 0.17);
		Weight(69, 0.28, 0.24, 0.137);
		BrushStroke(1780, 220, 0.18, 0.41, crest: 0.09, grain: 37, q: 1.6);
		BrushStroke(830, 160, 0.28, 0.28, 0.045, 0.22, grain: 45, q: 2);
		// The hero loses breath. A short voiced exhale closes from an open vowel into the chest.
		var pitch = Rnd(144, 179);
		for (var i = 1; i <= 9; i++)
		{
			var v = i switch { 1 => 0.108, 2 => 0.077, 3 or 4 => 0.105, 7 => 0.051, _ => 0.022 };
			Tone(sfx, 0.035, f: pitch * i, f2: pitch * i * 0.53, a: 0.033, d: 0.39, v: v);
		}
		BrushStroke(1300, 640, 0.21, 0.147, 0.045, 0.17, grain: 121, q: 3.9);
		BrushStroke(3200, 970, 0.29, 0.049, 0.06, 0.19, grain: 78);
		Breath(3);
	}

	void Place(string? what)
	{
		switch (what)
		{
			case "rune":
				BrushStroke(530, 2200, 0.18, 0.16, crest: 0.6, spread: -0.35);
				Tone(tones, f: LadderF(3), a: 0.045, d: 0.4, v: 0.061);
				break;
			case "bomb":
				// The prop drops for 160 ms before it hits the tile.
				BrushStroke(1770, 300, 0.16, 0.085, crest: 0.6);
				Knock("bomb", 0.14, 0.16);
				Weight(129, 0.17, 0.105, 0.16);
				break;
			default:
				Knock("rock", 0.2, hard: 0.6);
				Weight(91, 0.28, 0.14);
				BrushStroke(2140, 740, 0.17, 0.14, crest: 0.08, grain: 191);
				break;
		}
	}

	void Relic(int stacks = 0)
	{
		// The metal catch spins up and stops. A growing relic keeps a tuned after-ring.
		var growth = Math.Clamp(stacks, 0, 8);
		var at = 0.0;
		for (var i = 0; i < 3; i++)
		{
			Noise(sfx, at, f: 4800 - i * 780, q: 2.1, a: 0.001, d: 0.022, v: 0.15);
			Tone(sfx, at, f: 1520 + i * 260, a: 0.001, d: 0.042, v: 0.047);
			at += (0.046 - i * 0.013) * Rnd(0.91, 1.09);
		}
		BrushStroke(1150, 3500, 0.108, 0.094, crest: 0.52, spread: 0.25, q: 3.2);
		var ring = LadderF(3);
		Tone(tones, 0.032, f: ring * 2.01, a: 0.009, d: 0.21, v: 0.049);
		Tone(tones, 0.082, f: ring, a: 0.014, d: 0.42, v: 0.079);
		if (growth > 0)
		{
			var f = LadderF(3 + growth);
			Tone(tones, at, f: f, a: 0.014, d: 0.58, v: 0.068);
			Tone(tones, at, f: f * 2.003, a: 0.021, d: 0.31, v: 0.026);
		}
	}

	void Resource(string? stat)
	{
		var f = LadderF(stat switch { "Hp" => 1, "Mp" => 3, _ => 5 });
		BrushStroke(400, 1800, 0.19, 0.16, crest: 0.62, spread: 0.25, q: 1.6);
		Tone(tones, f: f * 0.928, f2: f, a: 0.067, d: 0.044, v: 0.046);
		Tone(tones, 0.077, f: f, a: 0.014, d: 0.38, v: 0.052);
	}

	void Coins()
	{
		for (var k = 0; k < 3; k++)
		{
			var at = k * Rnd(0.027, 0.036);
			Noise(sfx, at, f: 4600, d: 0.032, v: 0.088);
			Tone(sfx, at, f: Rnd(1440, 1850), a: 0.001, d: 0.052, v: 0.054);
		}
		MusicBoxTone(LadderF(7), 0.045, 0.072);
	}

	/// <summary>The tape takes the harmony down. A last thread of friction follows it into silence.</summary>
	void Defeat()
	{
		tapeStopAt = Now;
		BrushStroke(1600, 160, 0.71, 0.049, crest: 0.26, spread: -0.34, grain: 43);
		BrushStroke(540, 120, 0.85, 0.124, crest: 0.36, grain: 23, q: 2.4);
		Knock("dummy", 0.125, 0.51);
		Weight(69, 0.19, 0.4, 0.51);
	}
}
