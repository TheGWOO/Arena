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

// The tune has two registers. The struck upper partials recede into an octave
// that swells on held notes. Keep the centre pitch fixed as the reflection moves.
sealed class PrismVoice(double hz, Param envelope, double light) : Voice
{
	readonly double colour = light * Math.Min(1, Math.Pow(370 / hz, 2));
	readonly double wire = light * Math.Min(1, 485 / hz);
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		phase += Math.Tau * hz * dt;
		var pick = Math.Exp(-u * 10);
		var bloom = 1 - Math.Exp(-u * 9);
		var breath = Math.Sin(t * 30 + 0.7 * Math.Sin(t * 1.8)) * bloom;
		var arc = 2 * phase + 0.32 * breath;
		var octave = Math.Sin(arc);
		var body = Math.Sin(phase + 0.31 * pick * octave) * (1 - 0.38 * colour * bloom);
		var stroke = 0.37 * Math.Sin(3.001 * phase - 0.18) + 0.29 * Math.Sin(4.003 * phase + 1.7)
			+ pick * (0.25 * Math.Sin(6.009 * phase + 0.6) + 0.21 * Math.Sin(7.014 * phase - 1.2));
		var sway = Math.Sin(6.6 * u + 0.45 * Math.Sin(t * 1.7));
		var upper = octave * (0.47 + 0.64 * bloom - 0.24 * sway * sway) + 0.12 * Math.Sin(2 * arc + 0.35);
		var mid = body + colour * upper + wire * pick * stroke;
		var side = 0.54 * colour * Math.Cos(arc) * sway;
		var g = envelope.At(t) * (1 - Math.Exp(-u * 208)) * Math.Exp(-u * 0.62);
		return ((mid + side) * g, (mid - side) * g);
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
		var edge = 0.29 * Math.Sin(phase * 2 - 0.4) + 0.19 * Math.Sin(phase * 3) + 0.12 * Math.Sin(phase * 4);
		var body = core + edge * (0.48 + bite * Math.Exp(-u * 6));
		var level = velocity * (1 - Math.Exp(-u * 176)) * Math.Exp(-u * 0.82 - Math.Max(0, u - gate) * 32);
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
