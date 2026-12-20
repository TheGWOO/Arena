namespace Arena.Game.Sound;

/// <summary>Which screen of the run is up: each bends the theme its own way.</summary>
enum Room { Fight, Choice, Shop, Doors }

/// <summary>What the game tells the sound, every frame.</summary>
sealed class SoundContext
{
	/// <summary>The screen over the board: the fight, a choice (reward, pack), the shop, the doors.</summary>
	public Room Room { get; set; }

	/// <summary>The fight's score threshold, if known: a total is weighed against it (0: by its size alone).</summary>
	public long Goal { get; set; }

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

/// <summary>Which parts of the theme play; read on each bar line.</summary>
readonly record struct Layers(bool Lead, bool Bass, bool Drum, bool Shaker, bool MusicBox, bool Heartbeat, bool Heavy);

/// <summary>
/// One theme, many moods (sound design, Rules): the same notes through other effects and layers. All numbers are
/// prototype defaults, to tune by ear.
/// </summary>
static class Moods
{
	public static readonly MoodFx Calm = new(Cutoff: 1600, Drive: 0, Crush: 0, Wow: 0.0012, Room: 0.28, Gain: 1);
	public static readonly MoodFx Boss = new(Cutoff: 2000, Drive: 0.35, Crush: 0.08, Wow: 0.0012, Room: 0.3, Gain: 0.8);
	public static readonly MoodFx BackRoom = new(Cutoff: 750, Drive: 0, Crush: 0, Wow: 0.002, Room: 0.5, Gain: 1.15);
	public static readonly MoodFx Choice = new(Cutoff: 2400, Drive: 0, Crush: 0, Wow: 0.0018, Room: 0.55, Gain: 0.85);
	public static readonly MoodFx Shop = new(Cutoff: 3000, Drive: 0.12, Crush: 0, Wow: 0.0035, Room: 0.2, Gain: 0.9);
	public static readonly MoodFx Bright = new(Cutoff: 12000, Drive: 0, Crush: 0, Wow: 0.001, Room: 0.32, Gain: 1);

	/// <summary>The settings the music glides toward, before transients (breath, stamp, tape stop).</summary>
	public static MoodFx Target(SoundContext c)
	{
		var room = c.Heard;
		var m = c.Won ? Bright : room switch
		{
			Room.Doors => BackRoom,
			Room.Choice => Choice,
			Room.Shop => Shop,
			_ => c.Boss ? Boss : Calm,
		};
		if (room != Room.Fight || c.Won)
			return m;
		var cutoff = m.Cutoff;
		var drive = m.Drive;
		var crush = m.Crush;
		var wow = m.Wow;
		if (c.EnemyTurn)
		{
			cutoff *= 0.7;
			drive += 0.3;
		}
		var d = Math.Clamp(c.Danger, 0, 1);
		cutoff *= 1 - 0.45 * d;
		wow += 0.006 * d;
		crush += 0.15 * d;
		var heat = Math.Clamp(c.Heat, 0, 1);
		cutoff += (9000 - cutoff) * Math.Pow(heat, 1.5);
		return m with { Cutoff = cutoff, Drive = Math.Min(1, drive), Crush = Math.Min(1, crush), Wow = wow };
	}

	public static Layers LayersOf(SoundContext c)
	{
		switch (c.Heard)
		{
			case Room.Doors:
				return new Layers(Lead: false, Bass: false, Drum: false, Shaker: false, MusicBox: true, Heartbeat: false, Heavy: false);
			case Room.Choice:
				// Suspended: the tune on the music box over pad and lute, a soft bass, no pulse.
				return new Layers(Lead: false, Bass: true, Drum: false, Shaker: false, MusicBox: true, Heartbeat: false, Heavy: false);
			case Room.Shop:
				// A little radio behind the counter: the band without its drum, the tune on the music box.
				return new Layers(Lead: false, Bass: true, Drum: false, Shaker: true, MusicBox: true, Heartbeat: false, Heavy: false);
		}
		var danger = c.Danger > 0.3f && !c.Won;
		return new Layers(Lead: !danger, Bass: true, Drum: true, Shaker: true, MusicBox: false, Heartbeat: danger, Heavy: c.Boss && !c.Won);
	}
}
