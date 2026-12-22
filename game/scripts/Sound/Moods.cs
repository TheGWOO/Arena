namespace Arena.Game.Sound;

/// <summary>Which screen is up: each bends the theme its own way.</summary>
enum Room { Fight, Choice, Shop, Doors, Title, Pause }

/// <summary>What the game tells the sound, every frame.</summary>
sealed class SoundContext
{
	/// <summary>
	/// The screen: the fight; a choice (reward, pack), the shop, the doors between fights; the title (splash, menu,
	/// settings, the end of a run); the pause.
	/// </summary>
	public Room Room { get; set; }

	/// <summary>The chain's heat, 0 to 1.</summary>
	public float Heat { get; set; }

	/// <summary>How close the hero is to death, 0 (fine) to 1 (one hit left).</summary>
	public float Danger { get; set; }

	public bool EnemyTurn { get; set; }
	public bool Boss { get; set; }

	/// <summary>Rewards and doors: the fight's music heard from the next room. Read as <see cref="Room.Doors"/> when no room is set.</summary>
	public bool BackRoom { get; set; }

	/// <summary>The room the sound follows: <see cref="Room"/>, or the doors for the older back-room flag.</summary>
	public Room Heard => Room == Room.Fight && BackRoom ? Room.Doors : Room;

	public bool Won { get; set; }
}

/// <summary>The music's effect settings for one moment.</summary>
readonly record struct MoodFx(double Cutoff, double Drive, double Crush, double Room, double Gain);

/// <summary>Parallel parts of one score. Each entry is a level, with zero meaning rest.</summary>
readonly record struct Layers(double Chords, double Pulse, double Pad, double Bass, double Kit,
	double Air, double Tune, double LowPulse = 0);

static class Moods
{
	public static MoodFx Target(SoundContext c)
	{
		var room = c.Heard;
		if (room == Room.Pause)
			return new(520, 0.21, 0.6, 0.51, 0.72);
		if (c.Won)
			return new(8100, 0.22, 0.08, 0.31, 0.96);
		if (room == Room.Title)
			return new(6500, 0.29, 0.23, 0.32, 1);
		if (room == Room.Shop)
			return new(2600, 0.28, 0.4, 0.34, 1.04);
		if (room != Room.Fight)
			return new(1170, 0.24, 0.46, 0.4, 1.06);

		var danger = Math.Clamp(c.Danger, 0, 1);
		var heat = Math.Clamp(c.Heat, 0, 1);
		var open = c.Boss ? 2840 : 5400;
		var cutoff = open * (1 - 0.71 * danger) * (c.EnemyTurn ? 0.51 : 1);
		var drive = (c.Boss ? 0.63 : 0.28) + 0.15 * danger + 0.18 * heat;
		var crush = (c.Boss ? 0.53 : 0.2) + 0.25 * danger + (c.EnemyTurn ? 0.16 : 0);
		return new(cutoff + (8500 - cutoff) * heat, drive, crush, 0.29, 1 - heat * 0.055);
	}

	public static Layers LayersOf(SoundContext c)
	{
		var danger = c.Won ? 0 : Math.Clamp(c.Danger, 0, 1);
		var heat = Math.Clamp(c.Heat, 0, 1);
		return c.Heard switch
		{
			Room.Pause => new(0.35, 0, 1, 0, 0, 0, 0),
			Room.Choice or Room.Doors => new(0.86, 0.88, 1.05, 0, 0, 0, 0.57),
			Room.Title => new(1, 1, 1, 0.84, 0.76, 0.93, 1.12),
			Room.Shop => new(0.84, 1.15, 0.65, 0.72, 0, 0.92, 0.78),
			_ when c.Won => new(1, 1, 1.18, 1, 1, 1, 1.08),
			_ => new(1, 0.92 + 0.26 * heat, 1 - 0.21 * heat, 1, 0.93 - 0.35 * danger + 0.2 * heat,
				1 - danger + 0.23 * heat, (1 - danger) * (c.Boss ? 0.68 : 1), c.Boss ? 0.76 : danger),
		};
	}
}
