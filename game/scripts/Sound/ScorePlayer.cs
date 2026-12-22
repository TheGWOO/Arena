namespace Arena.Game.Sound;

sealed partial class SoundEngine
{
	/// <summary>Nothing rewinds the score. Screen changes replace players on the same downbeat.</summary>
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

	void PlayStep(int i, double t)
	{
		var bar = BarAt(i);
		var e = i % 6;
		var measure = i / 6;
		var part = measure / 8 % Form.Length;
		var pass = measure / (8 * Form.Length) % 3;
		if (e == 0)
		{
			sectionRoom = Context.Heard;
			layers = Moods.LayersOf(Context);
			// Publish one bar in advance. A reward or a flourish can cross a bar line.
			if (i == 0)
				Publish(i, t);
			Publish(i + 6, t + 6 * Eighth);
		}

		var heat = sectionRoom == Room.Fight ? Math.Clamp(Context.Heat, 0, 1) : 0;
		var spare = part == 3 || (part == 7 && measure % 8 >= 4);
		var (voicing, root) = ChangeAt(i);
		var rhythm = (measure + pass) % 4;
		Comp(t, e, rhythm, voicing, root, bar.Turn != null, spare, heat);
		if (layers.Bass)
			BassLine(t, i, rhythm, root, spare, heat);
		if (layers.Shaker || layers.Drum)
			Pocket(t, e, measure, rhythm, spare, heat);
		if (layers.Heavy)
			BossLine(t, e, rhythm, root, voicing);
		Melody(t, e, bar, part, pass, heat);
	}

	void Publish(int i, double t)
	{
		var (voicing, root) = ChangeAt(i);
		chords.Add((t, voicing, root));
		if (BarAt(i).Turn != null)
		{
			var (turn, bass) = ChangeAt(i + 3);
			chords.Add((t + 3 * Eighth, turn, bass));
		}
		if (chords.Count > 10)
			chords.RemoveRange(0, chords.Count - 10);
	}

	// Chords lie across the pulse. On the way out, keep the low note of the keyboard.
	void Comp(double t, int e, int rhythm, int[] keys, int root, bool split, bool spare, double heat)
	{
		var quiet = sectionRoom is Room.Pause or Room.Choice or Room.Doors;
		if (e == 0 || (e == 3 && split))
		{
			var at = t + (rhythm == 1 ? -0.024 : 0.008);
			if (!layers.Bass)
				Key(music, St(D3, root), t, 0.97, 0.079, -0.05, 0.38);
			var sustain = quiet || spare ? 1.18 : rhythm == 2 ? 0.24 : 0.54;
			for (var j = 0; j < keys.Length; j++)
			{
				var k = rhythm == 2 ? 3 - j : j;
				var v = (quiet ? 0.05 : 0.042) * Rnd(0.9, 1.08) * (k == 3 ? 0.87 : 1);
				Key(music, St(D3, keys[k]), at + j * 0.009, sustain, v, k % 2 == 0 ? -0.48 : 0.42, 0.65 + heat * 0.34);
			}
		}

		if (quiet || spare || split)
			return;
		// A second hand flicks the upper pair just before the snare or on the last upbeat.
		if (e == (rhythm is 0 or 3 ? 2 : 4))
		{
			for (var k = 1; k <= 3; k += 2)
				Key(music, St(D3, keys[k]), t + Eighth * 0.48 + k * 0.006, 0.085,
					0.035 + 0.013 * heat, k == 1 ? -0.3 : 0.34, 1.08);
		}
		if ((sectionRoom == Room.Shop || heat > 0.48) && e is 1 or 3 or 5)
			Key(music, St(D3, keys[(e + rhythm) % 4] + 12), t + 0.022, 0.13, 0.032, 0.49, 1.08, true);
	}

	void BassLine(double t, int i, int rhythm, int root, bool spare, double heat)
	{
		var e = i % 6;
		var light = sectionRoom == Room.Shop;
		var v = (light ? 0.097 : sectionRoom == Room.Title ? 0.121 : 0.159) * (1 + heat * 0.12);
		if (e == 0)
			Thumb(root, t + 0.021, Eighth * (rhythm is 0 or 2 ? 1.8 : 2.64), v);
		else if (e == 3 && BarAt(i).Turn != null)
			Thumb(root, t + 0.01, 1.75 * Eighth, v * 0.9);
		else if (e == 2 && !light && !spare && rhythm is 0 or 2)
			Thumb(root + 12, t + Eighth * 0.48, 0.11, v * 0.56);
		else if (e == 3 && rhythm == 1)
			Thumb(root + 7, t + 0.031, 0.21, v * 0.72);
		else if (e == 4 && !light && rhythm != 1 && !spare)
			Thumb(root + (rhythm == 3 ? 12 : 7), t - 0.009, 0.18, v * 0.67);
		else if (e == 5 && !light && rhythm is 1 or 3)
		{
			var nextRoot = ChangeAt(i + 1).Root;
			Thumb(nextRoot + (root > nextRoot ? 1 : -1), t + 0.029, 0.135, v * 0.59);
		}
	}

	void Pocket(double t, int e, int measure, int rhythm, bool spare, double heat)
	{
		var heavy = layers.Heavy;
		var driving = heat > 0.42 || heavy;
		var thin = spare && !driving;
		var breath = measure % 8 == 7 && e > 2;
		var drum = layers.Drum || (sectionRoom == Room.Title && measure >= 2);
		if (layers.Shaker && !breath && (!thin || e % 2 == 0))
		{
			var late = e % 3 == 1 ? 0.022 : -0.009;
			var v = (e % 3 == 0 ? 0.062 : e % 3 == 1 ? 0.027 : 0.041) * (drum ? 1 : 0.68);
			music.Add(NoiseV(t + late, "highpass", 4700, a: 0.008, d: 0.123, v: v * Rnd(0.86, 1.1)));
			if (driving && e is 1 or 4 or 5)
				music.Add(NoiseV(t + Eighth * 0.57, "bandpass", 6700, q: 1.4, a: 0.006, d: 0.115, v: v));
		}
		if (!drum)
			return;

		var power = (sectionRoom == Room.Title ? 0.72 : 1) * (thin ? 0.63 : 1) * (heavy ? 1.16 : 1);
		if (e == 0)
			Kick(t, power * (0.25 + 0.065 * heat));
		if (e == 2 && !thin && rhythm is 0 or 2)
			Kick(t + Eighth * 0.45, power * 0.13);
		if (!breath && (e == 4 && (rhythm == 1 || heavy) || e == 5 && driving))
			Kick(t - 0.008, power * 0.18);

		if (e == 3 && (!breath || heavy))
			Brush(t + 0.026, power * (0.116 + heat * 0.038));
		if (e == 5 && !thin && (rhythm == 3 || heat > 0.55))
			Brush(t + Eighth * 0.47, 0.045 + heat * 0.025);
		if (layers.Heartbeat && e == 0)
			Kick(t + 0.174, 0.129);
	}

	void Kick(double t, double v)
	{
		music.Add(ToneV(t, f: 112, f2: 43, a: 0.003, d: 0.084, v: v * 0.68));
		music.Add(ToneV(t, f: 63, f2: 47, a: 0.009, d: 0.42, v: v));
		music.Add(NoiseV(t, "lowpass", 1550, a: 0.001, d: 0.036, v: v * 0.56));
	}

	void Brush(double t, double v)
	{
		music.Add(ToneV(t, f: 206, f2: 145, a: 0.004, d: 0.18, v: v * 0.6));
		music.Add(NoiseV(t - 0.017, "bandpass", 1080, 2400, 0.84, 0.019, 0.195, v * 1.4));
		music.Add(NoiseV(t + 0.006, "bandpass", 5100, 3100, 1.2, 0.007, 0.23, v * 0.81));
	}

	void BossLine(double t, int e, int rhythm, int root, int[] keys)
	{
		// A low response in groups of two against the lilting six, like the blocks rising in a wave.
		if (e % 2 != 0)
			return;
		var f = St(D3, e == 0 ? root : keys[(e + rhythm) % keys.Length] - 12);
		var d = e == 0 ? 0.39 : 0.19;
		Key(music, f, t, d, 0.087, -0.34, 1.29);
		Key(music, f * 1.002, t + 0.006, d, 0.059, 0.36, 1.08);
	}

	void Melody(double t, int e, Bar bar, int part, int pass, float heat)
	{
		if (t < phraseUntil || (!layers.Lead && !layers.Keys))
		{
			lastLead = null;
			return;
		}
		var soft = sectionRoom == Room.Pause || (pass == 2 && part == 1);
		var solo = layers.Keys || part == 3 || (pass == 1 && part is 0 or 2 or 5);
		foreach (var note in bar.Tune)
		{
			if ((int)note.At != e)
				continue;
			var on = t + (note.At - e) * Eighth;
			var f = St(D4, note.Note);
			var length = Eighth * note.Length;
			var v = 0.082 * note.Weight * Rnd(0.95, 1.04);
			if (soft || solo)
			{
				Key(music, f, on + 0.012, length, v * (soft ? 0.67 : 1.46), -0.04, 0.89, !soft);
				lastLead = null;
				continue;
			}
			double? from = lastLead is { } prev && Math.Abs(prev.End - on) < 0.034 ? prev.F : null;
			Reed(music, f, on + 0.012, length * 0.93, from, v, note.Length > 2.3);
			lastLead = (f, on + length);
			if (heat > 0.56 || part == 5 || sectionRoom == Room.Title)
				Key(music, f / 2, on + 0.004, length * 0.77, v * 0.47, -0.3, 0.71);
			if ((part == 2 && pass == 2 || Context.Won) && note.Length >= 1.5)
			{
				var third = Array.IndexOf(Dorian, Mod(note.Note));
				if (third >= 0)
				{
					var below = Dorian[(third + 5) % 7] - (third < 2 ? 12 : 0);
					Key(music, St(f, below - Mod(note.Note)), on + 0.018, length, v * 0.69, 0.29, 0.67);
				}
			}
		}
	}

	void Key(Synth bus, double hz, double t, double duration, double level, double pan, double bite, bool echo = false) =>
		bus.Add(new KeyVoice(hz, level, pan, duration, bite) { Start = t, End = t + duration + 0.42, Lute = echo });

	void Thumb(int note, double t, double duration, double level) =>
		music.Add(new ThumbVoice(St(D2, note), level, duration, layers.Heavy ? 0.35 : 0.04)
		{
			Start = t, End = t + duration + 0.24,
		});

	void Reed(Synth bus, double hz, double t, double duration, double? from, double level, bool echo = false)
	{
		var start = from.HasValue ? Math.Clamp(from.Value, hz * 0.904, hz * 1.09) : hz * 0.972;
		var gain = new Param(0.0001).Set(0.0001, t)
			.Exp(level, t + (from.HasValue ? 0.012 : 0.023))
			.Exp(0.76 * level, t + duration * 0.67)
			.Exp(0.61 * level, t + duration).Exp(0.0001, t + duration + 0.17);
		bus.Add(new ReedVoice(hz, start, Rnd(0.81, 1.14), Rnd(4.35, 5.18), gain)
		{
			Start = t, End = t + duration + 0.18, Lute = echo,
		});
		if (!from.HasValue)
			bus.Add(NoiseV(t, "bandpass", 1810, 950, 1.5, 0.014, 0.16, level * 0.47));
		if (bus != music)
			return;
		leads.RemoveAll(l => l.End < t - 1);
		leads.Add((t + duration + 0.18, gain));
	}
}
