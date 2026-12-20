using Godot;

namespace Arena.Game.View;

/// <summary>
/// The first sounds, synthesised once at start-up: toy foley for the board (taps, knocks, cracks) and a glockenspiel
/// for the numbers, one step up a D minor pentatonic scale per hit of the chain (art direction, 3.6). Placeholders
/// until the sound pass of P1's third milestone.
/// </summary>
sealed partial class Sfx : Node
{
	const int Rate = 22050;
	static readonly int[] Pentatonic = [0, 3, 5, 7, 10, 12, 15, 17, 19, 22, 24, 27, 29, 31, 34, 36];

	readonly Dictionary<string, AudioStreamWav> sounds = [];
	readonly List<AudioStreamPlayer> players = [];
	readonly RandomNumberGenerator rng = new() { Seed = 7 };
	int next;

	public bool Muted { get; set; }

	public override void _Ready()
	{
		for (var i = 0; i < 16; i++)
		{
			var p = new AudioStreamPlayer { VolumeDb = -6 };
			AddChild(p);
			players.Add(p);
		}
		sounds["tap"] = Render(0.05, t => Noise() * Env(t, 0.002, 0.025) * 0.5, highpass: 0.6f);
		sounds["whoosh"] = Render(0.12, t => Noise() * Env(t, 0.03, 0.08) * 0.35, lowpass: 0.25f);
		sounds["hit"] = Render(0.2, t => (Noise() * Env(t, 0.001, 0.05) * 0.6) + Tri(Sweep(t, 200, 90, 0.12)) * Env(t, 0.002, 0.12) * 0.6, lowpass: 0.5f);
		sounds["heavy"] = Render(0.3, t => (Noise() * Env(t, 0.001, 0.06) * 0.6) + Tri(Sweep(t, 150, 60, 0.2)) * Env(t, 0.002, 0.2) * 0.8, lowpass: 0.4f);
		sounds["slide"] = Render(0.18, t => Noise() * Env(t, 0.02, 0.15) * 0.3, lowpass: 0.12f);
		sounds["impact"] = Render(0.45, t => (Noise() * Env(t, 0.001, 0.09) * 0.9) + Tri(Sweep(t, 95, 40, 0.3)) * Env(t, 0.002, 0.3) * 0.9, lowpass: 0.3f, crush: 6);
		sounds["explode"] = Render(0.9, t => (Noise() * Env(t, 0.002, 0.8) * 0.9) + Tri(Sweep(t, 70, 30, 0.6)) * Env(t, 0.002, 0.6) * 0.8, lowpass: 0.15f, crush: 5);
		sounds["note"] = Render(1.0, t => Glock(t, 587.33));
		sounds["kill"] = Render(0.5, t => Glock(t, 587.33 * Semis(19)) * 0.6 + Glock(t - 0.06, 587.33 * Semis(15)) * 0.6 + Glock(t - 0.12, 587.33 * Semis(12)) * 0.6);
		sounds["stamp"] = Render(0.8, t => Tri(Sweep(t, 90, 45, 0.3)) * Env(t, 0.002, 0.3) * 0.8
			+ Pluck(t - 0.03, 146.83) + Pluck(t - 0.06, 146.83 * Semis(7)) + Pluck(t - 0.09, 146.83 * Semis(12))
			+ Glock(t - 0.14, 587.33 * Semis(12)) * 0.4);
		sounds["hurt"] = Render(0.35, t => Tri(Sweep(t, 120, 50, 0.25)) * Env(t, 0.002, 0.25) * 0.9 + Noise() * Env(t, 0.001, 0.05) * 0.3, lowpass: 0.2f);
		sounds["drum"] = Render(0.3, t => Math.Sin(Mathf.Tau * Sweep(t, 98, 50, 0.3) * t) * Env(t, 0.004, 0.25) * 0.7);
		sounds["turn"] = Render(0.5, t => Glock(t, 587.33 * Semis(7)) * 0.4 + Glock(t - 0.1, 587.33 * Semis(12)) * 0.4);
		sounds["win"] = Render(1.2, t => Glock(t, 587.33) * 0.4 + Glock(t - 0.08, 587.33 * Semis(5)) * 0.4
			+ Glock(t - 0.16, 587.33 * Semis(7)) * 0.4 + Glock(t - 0.24, 587.33 * Semis(12)) * 0.5);
		sounds["nope"] = Render(0.15, t => Tri(Sweep(t, 220, 180, 0.12)) * Env(t, 0.002, 0.12) * 0.25);
	}

	public void Play(string name, float semitones = 0, float volumeDb = 0)
	{
		if (Muted || !sounds.TryGetValue(name, out var stream))
			return;
		var p = players[next];
		next = (next + 1) % players.Count;
		p.Stream = stream;
		p.PitchScale = Semis(semitones) * (name is "tap" or "hit" or "slide" ? rng.RandfRange(0.95f, 1.05f) : 1);
		p.VolumeDb = -6 + volumeDb;
		p.Play();
	}

	/// <summary>The n-th hit of a chain: one step up the pentatonic scale, in the music's key.</summary>
	public void Note(int step, bool big)
	{
		Play("note", Pentatonic[Math.Min(step, Pentatonic.Length - 1)]);
		if (big)
			Play("note", Pentatonic[Math.Min(step, Pentatonic.Length - 1)] + 7, -6);
	}

	static float Semis(float s) => MathF.Pow(2, s / 12);

	// ---- A tiny synthesiser ----

	double Noise() => rng.RandfRange(-1, 1);

	static double Env(double t, double attack, double decay) =>
		t < 0 ? 0 : t < attack ? t / attack : Math.Exp(-(t - attack) / decay * 3);

	static double Sweep(double t, double f0, double f1, double over) => f0 + (f1 - f0) * Math.Min(1, t / over);

	double phase;

	/// <summary>A triangle wave whose frequency may sweep: its phase advances one sample per call.</summary>
	double Tri(double f)
	{
		phase = (phase + f / Rate) % 1;
		return 4 * Math.Abs(phase - 0.5) - 1;
	}

	double Glock(double t, double f) => t < 0 ? 0
		: (Math.Sin(Mathf.Tau * f * t) * Math.Exp(-t * 3.5) + Math.Sin(Mathf.Tau * f * 2.76 * t) * 0.35 * Math.Exp(-t * 10)
			+ Math.Sin(Mathf.Tau * f * 5.4 * t) * 0.15 * Math.Exp(-t * 25)) * 0.35;

	double Pluck(double t, double f) => t < 0 ? 0
		: (Math.Sin(Mathf.Tau * f * t) + 0.5 * Math.Sin(Mathf.Tau * f * 2 * t) + 0.25 * Math.Sin(Mathf.Tau * f * 3 * t)) * Math.Exp(-t * 6) * 0.25;

	AudioStreamWav Render(double seconds, Func<double, double> voice, float lowpass = 1, float highpass = 0, int crush = 0)
	{
		var n = (int)(seconds * Rate);
		var data = new byte[n * 2];
		double lp = 0, hpPrev = 0, hpOut = 0;
		for (var i = 0; i < n; i++)
		{
			var t = (double)i / Rate;
			var x = voice(t);
			lp += lowpass * (x - lp);
			x = lp;
			if (highpass > 0)
			{
				hpOut = highpass * (hpOut + x - hpPrev);
				hpPrev = x;
				x = hpOut;
			}
			if (crush > 0)
				x = Math.Round(x * (1 << crush)) / (1 << crush);
			var s = (short)Math.Clamp(x * 26000, short.MinValue, short.MaxValue);
			data[i * 2] = (byte)(s & 0xff);
			data[i * 2 + 1] = (byte)((s >> 8) & 0xff);
		}
		phase = 0;
		return new AudioStreamWav { Data = data, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = false };
	}
}
