namespace Arena.Game.Sound;

/// <summary>One recording: a length, events at times, and the context the game would set.</summary>
sealed record Scene(string File, double Seconds, Action<Score> Write, bool SkipIntro = true);

/// <summary>A scene's timeline, filled by its <see cref="Scene.Write"/>.</summary>
sealed class Score
{
	public List<(double At, Action<SoundEngine> Do)> Events { get; } = [];

	/// <summary>The heat the screen aims for, from a time on (it rises fast and falls slowly, as in the game).</summary>
	public List<(double At, float Target)> Heat { get; } = [];

	public void At(double t, Action<SoundEngine> action) => Events.Add((t, action));

	public void Play(double t, string name, int n = 0, bool big = false, string? who = null, string? other = null) =>
		At(t, e => e.Play(name, n, big, who, other));

	public void Set(double t, Action<SoundContext> change) => At(t, e => change(e.Context));

	/// <summary>A cast as the game plays it: hits a beat apart, sooner each time, then the stamp.</summary>
	public double Cast(double t, int[] tiers, string who = "brute", bool impact = false, bool kill = false)
	{
		Heat.Add((t, 0.15f));
		var gap = 0.3;
		var heat = 0.15f;
		t += 0.14;
		Play(t, "tap");
		t += 0.25;
		for (var i = 0; i < tiers.Length; i++)
		{
			Play(t, "hit", tiers[i], who: who);
			Play(t, "note", i + 1, tiers[i] >= 3);
			heat = Math.Min(1, heat + 0.22f);
			Heat.Add((t, heat));
			if (impact && i == 2)
			{
				Play(t + 0.1, "slide", 140);
				Play(t + 0.24, "impact", who: who, other: "wall");
				t += 0.25;
			}
			t += gap;
			gap = Math.Max(0.13, gap * 0.82);
		}
		if (kill)
		{
			Play(t, "kill", who: who);
			t += gap;
		}
		t += 0.15;
		Play(t, "stamp", tiers.Max());
		Heat.Add((t, 0));
		return t + 0.4;
	}
}

static class Scenes
{
	const int Rate = 44100;

	/// <summary>The theme's intro, eight bars of pad and lute, skipped where the full band matters.</summary>
	const double Intro = 8 * 6 * (60.0 / 76 / 3);

	public static readonly Scene[] All =
	[
		new("1-calm.wav", 40, _ => { }, SkipIntro: false),
		new("2-cast.wav", 16, s =>
		{
			var end = s.Cast(3, [1, 1, 2, 2, 3, 3, 4, 4], impact: true, kill: true);
			s.Cast(end + 3, [1, 2, 2], who: "chien");
		}),
		new("3-enemy-then-danger.wav", 24, s =>
		{
			s.Set(2, c => c.EnemyTurn = true);
			string[] strikers = ["brute", "lancer", "shield"];
			for (var i = 0; i < 3; i++)
			{
				s.Play(2.15 + i * 0.3, "tap", who: strikers[i]);
				s.Play(2.3 + i * 0.3, "drum", who: strikers[i]);
			}
			s.Play(3.3, "hurt");
			s.Set(3.5, c => c.EnemyTurn = false);
			s.Set(6, c => c.Danger = 0.5f);
			s.Set(9, c => c.Danger = 1);
		}),
		new("4-boss.wav", 24, s =>
		{
			s.Set(0, c => c.Boss = true);
			s.Cast(8, [2, 3, 3, 4], who: "colosse");
		}),
		new("5-back-room.wav", 22, s =>
		{
			s.Play(1, "win");
			s.Set(2.5, c => c.BackRoom = true);
			s.Play(8, "coin");
			s.Play(12, "pick");
		}),
		new("6-defeat.wav", 14, s =>
		{
			s.Set(1, c => c.Danger = 1);
			s.Play(5, "hurt");
			s.Play(5.4, "lose");
			s.Set(5.5, c => { c.Danger = 0; c.BackRoom = true; });
		}),
		new("7-foley.wav", 22, s =>
		{
			s.At(0, e => e.MusicOn = false);
			string[] who = ["hero", "chien", "brute", "shield", "colosse", "poudrier", "keg", "bomb", "dummy"];
			for (var i = 0; i < who.Length; i++)
			{
				var t = 1 + i * 2.2;
				s.Play(t, "tap", who: who[i]);
				s.Play(t + 0.3, "tap", who: who[i]);
				s.Play(t + 0.7, "hit", 2, who: who[i]);
				s.Play(t + 1.2, "kill", who: who[i]);
			}
		}, SkipIntro: false),
	];

	public static void Render(Scene scene, string path)
	{
		var engine = new SoundEngine(Rate, seed: 7);
		var score = new Score();
		scene.Write(score);
		var events = score.Events.OrderBy(e => e.At).ToList();
		var heats = score.Heat.OrderBy(h => h.At).ToList();
		const int block = 256;
		var left = new float[block];
		var right = new float[block];
		if (scene.SkipIntro)
		{
			for (var t = 0.0; t < Intro - 1; t += (double)block / Rate)
				engine.Render(left, right);
		}
		var frames = (int)(scene.Seconds * Rate);
		var pcm = new short[frames * 2];
		var start = engine.Now;
		var next = 0;
		var heat = 0f;
		var heatTarget = 0f;
		for (var at = 0; at < frames; at += block)
		{
			var t = engine.Now - start;
			while (next < events.Count && events[next].At <= t)
				events[next++].Do(engine);
			foreach (var (when, target) in heats)
			{
				if (when <= t)
					heatTarget = target;
			}
			var dt = (float)block / Rate;
			heat += (heatTarget - heat) * Math.Min(1, (heatTarget > heat ? 6f : 0.45f) * dt);
			engine.Context.Heat = heat;
			engine.Render(left, right);
			for (var i = 0; i < block && at + i < frames; i++)
			{
				pcm[(at + i) * 2] = (short)Math.Round(Math.Clamp(left[i], -1, 1) * 32767);
				pcm[(at + i) * 2 + 1] = (short)Math.Round(Math.Clamp(right[i], -1, 1) * 32767);
			}
		}
		Wav.Write(path, pcm, Rate);
	}
}

static class Wav
{
	public static void Write(string path, short[] interleaved, int rate)
	{
		using var w = new BinaryWriter(File.Create(path));
		var bytes = interleaved.Length * 2;
		w.Write("RIFF"u8);
		w.Write(36 + bytes);
		w.Write("WAVEfmt "u8);
		w.Write(16);
		w.Write((short)1);
		w.Write((short)2);
		w.Write(rate);
		w.Write(rate * 4);
		w.Write((short)4);
		w.Write((short)16);
		w.Write("data"u8);
		w.Write(bytes);
		foreach (var s in interleaved)
			w.Write(s);
	}
}
