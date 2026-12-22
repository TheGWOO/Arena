namespace Arena.Game.Sound;

sealed partial class SoundEngine
{
	public const double Section = 8 * 6 * Eighth;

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
		s.Heat.Add((41.75 * bar, 0.44f));
		s.Heat.Add((44 * bar, 0.21f));
		s.Heat.Add((46.25 * bar, 0));
		s.Set(46 * bar - 0.2, c => c.Danger = 0.7f);
		s.Set(48 * bar - 0.2, c => { c.Boss = false; c.Danger = 0; c.Won = true; });
		s.Heat.Add((47.85 * bar, 0.93f));
		s.Heat.Add((54 * bar, 0));
		s.Set(56 * bar - 0.2, c => { c.Won = false; c.Room = Room.Title; });
		s.Set(60 * bar - 0.2, c => c.Room = Room.Shop);
		s.At(64 * bar - 0.15, e => e.Resolve());
	}

	void Resolve()
	{
		music.BeforeBlock = null;
		var t = origin + Form.Length * 48 * Eighth;
		Low(0, t, 5 * Eighth, 0.15);
		Low(7, t + 6 * Eighth, 2 * Eighth, 0.083);
		foreach (var n in Ch["Dm9"].Voicing)
			Key(music, St(D3, n), t, 3 * Eighth, 0.059, n < 7 ? -0.3 : 0.3, 0.69);
		Solo(music, St(D4, -5), t + Eighth, 0.8 * Eighth, 0.072, tune: true);
		Solo(music, D4, t + 2 * Eighth, 1.65 * Eighth, 0.089, tune: true);
		Solo(music, St(D4, 2), t + 4 * Eighth, 2.64 * Eighth, 0.086, tune: true);
		var home = t + 12 * Eighth;
		Low(0, home, 4 * Eighth, 0.121);
		Solo(music, D4, home, 5 * Eighth, 0.083, tune: true);
		foreach (var n in Ch["Dm6"].Voicing)
			Key(music, St(D3, n), home, 6 * Eighth, 0.062, n < 9 ? -0.38 : 0.31, 0.58);
	}
}
