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
readonly record struct MoodFx(double Cutoff, double Drive, double Crush, double Wow, double Room, double Gain);

/// <summary>Instrumentation changes with the room. Keep danger on the same downbeat.</summary>
readonly record struct Layers(bool Lead = false, bool Bass = false, bool Drum = false, bool Shaker = false,
	bool Keys = false, bool Heartbeat = false, bool Heavy = false);

static class Moods
{
	static readonly MoodFx Calm = new(Cutoff: 4300, Drive: 0.06, Crush: 0, Wow: 0.0007, Room: 0.23, Gain: 1);
	static readonly MoodFx Boss = new(Cutoff: 3650, Drive: 0.25, Crush: 0, Wow: 0.001, Room: 0.29, Gain: 0.92);
	static readonly MoodFx Antechamber = new(Cutoff: 4900, Drive: 0.07, Crush: 0, Wow: 0.0013, Room: 0.31, Gain: 1.07);
	static readonly MoodFx Title = new(Cutoff: 5700, Drive: 0.05, Crush: 0, Wow: 0.0008, Room: 0.29, Gain: 1);
	static readonly MoodFx Pause = new(Cutoff: 770, Drive: 0, Crush: 0, Wow: 0.001, Room: 0.52, Gain: 0.63);
	static readonly MoodFx Bright = new(Cutoff: 9200, Drive: 0, Crush: 0, Wow: 0.0007, Room: 0.34, Gain: 1);

	public static MoodFx Target(SoundContext c)
	{
		var room = c.Heard;
		if (room == Room.Pause)
			return Pause;
		if (c.Won)
			return Bright;
		if (room == Room.Title)
			return Title;
		if (room != Room.Fight)
			return Antechamber;

		var m = c.Boss ? Boss : Calm;
		var d = Math.Clamp(c.Danger, 0, 1);
		var heat = Math.Clamp(c.Heat, 0, 1);
		var cutoff = m.Cutoff * (1 - 0.53 * d) * (c.EnemyTurn ? 0.62 : 1);
		return m with
		{
			Cutoff = cutoff + (8800 - cutoff) * heat * heat,
			Drive = m.Drive + 0.13 * d + (c.EnemyTurn ? 0.11 : 0),
			Wow = m.Wow + 0.001 * d,
		};
	}

	public static Layers LayersOf(SoundContext c)
	{
		var danger = c.Danger > 0.3f && !c.Won;
		return c.Heard switch
		{
			Room.Pause => new(Keys: true),
			Room.Choice or Room.Doors => new(Keys: true),
			Room.Title => new(Lead: true, Bass: true, Shaker: true),
			Room.Shop => new(Bass: true, Shaker: true, Keys: true),
			_ => new(Lead: !danger, Bass: true, Drum: true, Shaker: !danger, Heartbeat: danger, Heavy: c.Boss && !c.Won),
		};
	}
}
