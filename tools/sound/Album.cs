namespace Arena.Game.Sound;

sealed partial class SoundEngine
{
	/// <summary>Listening arrangement. Let the score play one whole form, then resolve the turnaround.</summary>
	public static void Album(Score s)
	{
		const double bar = 6 * Eighth;
		s.At(0, e => e.EffectsVolume = 0);
		s.Set(0, c => c.Room = Room.Title);
		s.Set(8 * bar - 0.2, c => c.Room = Room.Fight);
		s.Heat.Add((15.75 * bar, 0.58f));
		s.Heat.Add((21.5 * bar, 0));
		s.Set(24 * bar - 0.2, c => c.Room = Room.Choice);
		s.Set(28 * bar - 0.2, c => c.Room = Room.Shop);
		s.Set(32 * bar - 0.2, c => c.Room = Room.Fight);
		s.Set(40 * bar - 0.2, c => c.Boss = true);
		s.Set(46 * bar - 0.2, c => c.Danger = 0.7f);
		s.Set(48 * bar - 0.2, c => { c.Boss = false; c.Danger = 0; c.Won = true; });
		s.Heat.Add((47.85 * bar, 0.93f));
		s.Heat.Add((54 * bar, 0));
		s.Set(56 * bar - 0.2, c => { c.Won = false; c.Room = Room.Title; });
		s.Set(60 * bar - 0.2, c => c.Room = Room.Choice);
		s.At(64 * bar - 0.15, e => e.Resolve());
	}

	void Resolve()
	{
		// The last step has been played, but the next downbeat hasn't been queued yet.
		music.BeforeBlock = null;
		var t = origin + 64 * 6 * Eighth;
		Thumb(0, t, 1.24, 0.153);
		foreach (var n in Ch["Dm9"].Voicing)
			Key(music, St(D3, n), t + 0.009 * n, 1.66, 0.049, n < 7 ? -0.3 : 0.3, 0.67);
		Reed(music, St(D4, 7), t + 0.5 * Eighth, 0.23, null, 0.057);
		Reed(music, St(D4, 12), t + 1.5 * Eighth, 0.36, null, 0.064);
		Reed(music, St(D4, 14), t + 3 * Eighth, 0.45, St(D4, 12), 0.053);
		var reply = t + 6 * Eighth;
		Key(music, St(D3, 10), reply, 0.77, 0.084, -0.24, 0.62, true);
		Key(music, St(D3, 9), reply + 0.51, 0.53, 0.072, 0.26, 0.74);
		Key(music, St(D3, 7), reply + 0.85, 0.61, 0.058, -0.11, 0.67);
		var home = reply + 1.74;
		Thumb(0, home, 1.4, 0.11);
		Reed(music, D4, home + 0.034, 1.65, null, 0.045, true, 0.63);
		foreach (var n in Ch["Dm6"].Voicing)
			Key(music, St(D3, n), home + 0.018 * n, 2.26, 0.057, n < 9 ? -0.38 : 0.31, 0.58);
	}
}
