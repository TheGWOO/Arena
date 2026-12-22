namespace Arena.Game.Sound;

/// <summary>
/// A short electric key. Strike speed drives an inharmonic shoulder that dies before the fundamental.
/// The second mode stays sharper on the high keys. A moving pickup gives a slow, shallow stereo tremolo.
/// </summary>
sealed class KeyVoice(double hz, double velocity, double pan, double gate, double bite) : Voice
{
	readonly double left = Math.Cos((pan + 1) * Math.PI / 4);
	readonly double right = Math.Sin((pan + 1) * Math.PI / 4);
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		phase += Math.Tau * hz * dt;
		var clang = Math.Sin(phase * (2.985 + hz * 0.00006)) * Math.Exp(-u * 16);
		var core = Math.Sin(phase + bite * clang);
		var tine = Math.Sin(phase * 2.003) * 0.22 + 0.19 * Math.Sin(phase * 4.06) * Math.Exp(-u * 11);
		var on = 1 - Math.Exp(-u * 380);
		var damping = Math.Exp(-u * 1.65 - Math.Max(0, u - gate) * 22);
		var colour = (core + tine * bite + 0.15 * clang) * on * damping * velocity;
		var wave = 0.13 * Math.Sin(t * Math.Tau * 2.71);
		return (colour * left * (1 - wave), colour * right * (1 + wave));
	}
}

/// <summary>
/// The head voice. A soft reed-like body grows through the plucked onset. The air pressure curves
/// into each note, throat opens on held vowels, a stopped note lets the tongue through.
/// </summary>
sealed class ReedVoice(double hz, double from, double air, double speed, Param gain) : Voice
{
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		var onset = Math.Exp(-u * 19);
		var width = Math.Clamp((u - 0.13) * 3.8, 0, 1);
		var sway = 0.0045 * width * Math.Sin(Math.Tau * (u * speed + 0.2 * u * u));
		var glide = (from - hz) * Math.Exp(-u * 52);
		phase += Math.Tau * (hz * (1 + sway) + glide) * dt;
		var ripple = Math.Sin(phase * 1.003) * (0.32 * air + 0.48 * onset);
		var body = Math.Sin(phase + ripple) + 0.14 * Math.Sin(3 * phase - 0.22 * width);
		var edge = 0.19 * Math.Sin(2.011 * phase + 1.1) * (0.55 + onset);
		var breath = gain.At(t) * (1 - 0.045 * width * Math.Sin(Math.Tau * u * speed));
		return ((body + edge) * breath, (body + edge * 0.58) * breath);
	}
}

/// <summary>
/// Plucked low string. The note first stretches, then settles into the board. The thumb and the
/// released harmonics decay independently. Keep the low end in the centre.
/// </summary>
sealed class ThumbVoice(double hz, double velocity, double gate, double growl) : Voice
{
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		var attack = Math.Exp(-u * 24);
		phase += Math.Tau * hz * dt * (1 + 0.037 * attack);
		var body = Math.Sin(phase);
		var stringTone = Math.Sin(phase * 2.001 - 0.3) * (0.42 + growl)
			+ Math.Sin(phase * 3.004) * (0.21 + growl) + Math.Sin(phase * 5.013) * 0.24 * attack;
		var damping = Math.Exp(-u * 1.68 - Math.Max(0, u - gate) * 37);
		var level = velocity * (1 - Math.Exp(-u * 290)) * damping;
		var v = (body + stringTone * Math.Exp(-u * 4)) * level;
		return (v, v);
	}
}
