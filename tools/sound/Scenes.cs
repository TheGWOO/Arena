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

	/// <summary>
	/// A cast as the game plays it: hits a beat apart, sooner each time, then the stamp. The Mult starts at ×1 and each
	/// figure in <paramref name="figures"/> (a hit's index) raises it by one; a hit's tier follows its Mult as the core's
	/// does (×1 quiet, ×2–3 low, ×4–6 high, ×7+ peak). <paramref name="turn"/> is the turn's tier, 0 to 3.
	/// </summary>
	public double Cast(double t, int hits, int[]? figures = null, int turn = 0, string who = "brute", bool impact = false,
		bool kill = false, bool record = false, int raiseBy = 1)
	{
		Heat.Add((t, 0.15f));
		var gap = 0.3;
		var heat = 0.15f;
		t += 0.14;
		Play(t, "tap");
		t += 0.25;
		var m = 1L;
		for (var i = 0; i < hits; i++)
		{
			if (figures?.Contains(i) == true)
			{
				m += raiseBy;
				var mm = m;
				At(t - 0.12, e => e.Mult(mm));
			}
			var tier = m >= 7 ? 3 : m >= 4 ? 2 : m >= 2 ? 1 : 0;
			var step = i + 1;
			var lethal = kill && i == hits - 1;
			var fig = figures?.Contains(i) == true;
			At(t, e => e.Hit(tier, lethal, who));
			At(t, e => e.Chain(step, tier, fig));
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
		At(t, e => e.Stamp(turn, record));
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
			var end = s.Cast(3, 8, [2, 4, 6], turn: 2, impact: true, kill: true);
			s.Cast(end + 3, 3, [1], turn: 0, who: "chien");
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
			s.Cast(8, 4, [0, 2], turn: 1, who: "colosse", raiseBy: 2);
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
		new("8-ding-scale.wav", 30, s =>
		{
			// The design's ladder: plain hits have no tone; figures raise the Mult and bring the tones; the peak and
			// the record are rare.
			var t = s.Cast(2, 3);
			t = s.Cast(t + 1.5, 4, [2]);
			t = s.Cast(t + 1.5, 3, [0], who: "chien");
			t = s.Cast(t + 2.5, 5, [1, 2, 3], turn: 1, who: "shield");
			t = s.Cast(t + 2.5, 6, [1, 2, 3], turn: 2, who: "lancer", raiseBy: 2);
			s.Cast(t + 2.5, 7, [0, 1, 2, 4], turn: 3, who: "colosse", kill: true, record: true, raiseBy: 2);
		}),
		new("9-rooms.wav", 46, s =>
		{
			s.Cast(1.5, 3, [1]);
			s.Play(6, "cover");
			s.Play(6.25, "reveal");
			s.Cast(8, 2);
			s.Set(12, c => c.Room = Room.Choice);
			s.Play(12, "panel_in");
			for (var i = 0; i < 3; i++)
				s.Play(12.2 + 0.05 * i, "deal", i);
			s.Play(19, "take");
			s.Play(19.05, "leave");
			s.Play(19.3, "panel_out");
			s.Set(20, c => c.Room = Room.Shop);
			s.Play(20, "shop");
			s.Play(20.1, "panel_in");
			for (var i = 0; i < 5; i++)
				s.Play(20.3 + 0.05 * i, "deal", i);
			s.Play(26, "coin");
			s.Set(30, c => c.Room = Room.Doors);
			for (var i = 0; i < 2; i++)
				s.Play(30.2 + 0.05 * i, "deal", i);
			s.Play(37, "door");
			s.Play(37.1, "cover");
			s.Set(37.3, c => c.Room = Room.Fight);
			s.Play(37.35, "reveal");
		}),
		new("10-cues.wav", 17, s =>
		{
			s.At(0, e => e.MusicOn = false);
			string[] cues = ["deal", "take", "leave", "panel_in", "panel_out", "cover", "reveal", "select", "deselect", "door", "shop", "flip", "warn"];
			for (var i = 0; i < cues.Length; i++)
			{
				var name = cues[i];
				if (name == "deal")
				{
					for (var k = 0; k < 4; k++)
						s.Play(0.5 + 0.05 * k, "deal", k);
					continue;
				}
				s.Play(0.5 + i * 1.1, name, name == "select" ? 2 : 0);
			}
			s.At(14.5, e => e.Cue("warn", 1));
		}, SkipIntro: false),
		new("11-victory.wav", 12, s =>
		{
			// The last enemy falls; on the visual kit's victory: the word lands at 120 ms (`victory`), the gains fly
			// from 820 ms (260 ms each, 50 apart, `gold` as the last lands), the board turns over at 1,000 ms; the
			// door later reveals the next tableau.
			var t = s.Cast(2, 4, [1, 2], turn: 2, who: "brute", kill: true);
			s.Play(t, "spin");
			s.Play(t + 0.12, "victory");
			for (var i = 0; i < 5; i++)
				s.Play(t + 0.82 + 0.05 * i, "gain", i);
			s.Play(t + 0.82 + 0.05 * 4 + 0.26, "gold");
			s.Play(t + 1.0, "cover", 7);
			s.Set(t + 1.5, c => c.Room = Room.Choice);
			s.Play(t + 1.5, "panel_in");
		}),
		new("12-tableau.wav", 12, s =>
		{
			// Twice: the board covers, the next one reveals (rows at 80 + 40 r ms), the enemies drop 60 ms apart, the
			// hero last after 80 ms of silence.
			foreach (var t in new[] { 2.0, 7.0 })
			{
				s.Play(t, "cover", 7);
				s.Play(t + 0.35, "reveal", 7);
				var drop = t + 0.35 + 0.14 + 0.126;
				for (var i = 0; i < 3; i++)
					s.Play(drop + 0.06 * i, "figure_drop", 0);
				s.Play(drop + 0.06 * 2 + 0.18 + 0.08, "figure_drop", 1);
			}
		}),
		new("13-flow.wav", 75, s =>
		{
			// The whole flow: splash, the title's mood, menu and settings, a run starting (the band comes in on part
			// A), a won fight, the exit to a choice (part B on the lute), the shop, the doors, a pause, the next fight.
			s.Set(0, c => c.Room = Room.Title);
			s.Play(0.2, "splash");
			s.Play(6, "hover");
			s.Play(6.6, "hover");
			s.Play(7, "click");
			for (var i = 0; i < 6; i++)
				s.Play(8 + 0.09 * i, "slider", 10 - i);
			s.Play(8.8, "test");
			s.Play(10, "toggle", 0);
			s.Play(11, "back");
			s.Play(14, "click");
			s.Play(14.05, "start");
			s.Set(14.1, c => c.Room = Room.Fight);
			var t = s.Cast(19, 4, [1, 2], turn: 2, who: "brute", kill: true);
			s.Play(t, "spin");
			s.Play(t + 0.12, "victory");
			for (var i = 0; i < 4; i++)
				s.Play(t + 0.82 + 0.05 * i, "gain", i);
			s.Play(t + 1.28, "gold");
			s.Play(t + 1.0, "cover", 7);
			s.Set(t + 1.5, c => c.Room = Room.Choice);
			s.Play(t + 1.5, "panel_in");
			for (var i = 0; i < 3; i++)
				s.Play(t + 1.6 + 0.05 * i, "deal", i);
			s.Play(t + 9, "take");
			s.Set(t + 9.5, c => c.Room = Room.Shop);
			s.Play(t + 9.5, "shop");
			s.Play(t + 15, "coin");
			s.Set(t + 18, c => c.Room = Room.Pause);
			s.Play(t + 18, "pause_in");
			s.Play(t + 22, "pause_out");
			s.Set(t + 22, c => c.Room = Room.Shop);
			s.Set(t + 24, c => c.Room = Room.Doors);
			s.Play(t + 29, "door");
			s.Set(t + 29.3, c => c.Room = Room.Fight);
			s.Play(t + 29.3, "reveal", 7);
		}, SkipIntro: false),
		new("14-volumes.wav", 16, s =>
		{
			// Volumes: the music down to a quarter and back, the effects' test at three levels, the master down.
			for (var k = 0; k < 3; k++)
			{
				var v = 1 - 0.4 * k;
				s.At(1 + k * 1.2, e => e.EffectsVolume = v);
				s.Play(1.05 + k * 1.2, "test");
			}
			s.At(5, e => e.MusicVolume = 0.5);
			s.At(7, e => e.MusicVolume = 0.25);
			s.At(9, e => e.MusicVolume = 1);
			s.At(11, e => e.MasterVolume = 0.5);
			s.At(13, e => e.MasterVolume = 1);
		}),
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
