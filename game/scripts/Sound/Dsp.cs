namespace Arena.Game.Sound;

/// <summary>A value that glides toward its target with a time constant, so no parameter ever jumps.</summary>
sealed class Glide(double value)
{
	public double Value { get; private set; } = value;

	public double Step(double target, double dt, double tau)
	{
		Value += (target - Value) * (1 - Math.Exp(-dt / Math.Max(tau, 1e-4)));
		return Value;
	}

	public void Snap(double value) => Value = value;
}

/// <summary>
/// Reads a synth like a tape: at speed 1 it plays as written; slower is lower and later (the sequencer follows the
/// tape's own time, so the tempo bends with the pitch), and 0 stops it.
/// </summary>
sealed class Tape(Synth source)
{
	const int Chunk = 256;
	const int Mask = 8191;
	readonly float[] ringL = new float[Mask + 1], ringR = new float[Mask + 1];
	readonly float[] chunkL = new float[Chunk], chunkR = new float[Chunk];
	long written;
	double read;

	/// <summary>The time, in the source's seconds, of what is heard now.</summary>
	public double Time => read / source.Rate;

	public (double L, double R) Next(double speed)
	{
		while (written < (long)read + 3)
		{
			source.Render(chunkL, chunkR);
			for (var k = 0; k < Chunk; k++)
			{
				ringL[(written + k) & Mask] = chunkL[k];
				ringR[(written + k) & Mask] = chunkR[k];
			}
			written += Chunk;
		}
		var i = (long)read;
		var f = read - i;
		var a = i & Mask;
		var b = (i + 1) & Mask;
		var l = ringL[a] + (ringL[b] - ringL[a]) * f;
		var r = ringR[a] + (ringR[b] - ringR[a]) * f;
		read += Math.Max(0, speed);
		return (l, r);
	}
}

/// <summary>A small stereo reverb in Freeverb's manner: four damped combs and two all-passes per side.</summary>
sealed class Reverb
{
	static readonly int[] Combs = [1116, 1188, 1277, 1356];
	static readonly int[] AllPasses = [556, 441];
	const int Spread = 23;
	readonly Comb[] combL, combR;
	readonly AllPass[] allL, allR;

	public void Clear()
	{
		foreach (var filter in combL.Concat(combR))
			filter.Clear();
		foreach (var filter in allL.Concat(allR))
			filter.Clear();
	}

	public Reverb(int rate)
	{
		var k = rate / 44100.0;
		combL = [.. Combs.Select(n => new Comb((int)(n * k)))];
		combR = [.. Combs.Select(n => new Comb((int)((n + Spread) * k)))];
		allL = [.. AllPasses.Select(n => new AllPass((int)(n * k)))];
		allR = [.. AllPasses.Select(n => new AllPass((int)((n + Spread) * k)))];
	}

	/// <summary>The wet signal only, for a room size and a damping from 0 to 1.</summary>
	public (double L, double R) Next(double l, double r, double room, double damp)
	{
		var input = (l + r) * 0.03;
		var feedback = 0.7 + 0.28 * room;
		double outL = 0, outR = 0;
		foreach (var c in combL)
			outL += c.Next(input, feedback, damp);
		foreach (var c in combR)
			outR += c.Next(input, feedback, damp);
		foreach (var a in allL)
			outL = a.Next(outL);
		foreach (var a in allR)
			outR = a.Next(outR);
		return (outL, outR);
	}

	sealed class Comb(int length)
	{
		readonly double[] buffer = new double[Math.Max(1, length)];
		int i;
		double store;

		public void Clear()
		{
			Array.Clear(buffer);
			store = 0;
		}

		public double Next(double x, double feedback, double damp)
		{
			var y = buffer[i];
			store = y * (1 - damp) + store * damp;
			buffer[i] = x + store * feedback;
			if (++i == buffer.Length)
				i = 0;
			return y;
		}
	}

	sealed class AllPass(int length)
	{
		readonly double[] buffer = new double[Math.Max(1, length)];
		int i;

		public void Clear() => Array.Clear(buffer);

		public double Next(double x)
		{
			var b = buffer[i];
			buffer[i] = x + b * 0.5;
			if (++i == buffer.Length)
				i = 0;
			return b - x;
		}
	}
}

/// <summary>Lo-fi colour: a soft saturation and a bit-crusher (sample hold and fewer levels), each from 0 to 1.</summary>
sealed class Grit
{
	double holdL, holdR, count;

	public (double L, double R) Next(double l, double r, double drive, double crush)
	{
		if (drive > 0.001)
		{
			// Normalised at a typical level (0.25), so the grit thickens the sound without making it louder.
			var k = 1 + 7 * drive;
			var norm = 0.25 / Math.Tanh(0.25 * k);
			l = l + (Math.Tanh(l * k) * norm - l) * Math.Min(1, drive * 2);
			r = r + (Math.Tanh(r * k) * norm - r) * Math.Min(1, drive * 2);
		}
		if (crush <= 0.001)
			return (l, r);
		count += 1;
		var hold = 1 + crush * 7;
		if (count >= hold)
		{
			count -= hold;
			var levels = Math.Pow(2, 12 - crush * 7);
			holdL = Math.Round(l * levels) / levels;
			holdR = Math.Round(r * levels) / levels;
		}
		var mix = Math.Min(1, crush * 2.5);
		return (l + (holdL - l) * mix, r + (holdR - r) * mix);
	}
}

/// <summary>The last stage: a peak limiter with a fast attack and a slow release, then a soft clip.</summary>
sealed class Limiter(int rate)
{
	readonly double release = Math.Exp(-1.0 / (0.25 * rate));
	double envelope;

	public (float L, float R) Next(double l, double r)
	{
		var peak = Math.Max(Math.Abs(l), Math.Abs(r));
		envelope = peak > envelope ? peak : envelope * release + peak * (1 - release);
		var gain = envelope > 0.8 ? 0.8 / envelope : 1;
		return ((float)Math.Tanh(l * gain), (float)Math.Tanh(r * gain));
	}
}
