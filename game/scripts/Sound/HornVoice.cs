namespace Arena.Game.Sound;

/// <summary>Two low horns. Tongue the note short, then open the mute and let the air run out.</summary>
sealed class HornVoice(double hz, double gate, double level, double heat, Glide space) : Voice
{
	double phase;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = t - Start;
		var air = (1 - Math.Exp(-u * 88)) * Math.Exp(-1.25 * u - 31 * Math.Max(0, u - gate));
		var scoop = 1 - 0.032 * Math.Exp(-u * 52) - 0.05 * Math.Max(0, u - gate * 0.69);
		phase += Math.Tau * dt * hz * scoop;
		var edge = (0.77 - heat * 0.18) * air;
		var first = Bell(phase, edge);
		var second = Bell(phase * 1.005 + 0.44, edge * 0.86);
		var gain = level * air * space.Value;
		return (gain * (first + 0.38 * second), gain * (second + 0.38 * first));
	}

	static double Bell(double p, double edge)
	{
		var pressure = Math.Sin(p) + edge * (Math.Sin(2 * p) + 0.78 * Math.Sin(3 * p) + 0.67 * Math.Sin(4 * p));
		return Math.Tanh(pressure * (1 + edge)) + edge * 0.4 * Math.Sin(6 * p + 1.5 * pressure);
	}
}
