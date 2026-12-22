namespace Arena.Game.Sound;

sealed partial class SoundEngine
{
	// The chord clock and every layer share the same origin. Publish a bar ahead for rewards.
	void Sequence(double now, double length)
	{
		if (next < 0)
			origin = next = now + 0.1;
		while (next < now + length + 0.065)
		{
			PlayStep(step, next);
			step++;
			next = origin + step * Eighth;
		}
	}

	void Publish(int i, double t)
	{
		var (voicing, root) = ChangeAt(i);
		chords.Add((t, voicing, root));
		if (chords.Count > 10)
			chords.RemoveAt(0);
	}

	void PlayStep(int i, double t)
	{
		var e = i % 6;
		var measure = i / 6;
		var part = measure / 8 % Form.Length;
		var bar = measure % 8;
		var pass = measure / (8 * Form.Length) % 3;

		if (e == 0)
		{
			if (i == 0)
				Publish(i, t);
			Publish(i + 6, t + 6 * Eighth);
		}

		layers = Moods.LayersOf(Context);
		var (keys, root) = ChangeAt(i);
		var heat = Context.Heard == Room.Fight ? Math.Clamp(Context.Heat, 0, 1) : 0;
		var air = part is 3 or 7;
		var intro = part == 0 && bar < 2;
		var less = air || intro;
		var full = part is 1 or 5 or 6;
		var turn = bar == 7 && part is not (1 or 5 or 7);
		var bed = layers.Pad * (intro ? 0.54 : 1);
		if (e == 0 && measure % 2 == 0 && !intro && layers.Air > 0)
		{
			var high = CommonTone(i);
			var v = 0.022 * layers.Air * (less ? 0.64 : 1);
			music.Add(new RibbonVoice(St(D4, high), v, Eighth * 6) { Start = t, End = t + Eighth * 12 });
		}
		if (e == 0 && bed > 0)
		{
			for (var j = 0; j < keys.Length; j++)
			{
				var stereo = (j % 2 == 0 ? -1 : 1) * 0.25;
				music.Add(new CloudVoice(St(D3, keys[j]), bed * 0.016, Eighth * 5.65, stereo)
					{ Start = t, End = t + 6 * Eighth + 0.41 });
			}
		}

		// The old six-note motion is folded into a thumb and an answering pair.
		// All voices in a chord strike together. The rests make the syncopation.
		var open = bar % 2 == 0;
		var chord = e == 0 || (open ? e == 3 : e is 2 or 4);
		if (chord && !(turn && e > 2))
		{
			var accent = e == 0 ? 1 : e == 3 ? 0.73 : 0.61;
			if (e > 0 && bar % 4 == 1 && !less)
				accent *= 0.86;
			var gate = Eighth * (e == 0 ? 0.81 : 0.55);
			var bite = (e == 0 ? 1.17 : 0.89) + heat * 0.34 + (bar == 3 ? 0.12 : 0);
			for (var j = 0; j < keys.Length; j++)
			{
				var gain = layers.Chords * accent * (j == 3 ? 0.77 : 1);
				Key(music, St(D3, keys[j]), t, gate, 0.048 * gain, (j - 1.5) * 0.29, bite);
			}
		}
		if (!chord && !(turn && e > 2) && layers.Pulse > 0 && !(air && e == 5))
		{
			var k = e switch { 1 => 1, 2 => 2, 3 => 3, 4 => 2, _ => 1 };
			var gain = layers.Pulse * (e == 2 ? 0.064 : 0.046);
			Key(music, St(D3, keys[k]), t, 0.14, gain, e < 3 ? -0.46 : 0.46, 0.97);
		}

		// On a return, let a dim reflection of the keyboard complete the beat.
		if (!turn && !less && (bar == 3 && e == 4 || bar == 5 && e == 2 || heat > 0.7 && e is 1 or 4))
		{
			var accent = layers.Pulse * (0.022 + 0.024 * heat);
			Key(music, St(D4, keys[1]), t + Eighth * 0.5, 0.086, accent, -0.51, 0.93);
			Key(music, St(D4, keys[0]), t + Eighth, 0.096, accent * 0.81, 0.44, 0.7);
		}

		var bass = layers.Bass * (intro ? 0.44 : 1) * (air && bar < 3 ? 0.65 : 1);
		if (bass > 0)
		{
			if (e == 0)
				Low(root, t, Eighth * (open ? 2.68 : 2.1), bass * 0.19);
			else if (e == 3 && !turn)
				Low(root + (open ? 7 : 12), t, Eighth * 1.44, bass * (open ? 0.135 : 0.09));
			else if (e == 5 && bar is 1 or 5 && !less)
				Low(root + 7, t, 0.14, bass * 0.081);
		}
		Beat(t, e, measure, less, turn, heat);

		// The tune can disappear without taking its rhythm, harmony or position with it.
		var present = part == 0 && bar < 4 || part == 4 && bar < 2 || full || part == 2 || air;
		var octave = (part == 2 && bar < 4 || part == 4 && bar < 2 && pass == 1) ? 12 : 0;
		if (!present || layers.Tune == 0 || t < phraseUntil)
			return;
		foreach (var note in BarAt(i).Tune)
		{
			if (note.At != e)
				continue;
			var level = layers.Tune * (air ? 0.72 : 1) * (note.Note + octave >= 7 ? 0.69 : 1);
			Solo(music, St(D4, note.Note + octave), t, note.Length * Eighth, 0.081 * level * note.Weight);
		}
	}

	static int CommonTone(int i)
	{
		var here = ChangeAt(i);
		var after = ChangeAt(i + 6);
		ReadOnlySpan<int> candidates = [7, 12, 10, 5, 14, 9, 3];
		foreach (var note in candidates)
		{
			if (Contains(here, note) && Contains(after, note))
				return note;
		}
		throw new InvalidOperationException("The upper line needs a common tone.");
	}

	void Beat(double t, int e, int measure, bool less, bool turn, double heat)
	{
		var pattern = measure % 4;
		var kit = layers.Kit * (less ? 0.54 : 1);
		var hats = layers.Air;
		if (kit > 0 && !(less && measure % 8 < 2))
		{
			if (e == 0)
				Kick(t, kit * 0.292);
			if (e == 2 && (pattern == 0 || heat > 0.53) && !less)
				Kick(t + Eighth * 0.5, kit * 0.129);
			if (!turn && (e == 4 && pattern == 1 || e == 5 && (pattern == 2 || heat > 0.48)))
				Kick(t, kit * 0.145);
			if (e == 3 && !turn && !(less && pattern == 1))
			{
				var strength = pattern switch { 2 => 0.124, 3 => 0.092, _ => 0.149 };
				Brush(t, kit * strength, pattern == 3);
			}
			if (e == 5 && !turn && (pattern == 3 || heat > 0.63))
				Brush(t + Eighth * 0.5, kit * 0.042);
		}
		if (hats > 0 && (!turn || e < 3) && !(less && e % 3 == 1))
		{
			var v = (e % 3 == 0 ? 0.099 : e % 3 == 1 ? 0.037 : 0.076) * hats;
			music.Add(NoiseV(t, "highpass", 5050, a: 0.004, d: e == 5 ? 0.295 : 0.166, v: v));
			if ((measure % 8 == 2 || measure % 8 == 0) && e == 0 && !less)
				music.Add(NoiseV(t, "highpass", 4150, a: 0.013, d: 1.07, v: 0.059 * hats));
			if ((heat > 0.46 || pattern == 2) && e % 3 == 2)
				music.Add(NoiseV(t + Eighth * 0.5, "highpass", 5700, a: 0.006, d: 0.087, v: v * (0.54 + heat * 0.5)));
		}
		if (layers.LowPulse > 0 && e is 0 or 3)
		{
			Kick(t, layers.LowPulse * (e == 0 ? 0.18 : 0.135));
			if (e == 0 && Context.Danger > 0.3)
				Kick(t + Eighth, layers.LowPulse * 0.093);
		}
	}

	void Kick(double t, double v)
	{
		music.Add(ToneV(t, f: 114, f2: 49, a: 0.002, d: 0.075, v: v * 0.59));
		music.Add(ToneV(t, f: 65, f2: 42, a: 0.007, d: 0.51, v: v));
		music.Add(NoiseV(t, "lowpass", 1600, a: 0.001, d: 0.039, v: v * 0.56));
	}

	void Brush(double t, double v, bool soft = false)
	{
		music.Add(ToneV(t, f: 185, f2: 136, a: 0.003, d: 0.24, v: v * 0.51));
		music.Add(NoiseV(t, "bandpass", soft ? 960 : 1280, 2340, 0.92, 0.003, soft ? 0.17 : 0.277, v * 1.5));
		music.Add(NoiseV(t, "highpass", 3250, a: 0.005, d: soft ? 0.19 : 0.36, v: v * 1.16));
	}

	void Key(Synth bus, double hz, double t, double gate, double level, double pan, double bite) =>
		bus.Add(new KeyVoice(hz, level, pan, gate, bite) { Start = t, End = t + gate + 0.24 });

	void Low(int note, double t, double gate, double level) =>
		music.Add(new BassVoice(St(D2, note), level, gate, 0.71) { Start = t, End = t + gate + 0.29 });

	void Solo(Synth bus, double hz, double t, double gate, double level)
	{
		var gain = new Param(level).Set(level, t + gate).Exp(0.00001, t + gate + 0.105);
		bus.Add(new GlassVoice(hz, gain, 0.87) { Start = t, End = t + gate + 0.11 });
		if (bus == music)
		{
			leads.RemoveAll(l => l.End < t - 0.5);
			leads.Add((t + gate + 0.11, gain));
		}
	}

	void ClearLead(double at)
	{
		foreach (var (end, gain) in leads)
		{
			if (end > at)
				gain.FadeOut(at, 0.017);
		}
	}
}
