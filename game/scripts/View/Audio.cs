using Arena.Game.Fx;
using Arena.Game.Sound;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// Feeds the engine-free <see cref="SoundEngine"/> (sound design) to Godot through one generator on the master bus.
/// One sound lives above the whole game, so the theme plays from the splash on and never cuts:
/// the first <c>Audio</c> to enter the tree (an autoload, or the shell's) is <see cref="Instance"/>; any later one
/// (the fight scene's own node) only forwards to it. It keeps running while the game is paused.
/// </summary>
sealed partial class Audio : Node
{
	const int Rate = 44100;
	// The headless mixer drains 4096 frames in one go. Keep interactive playback much closer
	// to the playhead. BufferLength is capacity, the high-water mark sets the actual queue.
	readonly int queue = AudioServer.GetDriverName() == "Dummy" ? 4608 : 2304;
	float Latency => (float)queue / Rate;
	static SoundEngine? shared;
	readonly SoundEngine engine = shared ??= new(Rate, (int)(Time.GetTicksUsec() & 0x7fffffff));

	/// <summary>The sound that plays: the first <c>Audio</c> in the tree.</summary>
	public static Audio? Instance { get; private set; }
	AudioStreamPlayer? player;
	AudioStreamGeneratorPlayback? output;
	AudioEffectRecord? recorder;
	string? recordingPath;
	const int Block = 256;
	readonly Vector2[] frames = new Vector2[Block];
	readonly float[] left = new float[Block], right = new float[Block];
	bool firstFrame = true;
	bool starting = true;
	int capacity;
	readonly List<(ulong At, string Name, int N)> later = [];

	/// <summary>What the sound follows: heat, danger, the enemy beat, the boss, the run's screen.</summary>
	public SoundContext Context => engine.Context;

	/// <summary>Silences effects while a resolution is skipped.</summary>
	public bool Quiet
	{
		get => engine.Quiet;
		set
		{
			if (value && !engine.Quiet)
				(Instance ?? this).later.RemoveAll(c => c.Name == "slowmo");
			engine.Quiet = value;
		}
	}

	/// <summary>The player's volumes, 0 to 1 as sliders read them (sound design, Volumes).</summary>
	public double MasterVolume
	{
		get => engine.MasterVolume;
		set => engine.MasterVolume = value;
	}

	public double MusicVolume
	{
		get => engine.MusicVolume;
		set => engine.MusicVolume = value;
	}

	public double EffectsVolume
	{
		get => engine.EffectsVolume;
		set => engine.EffectsVolume = value;
	}

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		if (Instance is not null && IsInstanceValid(Instance) && Instance != this)
			return;
		Instance = this;
		Tactile.Touched += Touched;
		var master = AudioServer.GetBusIndex("Master");
		// Headroom, ducking and limiting live in SoundEngine, as in the offline renderer.
		// Record only an explicit scripted playtest. This taps the game bus, never the microphone.
		var args = OS.GetCmdlineUserArgs();
		var index = Array.IndexOf(args, "--record-mix");
		if (index >= 0 && index + 1 < args.Length && args.Contains("--play"))
		{
			recordingPath = args[index + 1];
			recorder = new AudioEffectRecord { Format = AudioStreamWav.FormatEnum.Format16Bits };
			AudioServer.AddBusEffect(master, recorder);
		}
		player = new AudioStreamPlayer { Stream = new AudioStreamGenerator { MixRate = Rate, BufferLength = 0.12f }, Bus = "Master" };
		AddChild(player);
	}

	/// <summary>Let the mixer drain its last buffer before the tree shuts down.</summary>
	public async Task StopOutput()
	{
		if (Instance is { } owner && owner != this)
		{
			await owner.StopOutput();
			return;
		}
		if (recorder is not null && output is not null)
		{
			recorder.SetRecordingActive(false);
			var result = recorder.GetRecording().SaveToWav(recordingPath!);
			GD.Print($"Recorded master: {recordingPath} ({result}), generator skips: {output?.GetSkips()}");
			recorder = null;
		}
		starting = false;
		player?.Stop();
		var playback = output;
		output = null;
		// A fixed-fps script can run many times faster than the mixer. Drain on real time
		// and keep the playback alive until the mixer has seen Stop.
		await Task.Delay((int)Math.Ceiling(1000 * Latency * 2));
		playback?.Dispose();
	}

	public override void _ExitTree()
	{
		if (Instance != this)
			return;
		Tactile.Touched -= Touched;
		Instance = null;
	}

	public override void _Process(double delta)
	{
		if (Instance != this)
			return;
		// First layout, shader setup and loading the board can take longer than the entire output queue.
		// Leave them one frame before publishing any audio. Keep the normal latency once play starts.
		if (firstFrame)
		{
			firstFrame = false;
			return;
		}
		Due();
		// Prime once the room and user volumes are known. Compile and render the first notes
		// before starting the player so booting the scene cannot starve the device.
		if (starting && player is not null)
		{
			starting = false;
			engine.PrimeVolumes();
			var first = new Vector2[queue];
			for (var i = 0; i < first.Length; i += Block)
			{
				FillBlock();
				frames.CopyTo(first, i);
			}
			// Publish a full queue atomically. The driver can otherwise pull its first packet
			// halfway through the fill, leaving a gap right after the opening gesture.
			AudioServer.Lock();
			try
			{
				recorder?.SetRecordingActive(true);
				player.Play();
				output = (AudioStreamGeneratorPlayback)player.GetStreamPlayback();
				capacity = output.GetFramesAvailable();
				output.PushBuffer(first);
			}
			finally
			{
				AudioServer.Unlock();
			}
			if (recorder is not null)
				GD.Print($"Audio: {AudioServer.GetDriverName()}, capacity {capacity}, queue {queue}");
		}
		if (output is null)
			return;
		var count = (queue - (capacity - output.GetFramesAvailable())) / Block;
		for (var i = 0; i < count; i++)
		{
			FillBlock();
			output.PushBuffer(frames);
		}
	}

	void FillBlock()
	{
		engine.Render(left, right);
		for (var i = 0; i < Block; i++)
			frames[i] = new Vector2(left[i], right[i]);
	}

	/// <inheritdoc cref="SoundEngine.Play"/>
	public void Play(string name, int n = 0, bool big = false, string? who = null, string? other = null) =>
		engine.Play(name, n, big, who, other);

	/// <inheritdoc cref="SoundEngine.Hit"/>
	public void Hit(int tier, bool lethal, string? who) => engine.Hit(tier, lethal, who);

	/// <inheritdoc cref="SoundEngine.Chain"/>
	public void Chain(int step, int tier, bool figure) => engine.Chain(step, tier, figure);

	/// <inheritdoc cref="SoundEngine.Mult"/>
	public void Mult(long mult) => engine.Mult(mult);

	/// <inheritdoc cref="SoundEngine.Stamp"/>
	public void Stamp(int tier, bool record = false) => engine.Stamp(tier, record);

	// ---- Touch (sound design, Touch): call on the gesture; dwell, throttle and variation are the sound's job ----

	/// <inheritdoc cref="SoundEngine.Hover"/>
	public void Hover(Thing thing, int slot = 0, int rare = 0, string? who = null) => engine.Hover(thing, slot, rare, who);

	/// <inheritdoc cref="SoundEngine.Unhover"/>
	public void Unhover() => engine.Unhover();

	/// <summary>
	/// A plate in the hand (cartes' contract, Fx/Tactile): hovered, pressed, revealed. Leaving and releasing are
	/// silent, as is a rare plate's idle twinkle; taking it is the flow's <c>take</c>. Leaving does not cancel a hover
	/// not yet heard: the next plate's hover may come first in the frame, and the dwell already hushes a fast sweep.
	/// </summary>
	void Touched(Tactile hand, Tactile.Touch touch)
	{
		var thing = hand.Kind switch
		{
			"relic" => Thing.Relic,
			"pack" => Thing.Pack,
			"door" => Thing.Door,
			_ => Thing.Card,
		};
		var rare = Level(hand.Rarity);
		switch (touch)
		{
			case Tactile.Touch.HoverIn:
				engine.Hover(thing, hand.Slot, rare);
				break;
			case Tactile.Touch.Press:
				engine.Press(thing);
				break;
			case Tactile.Touch.Reveal:
				engine.Rare(rare);
				break;
		}
	}

	/// <summary>A plate's tier as the sound's rarity level (0 common to 3 legendary), by its name: <c>Cue("take", Level(…))</c>.</summary>
	public static int Level(Tactile.Tier tier) => Rarity.Of(tier.ToString());

	/// <inheritdoc cref="SoundEngine.Aim"/>
	public void Aim(string? who, bool lethal = false) => engine.Aim(who, lethal);

	/// <summary>
	/// After <c>Cue("victory")</c>: in how many milliseconds the music opens with its phrase (on the theme's pulse, so
	/// it varies, about 330 to 600 ms), output latency included. The picture's light lands on it.
	/// </summary>
	public int OpensInMs => engine.OpensInMs + (int)(Latency * 1000);

	/// <summary>
	/// Plays a cue (<see cref="SoundEngine.Cue"/>) now, or <paramref name="delayMs"/> later: the visual's transition
	/// kit announces each moment with its own delay, so sound and picture share one timing.
	/// </summary>
	public void Cue(string name, int n = 0, int delayMs = 0)
	{
		if (Quiet)
			return;
		if (delayMs <= 0)
		{
			engine.Cue(name, n);
			return;
		}
		var owner = Instance ?? this;
		owner.later.Add((Time.GetTicksMsec() + (ulong)delayMs, name, n));
	}

	/// <summary>Drops the cues waiting to play and fades out what rings (a run abandoned). The music goes on.</summary>
	public void Silence()
	{
		(Instance ?? this).later.Clear();
		engine.Silence();
	}

	void Due()
	{
		// Paused: delayed cues wait and play on resume.
		if (engine.Context.Room == Room.Pause)
			return;
		var now = Time.GetTicksMsec();
		for (var i = 0; i < later.Count; i++)
		{
			if (later[i].At > now)
				continue;
			engine.Cue(later[i].Name, later[i].N);
			later.RemoveAt(i--);
		}
	}
}
