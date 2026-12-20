using Arena.Game.Sound;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// Feeds the engine-free <see cref="SoundEngine"/> (sound design) to Godot through one generator on the master bus,
/// which compresses. The fight screen sets the <see cref="Context"/> every frame and calls <see cref="Play"/>.
/// </summary>
sealed partial class Audio : Node
{
	const int Rate = 44100;
	const float Latency = 0.06f;
	readonly SoundEngine engine = new(Rate, (int)(Time.GetTicksUsec() & 0x7fffffff));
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

	public override void _Ready()
	{
		var master = AudioServer.GetBusIndex("Master");
		if (AudioServer.GetBusEffectCount(master) == 0)
			AudioServer.AddBusEffect(master, new AudioEffectCompressor { Threshold = -14, Ratio = 4 });
		var player = new AudioStreamPlayer { Stream = new AudioStreamGenerator { MixRate = Rate, BufferLength = Latency }, Bus = "Master" };
		AddChild(player);
		player.Play();
		output = player.GetStreamPlayback() as AudioStreamGeneratorPlayback;
	}

	public override void _Process(double delta)
	{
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
		later.Add((Time.GetTicksMsec() + (ulong)delayMs, name, n));
	}

	void Due()
	{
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
