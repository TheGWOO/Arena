namespace Arena.Game.Sound;

sealed partial class SoundEngine
{
	// A picked string with its own excitation. No music note can advance the
	// board's random stream or prime its sample cache.
	readonly Dictionary<int, float[]> harp = [];

	void Pick(int note, double t, double v)
	{
		if (!harp.TryGetValue(note, out var sample))
		{
			sample = Pluck(St(D3, note), new Random(501 + note), true);
			harp[note] = sample;
		}
		music.Add(new SampleVoice { Data = sample, Gain = v, Start = t, End = t + 2, Lute = true });
	}

	// Turn the six-note rise and fall into three wider steps in the bridge.
	// Omit the pickups that would otherwise crowd the last two chord changes.
	static (int Note, double Weight) Figure(int i)
	{
		var (keys, root) = ChangeAt(i);
		var bar = i / 6 % 8;
		var e = i % 6;
		if (i / 48 % Form.Length is 2 or 5)
			return e switch
			{
				0 => (keys[0], 0.165),
				2 => (keys[2], 0.165),
				4 => (keys[3], 0.165),
				_ => default,
			};
		if ((bar == 4 && e is 1 or 5) || (bar == 6 && e >= 4))
			return default;
		return e switch
		{
			0 => (root, 0.146),
			1 => (keys[1], 0.127),
			2 => (keys[2], 0.173),
			3 => (keys[3], 0.145),
			4 => (bar is 3 or 5 ? keys[0] + 12 : keys[2], 0.135),
			_ => (keys[1], 0.113),
		};
	}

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
		var turn = bar == 7 && part is not (1 or 5 or 7);
		var bed = layers.Pad * (intro ? 0.54 : 1);
		if (e == 0 && measure % 2 == 0 && !intro && layers.Air > 0)
		{
			var high = CommonTone(i);
			var v = 0.026 * layers.Air * (less ? 0.64 : 1);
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

		var open = bar % 2 == 0;
		if (layers.Pulse > 0 && (!turn || e <= 2) && (!air || e % 3 == 0))
		{
			var (tone, weight) = Figure(i);
			var lift = intro ? 1.06 : part is 1 or 6 ? 0.81 : 1;
			if (weight > 0)
				Pick(tone, t, weight * layers.Pulse * lift);
		}

		var answer = open ? e == 3 : e is 2 or 4;
		if (e == 0 || answer && !turn && !intro)
		{
			var accent = e == 0 ? 0.75 : 0.48;
			var touch = 0.048 * layers.Chords * accent * (intro ? 0.51 : 1);
			for (var j = 0; j < keys.Length; j++)
				Key(music, St(D3, keys[j]), t, Eighth * 0.75, touch, (j - 1.5) * 0.29, 0.91);
		}

		// Let the figure establish the pulse. Bring the low pair forward in two stages.
		var entrance = intro ? 0.12 : part == 0 && bar < 4 ? 0.8 : 1;
		var bass = layers.Bass * entrance * (air && bar < 3 ? 0.65 : 1);
		if (bass > 0)
		{
			if (e == 0)
				Low(root, t, Eighth * 2.63, bass * 0.275);
			else if (e == 3 && !turn)
				Low(root + 7, t, Eighth * 1.53, bass * (open ? 0.177 : 0.164));
			else if (e == 5 && !less && (bar is 1 or 3 or 5) && (part is 0 or 1 or 4 or 6))
				Low(Contains(ChangeAt(i), root - 2) ? root - 2 : root, t, 0.23, bass * 0.109);
		}
		Beat(t, e, measure, less, turn, heat);

		// The tune can disappear without taking its rhythm, harmony or position with it.
		var present = part switch { 0 => bar < 4, 4 => bar is < 2 or >= 4, _ => true };
		var octave = part == 4 && bar < 2 && pass == 1 ? 12 : 0;
		if (!present || layers.Tune == 0 || t < phraseUntil)
			return;
		foreach (var note in BarAt(i).Tune)
		{
			if (note.At != e)
				continue;
			var level = layers.Tune * (air ? 0.72 : 1) * (note.Note + octave >= 7 ? 0.69 : 0.91);
			Solo(music, St(D4, note.Note + octave), t, note.Length * Eighth, 0.081 * level * note.Weight, tune: true);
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
		var hats = layers.Air * (0.58 + heat * 0.42);
		if (kit > 0 && !(less && measure % 8 < 2))
		{
			if (e == 0)
				Kick(t, kit * 0.366);
			if (e == 2 && (pattern == 0 || heat > 0.53) && !less)
				Kick(t + Eighth * 0.5, kit * (0.046 + 0.083 * heat));
			if (!turn && (e == 4 && pattern == 1 || e == 5 && (pattern == 2 || heat > 0.48)))
				Kick(t, kit * (0.057 + 0.088 * heat));
			if (e == 3 && !turn && !(less && pattern == 1))
			{
				var strength = pattern switch { 2 => 0.124, 3 => 0.092, _ => 0.149 };
				music.Add(ToneV(t, f: 98, f2: 50, a: 0.005, d: 0.45, v: kit * strength * 1.12));
				var brush = measure / 8 % Form.Length is 2 or 5 ? 0.09 : 0.3;
				Brush(t, kit * strength * (brush + heat * 0.65), pattern == 3);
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
			Pulse(t, layers.LowPulse * (e == 0 ? 0.18 : 0.135));
			if (e == 0 && Context.Danger > 0.3)
				Pulse(t + Eighth, layers.LowPulse * 0.093);
		}
	}

	void Kick(double t, double v)
	{
		music.Add(ToneV(t, f: 98, f2: 50, a: 0.005, d: 0.43, v: v * 0.97));
		music.Add(ToneV(t, f: 65, f2: 42, a: 0.008, d: 0.42, v: v * 0.25));
		music.Add(NoiseV(t, "lowpass", 520, a: 0.002, d: 0.053, v: v * 0.45));
	}

	// Keep the low warning and boss pulse independent of the softer kit.
	void Pulse(double t, double v)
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

	void Solo(Synth bus, double hz, double t, double gate, double level, bool tune = false)
	{
		var gain = new Param(level).Set(level, t + gate).Exp(0.00001, t + gate + 0.105);
		if (tune)
			bus.Add(new UprightVoice(hz, gain) { Start = t, End = t + gate + 0.11 });
		else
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
