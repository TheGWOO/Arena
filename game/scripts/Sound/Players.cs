namespace Arena.Game.Sound;

// One waveform family for the whole keyboard. The transient opens the harmonics, then
// the note sinks back to a rounded fundamental. The oscillator never bends at note-on.
sealed class KeyVoice(double hz, double velocity, double pan, double gate, double bite) : Voice
{
	readonly double left = Math.Cos((pan + 1) * Math.PI / 4);
	readonly double right = Math.Sin((pan + 1) * Math.PI / 4);
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		phase += Math.Tau * hz * dt;
		var edge = Math.Exp(-u * 14);
		var core = Math.Sin(phase);
		var odd = Math.Sin(3 * phase) * 0.33 + Math.Sin(5 * phase) * 0.15;
		var edgeWave = Math.Sin(2 * phase + 0.19) + 0.3 * Math.Sin(4 * phase);
		var colour = core + (0.35 + edge * 0.37) * bite * edgeWave + odd * bite * (0.83 + edge);
		colour = 0.56 * colour + 0.48 * Math.Tanh(colour * 1.65);
		var level = velocity * (1 - Math.Exp(-u * 200)) * Math.Exp(-u * 2.45 - Math.Max(0, u - gate) * 37);
		var v = colour * level;
		return (v * left, v * right);
	}
}

// A soft digital pluck. A phase-locked upper octave flashes through the first few samples.
// An independent gain envelope lets victory and the legendary light take the melody.
sealed class GlassVoice(double hz, Param envelope, double light) : Voice
{
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		phase += Math.Tau * hz * dt;
		var sheen = light * Math.Exp(-u * 9.5);
		var a = Math.Sin(phase + (0.23 + 0.63 * sheen) * Math.Sin(phase * 2));
		var edge = (0.46 + 0.29 * sheen) * Math.Sin(2 * phase)
			+ (0.10 + 0.17 * sheen) * Math.Sin(4 * phase) + 0.075 * Math.Sin(5 * phase);
		var halo = 0.075 * Math.Sin(6 * phase) + 0.042 * Math.Sin(7 * phase);
		var g = envelope.At(t) * (1 - Math.Exp(-u * 147)) * Math.Exp(-u * 1.09);
		var side = 0.23 * Math.Sin(phase * 3 + 0.38) * g;
		return ((a + edge + halo) * g + side, (a + edge + halo) * g - side);
	}
}

// Soft takes from a Knight upright. MIDI 57 through 77 in major thirds.
// The score owns the release, including a handoff to an action phrase.
sealed class UprightVoice : Voice
{
	const int Length = 39690;
	static readonly float[] Notes = Load();

	public static void Prepare() => _ = Notes.Length;

	static float[] Load()
	{
		using var file = typeof(UprightVoice).Assembly.GetManifestResourceStream("Arena.Knight")
			?? throw new InvalidDataException("Missing upright notes.");
		using var reader = new BinaryReader(file);
		var pcm = new float[6 * Length];
		for (var i = 0; i < pcm.Length; i++)
			pcm[i] = reader.ReadInt16() / 32768f;
		return pcm;
	}

	readonly int offset, low;
	readonly double speed, shadowSpeed, shadow;
	readonly Param gain;

	public UprightVoice(double hz, Param envelope)
	{
		var midi = Math.Round(69 + 12 * Math.Log2(hz / 440));
		var index = Math.Clamp((int)Math.Round((midi - 57) / 4), 0, 5);
		offset = index * Length;
		speed = 22050 * Math.Pow(2, (midi - 57 - 4 * index) / 12);
		var second = Math.Max(0, index - 3);
		low = second * Length;
		shadowSpeed = 22050 * Math.Pow(2, (midi - 12 - 57 - 4 * second) / 12);
		shadow = Math.Clamp((midi - 63) * 0.023, 0, 0.28);
		gain = envelope;
	}

	static double Sample(int offset, double pos)
	{
		var i = (int)pos;
		if (i >= Length - 1)
			return default;
		var x = Notes[offset + i];
		return x + (Notes[offset + i + 1] - x) * (pos - i);
	}

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		var close = Sample(offset, u * speed);
		var lower = shadow > 0 ? Sample(low, u * shadowSpeed) * shadow * Math.Exp(-u * 1.87) : 0;
		var volume = 4.12 * gain.At(t);
		var main = Math.Tanh(1.47 * close) * 0.69;
		return ((main + lower * 1.12) * volume, (main + lower * 0.88) * volume);
	}
}

// A slowly opening stereo bed. The movement belongs to the upper partials, with the
// fundamental anchored in the centre. Leave the low register to the bass.
sealed class CloudVoice(double hz, double velocity, double gate, double pan) : Voice
{
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		phase += Math.Tau * hz * dt;
		var swell = (1 - Math.Exp(-u * 6.5)) * Math.Exp(-Math.Max(0, u - gate) * 15);
		var shimmer = Math.Sin(t * 2.23 + hz * 0.2);
		var v = velocity * swell;
		// Geometrically tapered harmonics slide through a slow stereo opening.
		var r = 0.61 + 0.085 * shimmer;
		var mid = v * Math.Sin(phase) / (1 + r * r - 2 * r * Math.Cos(phase));
		var side = v * (0.48 * Math.Cos(phase + 0.7 * shimmer) + 0.23 * Math.Cos(phase * 2)) + pan * mid;
		return (mid + side, mid - side);
	}
}

sealed class BassVoice(double hz, double velocity, double gate, double bite) : Voice
{
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		phase += Math.Tau * hz * dt;
		var core = Math.Sin(phase);
		var edge = 0.19 * Math.Sin(phase * 2 - 0.4) + 0.055 * Math.Sin(phase * 3);
		var body = core + edge * (0.63 + bite * Math.Exp(-u * 12));
		var level = velocity * (1 - Math.Exp(-u * 131)) * Math.Exp(-u * 1.19 / gate - Math.Max(0, u - gate * 0.65) * 11);
		return (body * level, body * level);
	}
}

// A shared tone hangs over a change of chord. Only its stereo image moves.
// Narrow steps in the side signal leave a little digital grain behind the dry centre.
sealed class RibbonVoice(double hz, double velocity, double beat) : Voice
{
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		phase += Math.Tau * hz * dt;
		var motion = Math.Sin(t * Math.Tau * 0.57);
		var sweep = 0.88 + 0.12 * Math.Sin(t * Math.Tau * 0.37);
		var side = 0.47 * Math.Sin(phase + 1.35 + motion) + 0.19 * Math.Sin(2 * phase - motion);
		side = Math.Round(side * 23) / 23;
		var body = Math.Sin(phase) + 0.26 * Math.Sin(2 * phase) + 0.12 * Math.Sin(3 * phase);
		var rise = Math.Min(1, u / 0.39);
		var fall = Math.Clamp((End - t) / 0.33, 0, 1);
		var distance = u % beat;
		var pump = 0.22 * (1 - Math.Exp(-distance * 390)) * Math.Exp(-distance * 13);
		var g = velocity * sweep * rise * fall * (1 - pump);
		return (g * (body + side), g * (body - side));
	}
}
