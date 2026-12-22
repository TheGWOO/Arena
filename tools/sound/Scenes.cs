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
		Play(t, "cast", 85, who: impact ? "bourrade" : "entaille", other: impact ? "Push" : "None");
		t += 0.085;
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

	/// <summary>Start most tests near the first answer, eight bars into the theme.</summary>
	const double Intro = SoundEngine.Section;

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
			string[] strikers = ["brute", "lanceur", "garde"];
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
			string[] who = ["hero", "chien", "brute", "garde", "colosse", "poudrier", "tonneau", "bomb", "dummy"];
			for (var i = 0; i < who.Length; i++)
			{
				var t = 1 + i * 2.2;
				s.Play(t, "tap", who: who[i]);
				s.Play(t + 0.3, "tap", who: who[i]);
				var struck = who[i];
				s.At(t + 0.7, e => e.Hit(1, false, struck));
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
			t = s.Cast(t + 2.5, 5, [1, 2, 3], turn: 1, who: "garde");
			t = s.Cast(t + 2.5, 6, [1, 2, 3], turn: 2, who: "lanceur", raiseBy: 2);
			s.Cast(t + 2.5, 7, [0, 1, 2, 4], turn: 3, who: "colosse", kill: true, record: true, raiseBy: 2);
		}),
		new("9-rooms.wav", 46, s =>
		{
			s.Cast(1.5, 3, [1]);
			s.Play(6, "away");
			s.Play(6.25, "arrive");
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
			s.Play(37.1, "away");
			s.Set(37.3, c => c.Room = Room.Fight);
			s.Play(37.35, "arrive");
		}),
		new("10-cues.wav", 17, s =>
		{
			s.At(0, e => e.MusicOn = false);
			string[] cues = ["deal", "take", "leave", "panel_in", "panel_out", "away", "arrive", "select", "deselect", "door", "shop", "warn"];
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
			// from 820 ms (260 ms each, 50 apart, `gold` as the last lands); the choice's panel comes in.
			var t = s.Cast(2, 4, [1, 2], turn: 2, who: "brute", kill: true);
			s.Play(t, "spin");
			s.Play(t + 0.12, "victory");
			for (var i = 0; i < 5; i++)
				s.Play(t + 0.82 + 0.05 * i, "gain", i);
			s.Play(t + 0.82 + 0.05 * 4 + 0.26, "gold");
			s.Set(t + 1.5, c => c.Room = Room.Choice);
			s.Play(t + 1.5, "panel_in");
		}),
		new("12-tableau.wav", 12, s =>
		{
			// Twice: the arena slides away, the next one arrives, the enemies drop 60 ms apart, the hero last after
			// 80 ms of silence.
			foreach (var t in new[] { 2.0, 7.0 })
			{
				s.Play(t, "away");
				s.Play(t + 0.35, "arrive");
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
			s.Play(0, "splash");
			s.Play(6, "hover");
			s.Play(6.6, "hover");
			s.Play(7, "click");
			for (var i = 0; i < 6; i++)
				s.Play(8 + 0.09 * i, "slider", 10 - i);
			s.Play(8.8, "test");
			s.Play(10, "toggle", 0);
			s.Play(11, "back");
			s.Play(14, "click");
			s.Set(14.1, c => c.Room = Room.Fight);
			var t = s.Cast(19, 4, [1, 2], turn: 2, who: "brute", kill: true);
			s.Play(t, "spin");
			s.Play(t + 0.12, "victory");
			for (var i = 0; i < 4; i++)
				s.Play(t + 0.82 + 0.05 * i, "gain", i);
			s.Play(t + 1.28, "gold");
			s.Play(t + 1.0, "away");
			s.Set(t + 1.32, c => c.Room = Room.Choice);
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
			s.Play(t + 29.3, "arrive");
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
		new("15-hover.wav", 24, s =>
		{
			// Each thing hovered slowly along a row of five (250 ms on each), then the same row swept fast (20 ms on
			// each: only the last answers), then a pointer trembling on one card's edge (silent after the first).
			s.At(0, e => e.MusicOn = false);
			Thing[] things = [Thing.Card, Thing.Relic, Thing.Pack, Thing.Door, Thing.Token, Thing.Button];
			var t = 2.5;
			foreach (var thing in things)
			{
				for (var i = 0; i < 5; i++)
				{
					var slot = i;
					s.At(t + 0.25 * i, e => e.Hover(thing, slot));
				}
				s.At(t + 1.3, e => e.Unhover());
				t += 1.8;
			}
			string[] figurines = ["hero", "brute", "garde", "colosse", "poudrier", "dummy"];
			for (var i = 0; i < figurines.Length; i++)
			{
				var who = figurines[i];
				s.At(t + 0.3 * i, e => e.Hover(Thing.Figurine, who: who));
			}
			t += 2.5;
			for (var i = 0; i < 5; i++)
			{
				var slot = i;
				s.At(t + 0.02 * i, e => e.Hover(Thing.Card, slot));
			}
			t += 1.2;
			for (var i = 0; i < 8; i++)
			{
				s.At(t + 0.1 * i, e => e.Hover(Thing.Card, 2));
				s.At(t + 0.1 * i + 0.05, e => e.Unhover());
			}
		}, SkipIntro: false),
		new("16-hover-x100.wav", 26, s =>
		{
			// The hundredth time: one card hovered and left every 250 ms, a hundred times, over the music.
			for (var i = 0; i < 100; i++)
			{
				var slot = i % 5;
				s.At(0.5 + 0.25 * i, e => e.Hover(Thing.Card, slot));
				s.At(0.5 + 0.25 * i + 0.15, e => e.Unhover());
			}
		}),
		new("18-rare.wav", 14, s =>
		{
			// Rarity: a common card hovered, a rare one, an epic one; a rare dealt in a row of four; a rare and an epic
			// revealed; a card and a door pressed. Over the antechamber's music.
			s.Set(0, c => c.Room = Room.Choice);
			s.At(1, e => e.Hover(Thing.Card, 1));
			s.At(2, e => e.Hover(Thing.Card, 2, rare: 1));
			s.At(3, e => e.Hover(Thing.Card, 3, rare: 2));
			for (var k = 0; k < 4; k++)
				s.Play(4.5 + 0.05 * k, "deal", k);
			s.At(4.65, e => e.Rare(1));
			s.At(7, e => e.Rare(1));
			s.At(9, e => e.Rare(2));
			s.At(10.5, e => e.Press(Thing.Card));
			s.At(11, e => e.Press(Thing.Door));
		}),
		new("19-aim.wav", 3.5, s =>
		{
			// Aiming at three figurines (the last a lethal aim).
			s.At(0, e => e.MusicOn = false);
			string[] aimed = ["brute", "garde", "colosse"];
			for (var i = 0; i < 3; i++)
			{
				var who = aimed[i];
				var lethal = i == 2;
				s.At(0.5 + 0.6 * i, e => e.Aim(who, lethal));
			}
		}),
		new("21-feel-cues.wav", 12, s =>
		{
			// Feel's moments, lot 1 and 2: a figurine hovered (hero, enemy), the aim locking (empty, on a unit), a cell
			// pressed then the step's tap, a peak hit's slow motion over the band, a ranged spell's trail, an undo.
			s.At(0.5, e => e.Hover(Thing.Figurine, who: "hero"));
			s.At(1.1, e => e.Hover(Thing.Figurine));
			s.Play(2, "aim_lock", 0);
			s.Play(2.6, "aim_lock", 1);
			s.Play(3.4, "cell_press", 0);
			s.Play(3.4, "tap");
			s.Play(4.1, "cell_press", 1);
			var end = s.Cast(5, 6, [0, 1, 2, 3, 4], turn: 3, raiseBy: 2);
			s.Play(5 + 0.39 + 0.3 + 0.246 + 0.2 + 0.18, "slowmo");
			s.Play(end + 0.2, "whoosh", 80);
			s.At(end + 0.28, e => e.Hit(1, false, null));
			s.Play(end + 1, "undo");
		}),
		new("22-run.wav", 50, s =>
		{
			// The whole new layer over a short run, as a player would touch it: the menu's buttons, a fight where the
			// pointer wanders over figurines and the spell bar, aims, casts, the hits and the stamp in front; the
			// victory; a choice where one card is rare; the shop, the doors, a pause; the next fight.
			s.Set(0, c => c.Room = Room.Title);
			s.Play(0, "splash");
			for (var i = 0; i < 4; i++)
			{
				var slot = i;
				s.At(3 + 0.3 * i, e => e.Hover(Thing.Button, slot));
			}
			s.At(4.3, e => e.Cue("slab_down", 40));
			s.At(4.4, e => e.Cue("click"));
			s.Set(4.5, c => c.Room = Room.Fight);
			s.At(4.6, e => e.Cue("arrive"));
			for (var i = 0; i < 3; i++)
				s.At(5.1 + 0.06 * i, e => e.Cue("figure_drop", 0));
			s.At(5.5, e => e.Cue("figure_drop", 1));

			// Turn 1: the pointer looks around, arms a spell, aims, casts.
			string[] board = ["hero", "brute", "lanceur", "garde"];
			for (var i = 0; i < board.Length; i++)
			{
				var who = board[i];
				s.At(7 + 0.45 * i, e => e.Hover(Thing.Figurine, who: who));
			}
			for (var i = 0; i < 4; i++)
			{
				var slot = i;
				s.At(9 + 0.2 * i, e => e.Hover(Thing.Card, slot));
			}
			s.At(9.9, e => e.Press(Thing.Card));
			s.At(9.95, e => e.Cue("select", 2));
			s.At(10.5, e => e.Cue("aim_lock", 0));
			s.At(10.8, e => e.Aim("brute"));
			s.At(11.1, e => e.Aim("garde"));
			s.Play(11.4, "cell_press", 1);
			var t = s.Cast(11.4, 5, [1, 3], turn: 1, who: "garde");
			// The pointer keeps wandering during the cast: it must stay behind.
			for (var k = 0; k < 6; k++)
			{
				var slot = k % 4;
				s.At(12 + 0.35 * k, e => e.Hover(Thing.Card, slot));
			}
			s.Play(t + 0.5, "warn");

			// Turn 2: a ranged spell, a peak hit, the kill, the victory.
			s.At(t + 2, e => e.Hover(Thing.Card, 1));
			s.At(t + 2.3, e => e.Press(Thing.Card));
			s.At(t + 2.35, e => e.Cue("select", 1));
			s.At(t + 2.8, e => e.Aim("brute"));
			s.Play(t + 3.1, "cell_press", 1);
			s.Play(t + 3.3, "whoosh", 80);
			s.Play(t + 3.75, "slide", 210);
			var end = s.Cast(t + 3.3, 7, [0, 1, 2, 3, 4], turn: 3, who: "brute", kill: true, raiseBy: 2);
			s.Play(end, "spin");
			s.Play(end + 0.12, "victory");
			for (var i = 0; i < 4; i++)
				s.Play(end + 0.82 + 0.05 * i, "gain", i);
			s.Play(end + 1.28, "gold");
			s.Play(end + 1.0, "away");
			s.Set(end + 1.32, c => c.Room = Room.Choice);

			// The choice: three cards dealt, the third rare; the pointer sweeps fast, then rests; the rare is taken.
			var c0 = end + 1.6;
			for (var i = 0; i < 3; i++)
				s.Play(c0 + 0.05 * i, "deal", i);
			s.At(c0 + 0.45, e => e.Rare(1));
			for (var i = 0; i < 3; i++)
			{
				var slot = i;
				s.At(c0 + 1.5 + 0.02 * i, e => e.Hover(Thing.Card, slot, slot == 2 ? 1 : 0));
			}
			s.At(c0 + 2.5, e => e.Hover(Thing.Card, 0));
			s.At(c0 + 3.1, e => e.Hover(Thing.Card, 1));
			s.At(c0 + 3.7, e => e.Hover(Thing.Card, 2, 1));
			s.At(c0 + 4.4, e => e.Press(Thing.Card));
			s.At(c0 + 4.45, e => e.Cue("take", 1));
			s.At(c0 + 4.6, e => e.Cue("leave"));

			// The shop: relics and a pack hovered, a token, a coin; a pause; the doors.
			var s0 = c0 + 6;
			s.Set(s0, c => c.Room = Room.Shop);
			s.Play(s0, "shop");
			for (var i = 0; i < 4; i++)
				s.Play(s0 + 0.3 + 0.05 * i, "deal", i);
			s.At(s0 + 1.5, e => e.Hover(Thing.Relic, 0));
			s.At(s0 + 2, e => e.Hover(Thing.Relic, 1, 1));
			s.At(s0 + 2.6, e => e.Hover(Thing.Pack, 2));
			s.At(s0 + 3.2, e => e.Hover(Thing.Token, 0));
			s.At(s0 + 3.8, e => e.Press(Thing.Card));
			s.Play(s0 + 3.85, "coin");
			s.At(s0 + 3.9, e => e.Cue("take"));
			s.Set(s0 + 5, c => c.Room = Room.Pause);
			s.At(s0 + 5, e => e.Cue("pause_in"));
			s.At(s0 + 5.8, e => e.Hover(Thing.Button, 0));
			s.At(s0 + 6.3, e => e.Hover(Thing.Button, 1));
			s.At(s0 + 7, e => e.Cue("pause_out"));
			s.Set(s0 + 7, c => c.Room = Room.Shop);
			s.Set(s0 + 8, c => c.Room = Room.Doors);
			for (var i = 0; i < 2; i++)
				s.Play(s0 + 8.2 + 0.05 * i, "deal", i);
			s.At(s0 + 9.2, e => e.Hover(Thing.Door, 0));
			s.At(s0 + 9.8, e => e.Hover(Thing.Door, 1));
			s.At(s0 + 10.4, e => e.Press(Thing.Door));
			s.Play(s0 + 10.45, "door");
			s.Set(s0 + 10.8, c => c.Room = Room.Fight);
			s.At(s0 + 10.8, e => e.Cue("arrive"));
			s.At(s0 + 13, e => e.Hover(Thing.Figurine, who: "colosse"));
			s.Cast(s0 + 14, 3, [1], turn: 0, who: "colosse");
		}, SkipIntro: false),
		new("23-menus-and-push.wav", 10, s =>
		{
			// The menus' slabs: hovered, pressed (down 40 ms, released 120 ms later) as a click, then as a back; Escape
			// (no slab). Then pushes of one, two and four cells (70 ms a cell).
			s.At(0, e => e.MusicOn = false);
			for (var k = 0; k < 2; k++)
			{
				var t = 0.5 + 1.2 * k;
				var back = k == 1;
				var slot = k;
				s.At(t, e => e.Hover(Thing.Button, slot));
				s.At(t + 0.5, e => e.Cue("slab_down", 40));
				s.At(t + 0.62, e => e.Cue(back ? "back" : "click"));
			}
			s.At(3.2, e => e.Cue("back"));
			int[] cells = [1, 2, 4];
			for (var k = 0; k < cells.Length; k++)
				s.Play(4.5 + 1.5 * k, "slide", 70 * cells[k]);
		}),
		new("20-hover-under-cast.wav", 10, s =>
		{
			// The mix: the pointer wanders over the spell bar during a cast; the hits and the stamp stay in front.
			var end = s.Cast(1, 6, [2, 4], turn: 2, kill: true);
			for (var t = 0.8; t < end + 1; t += 0.32)
			{
				var slot = (int)(t * 3) % 5;
				s.At(t, e => e.Hover(Thing.Card, slot));
			}
		}),
		new("24-content.wav", 24, s =>
		{
			// Phase 4's new things, added as they come: a rock bursts into an explosion; the new figurines' knocks.
			s.Play(0.5, "burst");
			s.Play(0.62, "explode");
			s.Play(1.6, "fall", who: "brute");
			string[] figures = ["caisse", "taureau", "corbeau", "golem", "scarabee", "behemoth"];
			for (var i = 0; i < figures.Length; i++)
				s.Play(2.5 + 0.6 * i, "kill", who: figures[i]);
			s.Play(6.4, "crate");
			s.Play(7.2, "crack", 0);
			s.Play(8, "crack", 1);
			s.Play(9.2, "charge", 4, who: "taureau");
			s.Play(10, "mark", 0);
			s.Play(10.4, "mark", 1);
			s.Play(10.8, "slowed");
			s.Play(11.2, "toll_set");
			s.Play(12, "stage", 2);
			s.Play(12.8, "toll");
			s.Play(13.1, "carry", 3);
			s.Play(13.6, "grew", 1);
			s.Play(13.8, "grew", 2);
			s.Play(14.2, "heart");
			s.Play(15.5, "run_won");
			s.Set(18.5, c => c.Won = true);
			s.Play(21, "endless");
		}),
		new("25-rarity.wav", 16, s => Ladder(s, true)),
		new("26-rarity-dry.wav", 16, s => Ladder(s, false)),
		new("27-legendary-cut.wav", 9, s =>
		{
			// A legendary cut by a click 300 ms after it lands; one cut in its charge (it lands hurried, gilt); one heard
			// whole; then two in a row (the second is gilt).
			s.Set(0, c => c.Room = Room.Choice);
			var land = Row(s, 0.5, 1, Rarity.Legendary);
			s.At(land + 0.3, e => e.Cue("skip"));
			Row(s, 2.5, 1, Rarity.Legendary, skipAt: 0.2);
			Row(s, 4.5, 1, Rarity.Legendary);
			Row(s, 7.5, 0, Rarity.Legendary);
			s.At(7.5 + 0.38 + Kit(1), e => e.Rare(Rarity.Legendary));
		}),
		new("28-rarity-touch.wav", 13, s =>
		{
			// Hovered then taken, common to legendary, over the antechamber.
			s.Set(0, c => c.Room = Room.Choice);
			for (var l = 0; l <= Rarity.Legendary; l++)
			{
				var level = l;
				s.At(0.8 + 0.9 * l, e => e.Hover(Thing.Card, l, level));
				s.Play(6 + 1.4 * l, "take", level);
			}
		}),
		new("29-won-then-legendary.wav", 10, s =>
		{
			// The real sequence: a fight won, the arena slides away, the loot is dealt with a legendary in the middle.
			var t = s.Cast(0.5, 3, [1], turn: 2, who: "brute", kill: true);
			s.Play(t, "spin");
			s.Play(t + 0.12, "victory");
			s.Play(t + 1.4, "away");
			s.Set(t + 1.4, c => c.Room = Room.Choice);
			s.Play(t + 1.75, "arrive");
			Row(s, t + 2.3, 2, Rarity.Legendary);
		}),
		new("30-control.wav", 9, s =>
		{
			s.At(0, e => e.MusicOn = false);
			s.Play(0.35, "pass");
			s.Play(0.94, "turn", 1);
			s.Play(2.5, "pass");
			s.Play(2.62, "tally", 1);
			s.Play(3.54, "turn");
			s.Play(5.1, "warn");
			s.Play(5.6, "drum", who: "brute");
			s.Play(5.72, "hurt");
			s.Play(6.11, "turn");
			s.Play(7.5, "pass");
			s.Play(7.98, "turn", 1);
		}, SkipIntro: false),
		new("31-gestures.wav", 16, s =>
		{
			s.At(0, e => e.MusicOn = false);
			s.Play(0.15, "tap");
			s.Play(0.26, "tap");
			s.Play(0.37, "tap");
			s.Play(1.37, "pass");
			s.Play(1.84, "turn", 1);
			s.Play(2.8, "cast", 85, who: "entaille");
			s.At(2.89, e => e.Hit(0, false, "brute"));
			s.Play(4.1, "slide", 195);
			s.Play(4.3, "impact", who: "brute", other: "wall");
			s.Play(5.45, "hurt");
			s.Play(6.82, "kill", who: "garde");
			s.Play(8.15, "relic");
			s.At(8.17, e => e.Mult(2));
			s.Play(9.49, "block", who: "garde");
			s.Play(10.85, "blink");
			s.Play(12.12, "coin");
			s.Play(13.45, "pay");
			s.Play(14.79, "explode");
		}, SkipIntro: false),
		new("32-cascade.wav", 19, s =>
		{
			s.Set(0, c => c.Boss = true);
			s.Cast(1.2, 1);
			s.Cast(3.3, 5, [0, 2], turn: 1, impact: true);
			s.Cast(7.5, 13, [0, 2, 3, 5, 6, 8, 10], turn: 3, who: "colosse",
				impact: true, kill: true, record: true, raiseBy: 2);
			s.Play(8.6, "relic");
			s.Play(9.6, "explode");
			s.Play(12.7, "run_won");
			s.Set(12.7, c => c.Won = true);
		}),
		new("33-spells.wav", 16, s =>
		{
			s.At(0, e => e.MusicOn = false);
			string[] spells = ["entaille", "tourbillon", "grappin", "harpon", "javelot", "carreau",
				"bourrade", "onde", "flair", "glas", "retour", "echange", "mortier", "bombe", "fracas"];
			for (var i = 0; i < spells.Length; i++)
				s.Play(0.32 + i, "cast", 85, who: spells[i], other: i is 6 or 7 ? "Push" : "None");
		}, SkipIntro: false),
		new("34-title.wav", 25, s =>
		{
			s.Set(0, c => c.Room = Room.Title);
			s.Play(0, "splash");
		}, SkipIntro: false),
		new("35-crossing.wav", 38, s =>
		{
			s.Set(0, c => c.Room = Room.Title);
			s.Set(5.5, c => c.Room = Room.Fight);
			s.Heat.Add((9, 1));
			s.Heat.Add((12, 0));
			s.Set(12.9, c => c.Room = Room.Choice);
			s.Set(17.5, c => c.Room = Room.Shop);
			s.Set(23, c => { c.Room = Room.Fight; c.Boss = true; });
			s.Set(28, c => c.Danger = 0.85f);
			s.Play(32.4, "lose");
			s.Set(32.5, c => c.Room = Room.Doors);
		}, SkipIntro: false),
		new("36-la-fosse.wav", 108, SoundEngine.Album, SkipIntro: false),
		// The same eight bars, with just the room mix changing. Start on exactly the same sample.
		new("37-thinking.wav", Intro + 0.1, _ => { }, SkipIntro: false),
		new("38-heat.wav", Intro + 0.1, s => s.Heat.Add((0, 1)), SkipIntro: false),
		new("39-reward.wav", Intro + 0.1, s => s.Set(0, c => c.Room = Room.Choice), SkipIntro: false),
		new("40-shop.wav", Intro + 0.1, s => s.Set(0, c => c.Room = Room.Shop), SkipIntro: false),
		new("41-colossus.wav", Intro + 0.1, s => s.Set(0, c => c.Boss = true), SkipIntro: false),
		new("42-on-edge.wav", Intro + 0.1, s => s.Set(0, c => c.Danger = 0.92f), SkipIntro: false),
		new("43-pause.wav", Intro + 0.1, s => s.Set(0, c => c.Room = Room.Pause), SkipIntro: false),
		// Listening sketch from the relic study. First the ricochet on a closed shell, then a blast opens it.
		new("44-relics.wav", 6, s =>
		{
			s.Set(0, c => c.Boss = true);
			s.Play(0.35, "mark");
			s.Play(1.0, "cast", 85, who: "javelot", other: "None");
			s.Play(1.0, "bonus");
			s.Play(1.09, "whoosh", 90);
			s.At(1.18, e => { e.Hit(3, true, "corbeau"); e.Chain(1, 3, false); });
			s.Play(1.36, "slowmo");
			s.Play(1.72, "kill", who: "corbeau");
			s.Play(1.92, "mark", 1);
			s.Play(2.02, "grew", 1);
			s.Play(2.02, "resource", who: "Ap");
			s.Play(2.12, "whoosh", 120);
			s.Play(2.12, "bonus");
			s.Play(2.24, "block", who: "scarabee");
			s.At(2.24, e => e.Chain(2, 2, false));
			s.At(2.51, e => e.Stamp(1, false));
			s.Play(3.55, "explode");
			s.At(3.67, e => { e.Mult(2); e.Hit(1, false, "scarabee"); e.Chain(3, 1, true); });
			s.Play(3.67, "shell_open", who: "scarabee");
			s.At(4.1, e => e.Stamp(2, false));
		}),
	];

	/// <summary>The rarities' arrivals, common to legendary, each in a row of three where it comes last (the flow deals by rising tier).</summary>
	static void Ladder(Score s, bool music)
	{
		s.Set(0, c => c.Room = Room.Choice);
		if (!music)
			s.At(0, e => e.MusicOn = false);
		for (var l = 0; l <= Rarity.Legendary; l++)
			Row(s, 1 + 3 * l, 2, l);
	}

	/// <summary>
	/// A row of three cards dealt at <paramref name="t"/> as the flow does (View/Flow.Deal): the one at
	/// <paramref name="slot"/> has <paramref name="level"/>; a rare or legendary one waits its charge first
	/// (<c>rare_slowmo</c>, 170 or 380 ms, RarityFx.Hold), and the cards after it wait as long. A click at
	/// <paramref name="skipAt"/> seconds into the charge hurries it ×4. Returns when the tiered card lands.
	/// </summary>
	static double Row(Score s, double t, int slot, int level, double skipAt = -1)
	{
		var hold = level switch { Rarity.Rare => 0.17, Rarity.Legendary => 0.38, _ => 0 };
		var land = 0.0;
		for (var i = 0; i < 3; i++)
		{
			var start = t + 0.06 + 0.05 * i + (i > slot ? hold : 0);
			var wait = i == slot ? hold : 0;
			if (i == slot && hold > 0)
			{
				var ms = (int)(hold * 1000);
				s.At(start, e => e.Cue("rare_slowmo", ms));
				if (skipAt >= 0)
				{
					s.At(start + skipAt, e => e.Cue("skip"));
					wait = skipAt + (hold - skipAt) / 4;
				}
			}
			s.Play(start + wait, "deal", i);
			if (i == slot)
				land = start + wait + (skipAt >= 0 && i == slot ? 0.045 : 0.18);
		}
		var lv = level;
		s.At(land, e => e.Rare(lv));
		return land;
	}

	/// <summary>When card <paramref name="i"/> lands, from the deal's start (Kit.DealDelay + Kit.DealMs).</summary>
	static double Kit(int i) => 0.06 + 0.05 * i + 0.18;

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
		// Reproduce a dry start even after the warm-up used to reach a particular harmony.
		foreach (var cue in events.Where(e => e.At == 0))
			cue.Do(engine);
		engine.PrimeVolumes();
		events.RemoveAll(e => e.At == 0);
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
