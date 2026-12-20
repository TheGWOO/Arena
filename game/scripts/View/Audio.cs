using Godot;

namespace Arena.Game.View;

/// <summary>
/// The sound of the mock-up, synthesised as it is there (art direction, 3.6): toy foley and a glockenspiel for the
/// numbers, and the theme « La fosse », a slow, lilting 6/8 in D Dorian whose filter opens with the heat. Two
/// generators feed two buses: Music (low-pass that follows the heat, a stone-room reverb) and Sfx (a little reverb);
/// the master bus compresses.
/// </summary>
sealed partial class Audio : Node
{
	const int Rate = 44100;
	static readonly int[] Penta = [0, 3, 5, 7, 10, 12, 15, 17, 19, 22, 24, 27, 29, 31, 34, 36];
	const double D2 = 73.42, D3 = 146.83, D4 = 293.66;

	/// <summary>A dotted quarter at 76 beats per minute, in thirds.</summary>
	const double Eighth = 60.0 / 76 / 3;

	readonly Synth music = new(Rate, 2 * Eighth);
	readonly Synth sfx = new(Rate);
	readonly float[] noise = new float[Rate * 2];
	readonly Dictionary<int, float[]> strings = [];
	readonly System.Random rnd = new();
	AudioStreamGeneratorPlayback? musicOut, sfxOut;
	AudioEffectLowPassFilter? lowPass;
	int musicBus = -1;
	int step;
	double next = -1;
	(double F, double End)? lastLead;

	/// <summary>The chain's heat, 0 to 1, read by the music.</summary>
	public float Heat { get; set; }

	public bool MusicOn { get; private set; } = true;

	/// <summary>Silences effects while a resolution is skipped.</summary>
	public bool Quiet { get; set; }

	static double St(double b, double s) => b * Math.Pow(2, s / 12);

	static double Fq(int n) => St(D4, Penta[Math.Min(n, Penta.Length - 1)]);

	double Rnd(double a, double b) => a + rnd.NextDouble() * (b - a);

	public override void _Ready()
	{
		for (var i = 0; i < noise.Length; i++)
			noise[i] = (float)(rnd.NextDouble() * 2 - 1);
		Buses();
		musicOut = Player("Music", 0.1f);
		sfxOut = Player("Sfx", 0.05f);
		music.BeforeBlock = Sequence;
	}

	void Buses()
	{
		var master = AudioServer.GetBusIndex("Master");
		if (AudioServer.GetBusEffectCount(master) == 0)
			AudioServer.AddBusEffect(master, new AudioEffectCompressor { Threshold = -14, Ratio = 4 });
		musicBus = Bus("Music", -5.2f);
		lowPass = new AudioEffectLowPassFilter { CutoffHz = 1600, Resonance = 0.45f };
		AudioServer.AddBusEffect(musicBus, lowPass);
		AudioServer.AddBusEffect(musicBus, new AudioEffectReverb { RoomSize = 0.78f, Damping = 0.55f, Spread = 1, Wet = 0.28f, Dry = 1, Hipass = 0.05f });
		var sfxBus = Bus("Sfx", -6);
		AudioServer.AddBusEffect(sfxBus, new AudioEffectReverb { RoomSize = 0.7f, Damping = 0.5f, Spread = 1, Wet = 0.07f, Dry = 1 });
	}

	static int Bus(string name, float db)
	{
		var i = AudioServer.GetBusIndex(name);
		if (i < 0)
		{
			AudioServer.AddBus();
			i = AudioServer.BusCount - 1;
			AudioServer.SetBusName(i, name);
			AudioServer.SetBusSend(i, "Master");
		}
		while (AudioServer.GetBusEffectCount(i) > 0)
			AudioServer.RemoveBusEffect(i, 0);
		AudioServer.SetBusVolumeDb(i, db);
		return i;
	}

	AudioStreamGeneratorPlayback? Player(string bus, float buffer)
	{
		var player = new AudioStreamPlayer { Stream = new AudioStreamGenerator { MixRate = Rate, BufferLength = buffer }, Bus = bus };
		AddChild(player);
		player.Play();
		return player.GetStreamPlayback() as AudioStreamGeneratorPlayback;
	}

	public override void _Process(double delta)
	{
		if (lowPass is not null)
			lowPass.CutoffHz = 1600 + 7400 * MathF.Pow(Heat, 1.5f);
		Fill(musicOut, music);
		Fill(sfxOut, sfx);
	}

	static void Fill(AudioStreamGeneratorPlayback? playback, Synth synth)
	{
		if (playback is null)
			return;
		var frames = playback.GetFramesAvailable();
		if (frames <= 0)
			return;
		var block = new Vector2[Math.Min(frames, 8192)];
		synth.Render(block);
		playback.PushBuffer(block);
	}

	public void ToggleMusic()
	{
		MusicOn = !MusicOn;
		if (musicBus >= 0)
			AudioServer.SetBusMute(musicBus, !MusicOn);
	}

	// ---- Building blocks, as the mock-up's tone() and noise() ----

	ToneVoice ToneV(double when, string type = "sine", double f = 440, double? f2 = null, double a = 0.004, double d = 0.2, double v = 0.3, double det = 0)
	{
		var fp = new Param(f).Set(f, when);
		if (f2 is { } to)
			fp.Exp(to, when + a + d);
		var g = new Param(0.0001).Set(0.0001, when).Exp(v, when + a).Exp(0.0001, when + a + d);
		return new ToneVoice { Type = type, F = fp, Gain = g, Detune = det, Start = when, End = when + a + d + 0.05 };
	}

	NoiseVoice NoiseV(double when, string ft = "bandpass", double f = 1000, double? f2 = null, double q = 1, double a = 0.002, double d = 0.1, double v = 0.3)
	{
		var fp = new Param(f).Set(f, when);
		if (f2 is { } to)
			fp.Exp(to, when + a + d);
		var g = new Param(0.0001).Set(0.0001, when).Exp(v, when + a).Exp(0.0001, when + a + d);
		var qq = ft == "bandpass" ? q : 0.707;
		return new NoiseVoice
		{
			Filter = new Biquad(ft, qq), F = fp, Gain = g, Noise = noise, Offset = rnd.Next(noise.Length), Rate = Rate,
			Start = when, End = when + a + d + 0.05,
		};
	}

	void Tone(Synth s, double at = 0, string type = "sine", double f = 440, double? f2 = null, double a = 0.004, double d = 0.2, double v = 0.3) =>
		s.Add(ToneV(s.Now + at, type, f, f2, a, d, v));

	void Noise(Synth s, double at = 0, string ft = "bandpass", double f = 1000, double? f2 = null, double q = 1, double a = 0.002, double d = 0.1, double v = 0.3) =>
		s.Add(NoiseV(s.Now + at, ft, f, f2, q, a, d, v));

	void Glock(double f, double v = 0.12, double at = 0)
	{
		Tone(sfx, at, f: f, d: 0.9, v: v);
		Tone(sfx, at, f: f * 2.76, d: 0.3, v: v * 0.35);
		Tone(sfx, at, f: f * 5.4, d: 0.12, v: v * 0.15);
	}

	/// <summary>A plucked string (Karplus-Strong), rendered once per pitch and cached.</summary>
	float[] String(double f)
	{
		var key = (int)Math.Round(f * 10);
		if (strings.TryGetValue(key, out var data))
			return data;
		data = new float[Rate * 2];
		var n = Math.Max(2, (int)Math.Round(Rate / f - 0.5));
		var ring = new double[n];
		for (var i = 0; i < n; i++)
			ring[i] = rnd.NextDouble() * 2 - 1;
		for (var k = 0; k < 3; k++)
		{
			for (var i = 0; i < n; i++)
				ring[i] = 0.5 * (ring[i] + ring[(i + 1) % n]);
		}
		var p = 0;
		for (var i = 0; i < data.Length; i++)
		{
			var nx = (p + 1) % n;
			data[i] = (float)ring[p];
			ring[p] = 0.499 * (ring[p] + ring[nx]);
			p = nx;
		}
		strings[key] = data;
		return data;
	}

	void Lute(Synth s, double f, double when, double v = 0.2, bool echo = true)
	{
		var data = String(f);
		s.Add(new SampleVoice { Data = data, Gain = v, Start = when, End = when + 2, Lute = echo });
	}

	// ---- Sound effects: toy foley for the board, a glockenspiel for the numbers ----

	public void Play(string name, int n = 0, bool big = false)
	{
		if (Quiet)
			return;
		switch (name)
		{
			case "tap":
				Noise(sfx, f: 2400 * Rnd(0.95, 1.05), q: 6, d: 0.025, v: 0.25);
				break;
			case "pick":
				Tone(sfx, type: "triangle", f: 660, f2: 990, d: 0.06, v: 0.1);
				break;
			case "hit":
				Noise(sfx, f: big ? 700 : 1000, q: 3, d: 0.05, v: 0.55);
				Tone(sfx, type: "triangle", f: big ? 150 : 200, f2: big ? 70 : 90, d: 0.12, v: 0.4);
				break;
			case "slide":
				Noise(sfx, ft: "lowpass", f: 1200, f2: 500, a: 0.02, d: Math.Max(0.06, n / 1000.0), v: 0.25);
				break;
			case "impact":
				Noise(sfx, f: 600, q: 2, d: 0.08, v: 0.9);
				Noise(sfx, ft: "lowpass", f: 300, d: 0.3, v: 0.5);
				Tone(sfx, type: "triangle", f: 95, f2: 40, d: 0.3, v: 0.7);
				break;
			case "note":
				var f = Fq(n);
				Glock(f, 0.14);
				if (big)
				{
					Glock(f * 1.5, 0.07, 0.03);
					Noise(sfx, ft: "highpass", f: 7000, d: 0.35, v: 0.05);
				}
				break;
			case "explode":
				Noise(sfx, ft: "lowpass", f: 2500, f2: 120, d: 0.8, v: 0.9);
				Tone(sfx, type: "triangle", f: 70, f2: 30, d: 0.6, v: 0.8);
				break;
			case "kill":
				for (var i = 0; i < 3; i++)
					Glock(Fq(new[] { 9, 7, 5 }[i]), 0.08, i * 0.06);
				Noise(sfx, f: 3000, q: 2, d: 0.15, v: 0.12);
				break;
			case "coin":
				Glock(Fq(10), 0.09);
				Glock(Fq(12), 0.09, 0.07);
				break;
			case "stamp":
				Tone(sfx, type: "triangle", f: 90, f2: 45, d: 0.3, v: 0.8);
				Noise(sfx, ft: "lowpass", f: 400, d: 0.15, v: 0.4);
				int[] chord = [0, 7, 12, 15, 19];
				for (var i = 0; i < chord.Length; i++)
					Lute(sfx, St(D3, chord[i]), sfx.Now + 0.03 + i * 0.03, 0.32, false);
				int[] run = [0, 2, 4, 5, 7];
				for (var i = 0; i < run.Length; i++)
					Glock(Fq(run[i] + 3), 0.06, 0.12 + i * 0.05);
				break;
			case "hurt":
				Noise(sfx, ft: "lowpass", f: 500, d: 0.15, v: 0.7);
				Tone(sfx, type: "triangle", f: 120, f2: 55, d: 0.25, v: 0.6);
				break;
			case "drum":
				Tone(sfx, f: 98, f2: 50, d: 0.3, v: 0.45);
				Noise(sfx, ft: "lowpass", f: 420, d: 0.05, v: 0.2);
				break;
			case "turn":
				Glock(Fq(5), 0.07);
				Glock(Fq(7), 0.07, 0.09);
				break;
			case "win":
				int[] up = [0, 2, 4, 5, 7, 9];
				for (var i = 0; i < up.Length; i++)
					Glock(Fq(up[i] + 2), 0.09, i * 0.07);
				int[] strum = [0, 7, 12, 15, 19];
				for (var i = 0; i < strum.Length; i++)
					Lute(sfx, St(D3, strum[i]), sfx.Now + 0.45 + i * 0.04, 0.3, false);
				break;
			case "lose":
				int[] down = [7, 5, 3, 0];
				for (var i = 0; i < down.Length; i++)
					Glock(Fq(down[i]), 0.08, i * 0.12);
				Tone(sfx, 0.45, "triangle", 110, 55, d: 0.6, v: 0.4);
				break;
			case "nope":
				Tone(sfx, type: "triangle", f: 220, f2: 180, d: 0.12, v: 0.15);
				break;
		}
	}

	// ---- The theme, « La fosse » (the mock-up's playStep, note for note) ----

	static readonly Dictionary<string, (int[] Voicing, int Root)> Ch = new()
	{
		["Dm9"] = ([3, 7, 10, 14], 0), ["G9"] = ([3, 7, 9, 14], 5), ["Cmaj9"] = ([2, 5, 9, 12], -2), ["Bb7s11"] = ([3, 7, 12, 14], -4),
		["A7sus"] = ([2, 5, 7, 12], 7), ["A7b9"] = ([2, 5, 8, 11], 7), ["Fmaj7"] = ([2, 7, 10, 15], 3), ["Gm9"] = ([3, 7, 8, 12], 5),
		["Em7"] = ([2, 5, 9, 12], 2),
	};

	static readonly Dictionary<string, string[][]> Chords = new()
	{
		["I"] = [["Dm9"], ["Dm9"], ["G9"], ["G9"], ["Dm9"], ["Dm9"], ["Bb7s11"], ["A7sus"]],
		["A"] = [["Dm9"], ["G9"], ["Dm9"], ["Cmaj9"], ["Dm9"], ["G9"], ["Bb7s11"], ["A7sus", "A7b9"]],
		["B"] = [["Bb7s11"], ["Cmaj9"], ["Dm9"], ["Fmaj7"], ["Gm9"], ["Dm9"], ["Em7"], ["A7sus", "A7b9"]],
	};

	static readonly (int At, int N, int Len)[][] MelA =
	[
		[(1, 7, 1), (2, 12, 2), (4, 14, 2)], [(0, 15, 3), (3, 14, 1), (4, 12, 2)], [(0, 14, 4)], [(1, 12, 1), (2, 14, 1), (3, 17, 3)],
		[(0, 15, 2), (2, 14, 1), (3, 12, 3)], [(0, 9, 2), (2, 10, 1), (3, 12, 3)], [(0, 14, 3), (3, 12, 2), (5, 10, 1)], [(0, 7, 5)],
	];

	static readonly (int At, int N, int Len)[][] MelB =
	[
		[(0, 3, 2), (2, 5, 2), (4, 7, 2)], [(0, 7, 2), (2, 9, 2), (4, 12, 2)], [(0, 10, 3), (3, 7, 3)], [(0, 14, 2), (2, 12, 2), (4, 10, 2)],
		[(0, 8, 3), (3, 7, 1), (4, 5, 2)], [(0, 3, 4), (4, 2, 2)], [(0, 5, 2), (2, 7, 1), (3, 9, 3)], [(0, 12, 3), (3, 11, 3)],
	];

	static readonly string[] Cycle = ["A", "B", "A2", "Brk"];
	static readonly int[] Dorian = [0, 2, 3, 5, 7, 9, 10];

	static int ThirdBelow(int n)
	{
		var o = (int)Math.Floor(n / 12.0);
		var pc = ((n % 12) + 12) % 12;
		var k = Array.IndexOf(Dorian, pc);
		if (k < 0)
			return n - 4;
		k -= 2;
		return k < 0 ? (o - 1) * 12 + Dorian[k + 7] : o * 12 + Dorian[k];
	}

	void Sequence(double now, double length)
	{
		if (next < 0)
			next = now + 0.1;
		while (next < now + length + 0.25)
		{
			PlayStep(step, next);
			step++;
			next += Eighth;
		}
	}

	double Hum() => Rnd(-0.008, 0.008);

	double Vel() => Rnd(0.85, 1.1);

	void PlayStep(int i, double t)
	{
		var barAll = i / 6;
		var e = i % 6;
		var hot = Heat;
		var bar = barAll % 8;
		var sec = barAll < 8 ? "I" : Cycle[(barAll - 8) / 8 % 4];
		var harm = sec == "B" ? "B" : sec is "A" or "A2" ? "A" : "I";
		var cell = Chords[harm][bar];
		var split = cell.Length == 2;
		var (voicing, root) = Ch[split ? cell[e < 3 ? 0 : 1] : cell[0]];
		var T = t + Hum();
		if (e == 0 || (split && e == 3))
			Pad(voicing, t, Eighth * (split ? 3 : 6));
		int[] tones = [root + 12, .. voicing, voicing[1] + 12];
		if (sec == "B")
		{
			if (e % 2 == 0)
				Lute(music, St(D3, tones[new[] { 1, 3, 4 }[e / 2]]), T, 0.17 * Vel());
		}
		else
		{
			int[] pat = [0, 2, 3, 4, 3, 2];
			double[] w = [0.24, 0.1, 0.15, 0.13, 0.1, 0.12];
			if (!(sec == "Brk" && bar >= 4 && e % 3 != 0))
				Lute(music, St(D3, tones[pat[e]] - (e == 0 ? 12 : 0)), T, w[e] * Vel());
		}
		if (sec != "I" && sec != "Brk")
		{
			if (e == 0)
				Bass(St(D2, root), T, Eighth * 2.6);
			if (e == 3)
				Bass(St(D2, root + 7), T, Eighth * 1.6, 0.14);
			if (e == 5 && sec != "B")
				Bass(St(D2, root + (bar % 2 == 1 ? -2 : 2)), T, Eighth * 0.8, 0.09);
		}
		if (barAll >= 4)
		{
			double[] acc = sec == "B" ? [0.05, 0.02, 0.04, 0.02, 0.04, 0.02] : [0.05, 0.018, 0.03, 0.04, 0.018, 0.03];
			music.Add(NoiseV(T, "highpass", 6500, a: 0.006, d: 0.045, v: acc[e] * (sec == "I" ? 0.6 : 1)));
		}
		if (sec != "I")
		{
			if (e == 0)
				FrameDrum(T, (sec == "Brk" ? 0.14 : 0.3) + 0.3 * hot);
			if (e == 3 && sec != "Brk")
				FrameDrum(T, 0.13 + 0.2 * hot);
		}
		if (hot > 0.45f && e == 5)
			FrameDrum(T, 0.16 * hot);
		if (hot > 0.25f)
		{
			var v = (e % 3 == 0 ? 0.05 : 0.03) * hot;
			music.Add(NoiseV(T, "highpass", 7500, d: 0.06, v: v));
			music.Add(NoiseV(T + 0.025, "highpass", 8500, d: 0.05, v: v * 0.6));
		}
		var mel = sec == "B" ? MelB : MelA;
		if (sec is "A" or "B" or "A2" || (sec == "Brk" && bar < 4))
		{
			foreach (var (at, n, len) in mel[bar])
			{
				if (at != e)
					continue;
				var f = St(D4, n);
				var d = len * Eighth * 0.96;
				if (sec == "Brk")
				{
					Lute(music, f, T, 0.16);
					continue;
				}
				double? joined = lastLead is { } ll && Math.Abs(ll.End - t) < 0.02 ? ll.F : null;
				Flute(f, t, d, joined, sec == "A2" ? 0.07 : 0.06);
				lastLead = (f, t + len * Eighth);
				if (sec == "A2")
					Lute(music, St(D4, ThirdBelow(n)), T + 0.01, 0.12);
				if (hot > 0.55f)
					Lute(music, f / 2, T, 0.12);
			}
		}
	}

	void FrameDrum(double t, double v)
	{
		music.Add(ToneV(t, f: 98, f2: 50, a: 0.004, d: 0.4, v: v));
		music.Add(NoiseV(t, "lowpass", 420, d: 0.05, v: v * 0.45));
	}

	void Pad(int[] voicing, double t, double d)
	{
		var saws = new List<ToneVoice>();
		for (var k = 0; k < voicing.Length; k++)
		{
			foreach (var det in new[] { -7.0, 7.0 })
			{
				saws.Add(new ToneVoice
				{
					Type = "sawtooth", F = new Param(St(D3, voicing[k])), Gain = new Param(0.011), Detune = det + Rnd(-2, 2),
					Panned = true, PanPos = k % 2 == 1 ? 0.35 : -0.35, Start = t, End = t + d + 1,
				});
			}
		}
		var g = new Param(0.0001).Set(0.0001, t).Exp(1, t + 0.5).Set(1, t + d).Exp(0.0001, t + d + 0.9);
		music.Add(new PadVoice { Saws = saws.ToArray(), Gain = g, Cutoff = 700 + 900 * Heat, Rate = Rate, Start = t, End = t + d + 1 });
	}

	void Bass(double f, double t, double d, double v = 0.22)
	{
		var g = new Param(0.0001).Set(0.0001, t).Exp(v, t + 0.015).Exp(v * 0.5, t + d * 0.6).Exp(0.0001, t + d + 0.08);
		var parts = new Voice[]
		{
			new ToneVoice { Type = "sine", F = new Param(f), Gain = new Param(1), Start = t, End = t + d + 0.1 },
			new ToneVoice { Type = "triangle", F = new Param(f * 2), Gain = new Param(0.18), Start = t, End = t + d + 0.1 },
		};
		music.Add(new GroupVoice { Parts = parts, Gain = g, Start = t, End = t + d + 0.1 });
	}

	/// <summary>
	/// The lead: a soft flute that glides into a note joined to the one before, sways with a vibrato that only arrives
	/// on held notes, and is doubled slightly detuned on both sides.
	/// </summary>
	void Flute(double f, double t, double d, double? legatoFrom, double v)
	{
		var depth = new Param(0).Set(0, t);
		if (d > 0.45)
			depth.Target(f * 0.0055, t + 0.22, 0.12);
		var rate = Rnd(4.6, 5.4);
		var g = new Param(0.0001).Set(0.0001, t).Exp(v, t + (legatoFrom is null ? 0.07 : 0.025))
			.Set(v * 0.92, t + Math.Max(0.08, d - 0.05)).Exp(0.0001, t + d + 0.16);
		var parts = new List<Voice>();
		foreach (var (det, pan) in new[] { (-5.0, -0.3), (5.0, 0.3), (0.0, 0.0) })
		{
			var fp = new Param(f);
			if (legatoFrom is { } from)
				fp.Set(from, t).Target(f, t, 0.035);
			else
				fp.Set(f, t);
			parts.Add(new ToneVoice
			{
				Type = det != 0 ? "sine" : "triangle", F = fp, Gain = new Param(det != 0 ? 0.5 : 0.22), Detune = det + Rnd(-3, 3),
				Panned = true, PanPos = pan, VibratoDepth = depth, VibratoRate = rate, Start = t, End = t + d + 0.2,
			});
		}
		music.Add(new GroupVoice { Parts = parts.ToArray(), Gain = g, Start = t, End = t + d + 0.2 });
		if (legatoFrom is null)
			music.Add(NoiseV(t, "bandpass", f * 2, q: 2, a: 0.02, d: 0.08, v: v * 0.35));
	}
}
