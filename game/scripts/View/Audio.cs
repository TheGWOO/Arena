using Arena.Game.Fx;
using Arena.Game.Sound;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// Feeds the engine-free <see cref="SoundEngine"/> (sound design) to Godot through one generator on the master bus,
/// which compresses. One sound lives above the whole game, so the theme plays from the splash on and never cuts:
/// the first <c>Audio</c> to enter the tree (an autoload, or the shell's) is <see cref="Instance"/>; any later one
/// (the fight scene's own node) only forwards to it. It keeps running while the game is paused.
/// </summary>
sealed partial class Audio : Node
{
	const int Rate = 44100;
	const float Latency = 0.06f;
	static SoundEngine? shared;
	readonly SoundEngine engine = shared ??= new(Rate, (int)(Time.GetTicksUsec() & 0x7fffffff));

	/// <summary>The sound that plays: the first <c>Audio</c> in the tree.</summary>
	public static Audio? Instance { get; private set; }
	AudioStreamGeneratorPlayback? output;
	float[] left = [], right = [];
	readonly List<(ulong At, string Name, int N)> later = [];

	/// <summary>What the sound follows: heat, danger, the enemy beat, the boss, the run's screen.</summary>
	public SoundContext Context => engine.Context;

	public bool MusicOn => engine.MusicOn;

	/// <summary>Silences effects while a resolution is skipped.</summary>
	public bool Quiet
	{
		get => engine.Quiet;
		set => engine.Quiet = value;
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
		if (AudioServer.GetBusEffectCount(master) == 0)
			AudioServer.AddBusEffect(master, new AudioEffectCompressor { Threshold = -14, Ratio = 4 });
		var player = new AudioStreamPlayer { Stream = new AudioStreamGenerator { MixRate = Rate, BufferLength = Latency }, Bus = "Master" };
		AddChild(player);
		player.Play();
		output = player.GetStreamPlayback() as AudioStreamGeneratorPlayback;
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
		Due();
		if (output is null)
			return;
		var n = Math.Min(output.GetFramesAvailable(), 8192);
		if (n <= 0)
			return;
		if (left.Length < n)
		{
			left = new float[n];
			right = new float[n];
		}
		engine.Render(left.AsSpan(0, n), right.AsSpan(0, n));
		var frames = new Vector2[n];
		for (var i = 0; i < n; i++)
			frames[i] = new Vector2(left[i], right[i]);
		output.PushBuffer(frames);
	}

	public void ToggleMusic() => engine.MusicOn = !engine.MusicOn;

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

	/// <inheritdoc cref="SoundEngine.Lift"/>
	public void Lift(Thing thing, int slot = 0, int rare = 0, string? who = null) => engine.Lift(thing, slot, rare, who);

	/// <inheritdoc cref="SoundEngine.Drop"/>
	public void Drop(Thing thing, int slot = 0, int rare = 0, bool placed = true, string? who = null) =>
		engine.Drop(thing, slot, rare, placed, who);

	/// <inheritdoc cref="SoundEngine.Rare"/>
	public void Rare(int rare) => engine.Rare(rare);

	/// <inheritdoc cref="SoundEngine.Press"/>
	public void Press(Thing thing, int rare = 0) => engine.Press(thing, rare);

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
		var rare = hand.Rarity == Tactile.Tier.Rare ? 1 : 0;
		switch (touch)
		{
			case Tactile.Touch.HoverIn:
				engine.Hover(thing, SlotOf(hand), rare);
				break;
			case Tactile.Touch.Press:
				engine.Press(thing, rare);
				break;
			case Tactile.Touch.Reveal:
				engine.Rare(rare);
				break;
		}
	}

	/// <summary>A plate's place in its row (its card's index), so a sweep along the shelf climbs.</summary>
	static int SlotOf(Node hand)
	{
		for (Node? n = hand; n?.GetParent() is { } parent; n = parent)
		{
			if (parent is Container)
				return n.GetIndex();
		}
		return 0;
	}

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
