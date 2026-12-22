namespace Arena.Game.Sound;

/// <summary>
/// A brush crossing a surface. Pressure rises to a crest, then trails off as the same motion sweeps
/// the resonant band and moves the sound a little in stereo. Roughness follows changing patches
/// of grain. The contact keeps moving even on the long slopes of the envelope.
/// </summary>
sealed class Brush(float[] noise, int offset, int rate, double from, double to, double crest, double gain,
	double spread, double grain, double resonance) : Voice
{
	readonly Biquad band = new("bandpass", resonance);
	readonly int texture = offset;
	int read = offset;
	double pressure = 1;

	public override (double L, double R) Next(double t, double dt)
	{
		var u = (t - Start) / (End - Start);
		var slope = u < crest ? u / crest : (1 - u) / (1 - crest);
		var envelope = slope * slope * (3 - 2 * slope);
		var pan = (2 * u - 1) * spread;
		var hz = from + (to - from) * u;
		// Interpolate the pressure at grain boundaries. A fine texture is carried by the band itself.
		var p = (t - Start) * grain;
		var i = (texture + (int)p) % noise.Length;
		var ripple = noise[i] + (noise[(i + 1) % noise.Length] - noise[i]) * (p - (int)p);
		pressure += (1 + 0.6 * ripple - pressure) * Math.Min(1, dt * 2000);
		var x = band.Next(noise[read], hz, rate) * gain * envelope * pressure;
		if (++read == noise.Length)
			read = 0;
		return (x * (1 - pan), x * (1 + pan));
	}
}
