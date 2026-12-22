namespace Arena.Game.Sound;

/// <summary>
/// A value that changes over time like a Web Audio AudioParam: set, exponential ramp, and approach to a target. The
/// mock-up's sounds are written with these, so porting them keeps their shapes.
/// </summary>
sealed class Param(double initial)
{
	readonly List<(double T, double V, int Kind, double Tau)> events = [];

	public Param Set(double v, double t)
	{
		events.Add((t, v, 0, 0));
		return this;
	}

	public Param Exp(double v, double t)
	{
		events.Add((t, Math.Max(v, 1e-6), 1, 0));
		return this;
	}

	public Param Target(double v, double t, double tau)
	{
		events.Add((t, v, 2, tau));
		return this;
	}

	/// <summary>Drops what was planned from <paramref name="t"/> on and glides to silence from there instead.</summary>
	public void FadeOut(double t, double tau)
	{
		var v = At(t);
		var cut = events.FindIndex(e => e.T >= t);
		var ramp = cut >= 0 && events[cut].Kind == 1;
		events.RemoveAll(e => e.T >= t);
		// Exp describes the interval *before* its time. Preserve that interval on handoff.
		events.Add((t, v, ramp ? 1 : 0, 0));
		events.Add((t, 0, 2, tau));
	}

	public double At(double t)
	{
		var v = initial;
		var prev = double.NegativeInfinity;
		for (var i = 0; i < events.Count; i++)
		{
			var e = events[i];
			switch (e.Kind)
			{
				case 0:
					if (t < e.T)
						return v;
					v = e.V;
					prev = e.T;
					break;
				case 1:
					if (t < e.T)
					{
						if (t <= prev || double.IsNegativeInfinity(prev))
							return v;
						var from = Math.Max(Math.Abs(v), 1e-6);
						return from * Math.Pow(e.V / from, (t - prev) / (e.T - prev));
					}
					v = e.V;
					prev = e.T;
					break;
				default:
					if (t < e.T)
						return v;
					var next = i + 1 < events.Count ? events[i + 1].T : double.PositiveInfinity;
					if (t < next)
						return e.V + (v - e.V) * Math.Exp(-(t - e.T) / e.Tau);
					v = e.V + (v - e.V) * Math.Exp(-(next - e.T) / e.Tau);
					prev = next;
					break;
			}
		}
		return v;
	}
}

/// <summary>A biquad filter (lowpass, highpass, bandpass), as Web Audio's, for one channel.</summary>
sealed class Biquad(string type, double q)
{
	double b0, b1, b2, a1, a2, x1, x2, y1, y2, lastF = -1;

	public double Next(double x, double f, double rate)
	{
		if (Math.Abs(f - lastF) > 0.5)
			Tune(f, rate);
		var y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
		x2 = x1;
		x1 = x;
		y2 = y1;
		y1 = y;
		return y;
	}

	void Tune(double f, double rate)
	{
		lastF = f;
		f = Math.Clamp(f, 10, rate * 0.45);
		var w0 = 2 * Math.PI * f / rate;
		var cos = Math.Cos(w0);
		var alpha = Math.Sin(w0) / (2 * Math.Max(q, 0.05));
		double n0, n1, n2;
		switch (type)
		{
			case "lowpass":
				(n0, n1, n2) = ((1 - cos) / 2, 1 - cos, (1 - cos) / 2);
				break;
			case "highpass":
				(n0, n1, n2) = ((1 + cos) / 2, -(1 + cos), (1 + cos) / 2);
				break;
			default:
				(n0, n1, n2) = (alpha, 0, -alpha);
				break;
		}
		var a0 = 1 + alpha;
		b0 = n0 / a0;
		b1 = n1 / a0;
		b2 = n2 / a0;
		a1 = -2 * cos / a0;
		a2 = (1 - alpha) / a0;
	}
}

/// <summary>One sounding thing: it starts at a time, adds itself to the mix, and ends.</summary>
abstract class Voice
{
	public double Start { get; init; }
	public double End { get; init; }

	/// <summary>Plays through the lute's echo (music only).</summary>
	public bool Lute { get; init; }

	public abstract (double L, double R) Next(double t, double dt);

	protected static (double, double) Pan(double v, double pan)
	{
		var x = (pan + 1) / 2 * Math.PI / 2;
		return (v * Math.Cos(x), v * Math.Sin(x));
	}
}

/// <summary>An oscillator with a gain envelope, an optional pitch sweep, detune, pan and vibrato.</summary>
sealed class ToneVoice : Voice
{
	public required string Type { get; init; }
	public required Param F { get; init; }
	public required Param Gain { get; init; }
	public double Detune { get; init; }
	public double PanPos { get; init; }
	public bool Panned { get; init; }
	public Param? VibratoDepth { get; init; }
	public double VibratoRate { get; init; }
	public double Level { get; init; } = 1;
	double phase, lfo;
	double? detuneFactor;

	public override (double L, double R) Next(double t, double dt)
	{
		detuneFactor ??= Math.Pow(2, Detune / 1200);
		var f = F.At(t) * detuneFactor.Value;
		if (VibratoDepth is { } depth)
		{
			lfo += VibratoRate * dt;
			f += depth.At(t) * Math.Sin(2 * Math.PI * lfo);
		}
		phase += f * dt;
		phase -= Math.Floor(phase);
		var w = Type switch
		{
			"sine" => Math.Sin(2 * Math.PI * phase),
			"triangle" => 1 - 4 * Math.Abs(phase - 0.5),
			_ => 2 * phase - 1,
		};
		var v = w * Gain.At(t) * Level;
		return Panned ? Pan(v, PanPos) : (v, v);
	}
}

/// <summary>Filtered noise with a gain envelope.</summary>
sealed class NoiseVoice : Voice
{
	public required Biquad Filter { get; init; }
	public required Param F { get; init; }
	public required Param Gain { get; init; }
	public required float[] Noise { get; init; }
	public int Offset { get; init; }
	public double Rate { get; init; }
	int i;

	public override (double L, double R) Next(double t, double dt)
	{
		var x = Noise[(Offset + i++) % Noise.Length];
		var v = Filter.Next(x, F.At(t), Rate) * Gain.At(t);
		return (v, v);
	}
}

/// <summary>A sample played once: the lute's plucked string.</summary>
sealed class SampleVoice : Voice
{
	public required float[] Data { get; init; }
	public double Gain { get; init; }
	int i;

	public override (double L, double R) Next(double t, double dt)
	{
		if (i >= Data.Length)
			return (0, 0);
		var v = Data[i++] * Gain;
		return (v, v);
	}
}

/// <summary>The pad: each voice two detuned saws, darkened by a filter that breathes, entering and leaving slowly.</summary>
sealed class PadVoice : Voice
{
	public required ToneVoice[] Saws { get; init; }
	public required Param Gain { get; init; }
	public double Cutoff { get; init; }
	readonly Biquad left = new("lowpass", 0.6), right = new("lowpass", 0.6);
	public double Rate { get; init; }

	public override (double L, double R) Next(double t, double dt)
	{
		double l = 0, r = 0;
		foreach (var s in Saws)
		{
			var (a, b) = s.Next(t, dt);
			l += a;
			r += b;
		}
		var f = Cutoff + 260 * Math.Sin(2 * Math.PI * 0.18 * (t - Start));
		var g = Gain.At(t);
		return (left.Next(l, f, Rate) * g, right.Next(r, f, Rate) * g);
	}
}

/// <summary>A sum of voices sharing one envelope: the bass (sine and triangle), the flute (three oscillators).</summary>
sealed class GroupVoice : Voice
{
	public required Voice[] Parts { get; init; }
	public Param? Gain { get; init; }

	public override (double L, double R) Next(double t, double dt)
	{
		double l = 0, r = 0;
		foreach (var p in Parts)
		{
			var (a, b) = p.Next(t, dt);
			l += a;
			r += b;
		}
		var g = Gain?.At(t) ?? 1;
		return (l * g, r * g);
	}
}

/// <summary>
/// A tiny synthesizer: voices scheduled in seconds on its own sample clock, mixed into stereo blocks (unclipped: the chain after it limits), with the lute's
/// ping-pong echo (two eighths, darkened at each repeat).
/// </summary>
sealed class Synth(int rate, double echoDelay = 0)
{
	readonly List<Voice> voices = [];
	readonly List<Voice> pending = [];
	readonly double[] echoL = new double[Math.Max(1, (int)(echoDelay * rate))];
	readonly double[] echoR = new double[Math.Max(1, (int)(echoDelay * rate))];
	readonly Biquad echoLp = new("lowpass", 0.7);
	int echoPos;
	long sample;

	public int Rate { get; } = rate;

	/// <summary>The time of the next sample to be rendered, in seconds.</summary>
	public double Now => (double)sample / Rate;

	public void Add(Voice v)
	{
		lock (pending)
			pending.Add(v);
	}

	public void Clear()
	{
		lock (pending)
			pending.Clear();
		voices.Clear();
	}

	/// <summary>Called before each block with the block's start time and length, to schedule what falls in it.</summary>
	public Action<double, double>? BeforeBlock { get; set; }

	public void Render(Span<float> left, Span<float> right)
	{
		var dt = 1.0 / Rate;
		BeforeBlock?.Invoke(Now, left.Length * dt);
		lock (pending)
		{
			voices.AddRange(pending);
			pending.Clear();
		}
		var echoOn = echoDelay > 0;
		for (var i = 0; i < left.Length; i++)
		{
			var t = (double)(sample + i) / Rate;
			double l = 0, r = 0, lute = 0;
			foreach (var v in voices)
			{
				if (t < v.Start || t > v.End)
					continue;
				var (a, b) = v.Next(t, dt);
				if (v.Lute && echoOn)
					lute += a;
				l += a;
				r += b;
			}
			if (echoOn)
			{
				// send 0.3 → lowpass 1800 → delay → left (pan -0.7) → delay → right (pan 0.7) → feedback 0.32
				var first = echoL[echoPos];
				var second = echoR[echoPos];
				var input = echoLp.Next(0.3 * lute + 0.32 * second, 1800, Rate);
				echoR[echoPos] = first;
				echoL[echoPos] = input;
				echoPos = (echoPos + 1) % echoL.Length;
				l += first * 0.97 + second * 0.24;
				r += first * 0.24 + second * 0.97;
			}
			left[i] = (float)l;
			right[i] = (float)r;
		}
		sample += left.Length;
		var now = Now;
		voices.RemoveAll(v => v.End < now);
	}
}
