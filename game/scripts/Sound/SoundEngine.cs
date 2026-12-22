namespace Arena.Game.Sound;

/// <summary>
/// The game's whole sound, engine-free (sound design): the theme « La fosse » (a slow, lilting 6/8 in D Dorian)
/// played through one chain of moods, and the toy foley and glockenspiel of the board. It renders stereo blocks; the
/// game feeds them to Godot, the sound tool writes them to WAV files.
/// </summary>
sealed partial class SoundEngine
{
	static readonly int[] Dorian = [0, 2, 3, 5, 7, 9, 10];
	const double D2 = 73.42, D3 = 146.83, D4 = 293.66;

	/// <summary>A dotted quarter at 76 beats per minute, in thirds.</summary>
	const double Eighth = 60.0 / 76 / 3;

	const int Block = 64;
	const double MusicLevel = 0.55, SfxLevel = 0.5;

	/// <summary>The music; the board's foley (dry, close); the effects' tones (lute, bells, mallets), which sit in the music's room.</summary>
	readonly Synth music, sfx, tones;

	/// <summary>
	/// The top rarity's moment (sound design, Rarity), on its own bus into the tones' room, so a click can fade it
	/// out whole in 80 ms, lute and swell included.
	/// </summary>
	readonly Synth shine;
	readonly Tape tape;
	readonly Reverb musicRoom, sfxRoom, tonesRoom;
	readonly Grit grit = new();
	readonly Biquad lowL = new("lowpass", 0.8), lowR = new("lowpass", 0.8);
	readonly Limiter limiter;
	readonly float[] noise;
	readonly Dictionary<int, float[]> strings = [];
	readonly Random rnd;
	readonly List<(double T, int[] Voicing, int Root)> chords = [];
	readonly Glide cutoff = new(1600), drive = new(0), crush = new(0), wow = new(0), room = new(0.28), gain = new(1), level = new(1);
	float[] sfxL = new float[Block], sfxR = new float[Block], tonesL = new float[Block], tonesR = new float[Block],
		shineL = new float[Block], shineR = new float[Block];

	/// <summary>The effects' level as the music hears it (a sidechain follower): the music makes room under them.</summary>
	double duck;

	/// <summary>A level on every effect voice being added: lowered when the same cue repeats close together.</summary>
	double voiceGain = 1;

	readonly Dictionary<string, (double At, int Run)> lastCue = [];

	/// <summary>When the theme's first eighth sounded, in the music's time: the grid musical flourishes land on.</summary>
	double origin = -1;

	/// <summary>Until when (music time) a phrase of the victory or a record has the lead: the theme's tune rests.</summary>
	double phraseUntil = -1;

	/// <summary>How long after the last victory cue its phrase starts and the music opens, in milliseconds.</summary>
	public int OpensInMs { get; private set; }

	/// <summary>The theme's lead notes still sounding or scheduled, so a phrase can take the lead cleanly.</summary>
	readonly List<(double End, Param Gain)> leads = [];
	Layers layers = Moods.LayersOf(new SoundContext());
	int step;
	double next = -1;
	(double F, double End)? lastLead;
	double breathAt = -9, breathDepth, stampAt = -9, stampDepth, tapeStopAt = -1, liftAt = -9, liftDepth;


	public SoundEngine(int rate = 44100, int seed = 0)
	{
		Rate = rate;
		rnd = new Random(seed);
		noise = new float[rate * 2];
		for (var i = 0; i < noise.Length; i++)
			noise[i] = (float)(rnd.NextDouble() * 2 - 1);
		music = new Synth(rate, 2 * Eighth) { BeforeBlock = Sequence };
		sfx = new Synth(rate);
		tones = new Synth(rate);
		shine = new Synth(rate);
		tape = new Tape(music);
		musicRoom = new Reverb(rate);
		sfxRoom = new Reverb(rate);
		tonesRoom = new Reverb(rate);
		limiter = new Limiter(rate);
	}

	public int Rate { get; }

	public SoundContext Context { get; } = new();

	public bool MusicOn { get; set; } = true;

	/// <summary>The player's volumes, 0 to 1 as a slider reads them (heard on a curve: half is about −12 dB).</summary>
	public double MasterVolume { get; set; } = 1;

	public double MusicVolume { get; set; } = 1;

	public double EffectsVolume { get; set; } = 1;

	readonly Glide masterVol = new(1), musicVol = new(1), effectsVol = new(1);

	/// <summary>Until when the music stays silent (the splash's signature plays alone, then the theme fades in).</summary>
	double hushUntil = -1;

	/// <summary>The room the sequencer last played in: a change of room can turn the theme to another section.</summary>
	Room sectionRoom = Room.Fight;

	/// <summary>When effects were silenced: they fade out in 80 ms, then their voices are dropped.</summary>
	double silencedAt = -9;

	/// <summary>
	/// Silences the effects (a run abandoned, a screen left mid-cast): what rings fades out in 80 ms and nothing
	/// scheduled plays. The music goes on.
	/// </summary>
	public void Silence() => silencedAt = Now;

	static double Curve(double v) => Math.Clamp(v, 0, 1) * Math.Clamp(v, 0, 1);

	/// <summary>Silences effects while a resolution is skipped.</summary>
	public bool Quiet { get; set; }

	/// <summary>The time of what is being rendered, in seconds since the start.</summary>
	public double Now => sfx.Now;

	static double St(double b, double s) => b * Math.Pow(2, s / 12);

	double Rnd(double a, double b) => a + rnd.NextDouble() * (b - a);

	// ---- The chain: tape → grit → low-pass → room → mood gain, then the effects, then the limiter ----

	public void Render(Span<float> left, Span<float> right)
	{
		for (var at = 0; at < left.Length; at += Block)
		{
			var n = Math.Min(Block, left.Length - at);
			RenderBlock(left.Slice(at, n), right.Slice(at, n));
		}
	}

	void RenderBlock(Span<float> left, Span<float> right)
	{
		var n = left.Length;
		var t = Now;
		var dt = (double)n / Rate;
		TouchDue();
		sfx.Render(sfxL.AsSpan(0, n), sfxR.AsSpan(0, n));
		tones.Render(tonesL.AsSpan(0, n), tonesR.AsSpan(0, n));
		MixShine(n);
		var energy = 0.0;
		for (var i = 0; i < n; i++)
			energy += sfxL[i] * sfxL[i] + tonesL[i] * tonesL[i] * 2;
		var fxLevel = Math.Sqrt(energy / n);
		duck += (fxLevel - duck) * Math.Min(1, dt / (fxLevel > duck ? 0.01 : 0.3));
		var side = 1 / (1 + 2.2 * duck);

		Lamp(t, dt);
		var target = Moods.Target(Context);
		var breath = breathDepth * Envelope(t - breathAt, 0.015, 0.35);
		var stamp = stampDepth * Envelope(t - stampAt, 0.01, 0.4);
		var lift = liftDepth * Envelope(t - liftAt, 0.25, 3.2);
		var hold = ChargeHold(t);
		var f = cutoff.Step(target.Cutoff, dt, 0.25) * (1 - 0.75 * breath) * (1 - 0.6 * hold);
		f += (12000 - f) * lift;
		var dr = drive.Step(target.Drive, dt, 0.3);
		var cr = crush.Step(target.Crush, dt, 0.4);
		var w = wow.Step(target.Wow, dt, 0.6);
		var rm = room.Step(target.Room, dt, 0.5);
		var g = gain.Step(target.Gain, dt, 0.4) * (1 - 0.35 * breath) * (1 - 0.35 * hold) * (1 - stamp) * (1 + 0.1 * lift) * Math.Max(0.6, side)
			* level.Step(MusicOn && t >= hushUntil ? 1 : 0, dt, 0.8) * musicVol.Step(Curve(MusicVolume), dt, 0.05);
		var fxVol = effectsVol.Step(Curve(EffectsVolume), dt, 0.05);
		var sinceSilence = t - silencedAt;
		if (sinceSilence >= 0 && sinceSilence < 0.08)
			fxVol *= 1 - sinceSilence / 0.08;
		else if (sinceSilence >= 0.08 && silencedAt > -9)
		{
			sfx.Clear();
			tones.Clear();
			shine.Clear();
			silencedAt = -9;
		}
		var mainVol = masterVol.Step(Curve(MasterVolume), dt, 0.05);
		// The tape never sags under an effect: a bent music under in-tune notes sounds out of tune. Only a defeat stops it.
		var speed = 1.0;
		if (tapeStopAt >= 0)
		{
			var u = t - tapeStopAt;
			if (u < 1.4)
				speed *= Math.Pow(1 - u / 1.4, 1.6);
			else if (u < 2.6)
				speed = 0;
			else
			{
				tapeStopAt = -1;
				level.Snap(0);
			}
		}
		g *= Math.Min(1, speed * 4);
		var wowNow = 1 + w * Math.Sin(2 * Math.PI * 0.55 * t) + 0.35 * w * Math.Sin(2 * Math.PI * 5.3 * t);

		for (var i = 0; i < n; i++)
		{
			var (ml, mr) = tape.Next(speed * wowNow);
			(ml, mr) = grit.Next(ml, mr, dr, cr);
			ml = lowL.Next(ml, f, Rate);
			mr = lowR.Next(mr, f, Rate);
			var (wl, wr) = musicRoom.Next(ml, mr, 0.78, 0.55);
			ml = (ml + wl * rm * 3) * g * MusicLevel;
			mr = (mr + wr * rm * 3) * g * MusicLevel;
			var (el, er) = sfxRoom.Next(sfxL[i], sfxR[i], 0.7, 0.5);
			var (tl, tr) = tonesRoom.Next(tonesL[i], tonesR[i], 0.78, 0.55);
			var sl = (sfxL[i] + el * 0.2 + tonesL[i] + tl * 0.6) * SfxLevel;
			var sr = (sfxR[i] + er * 0.2 + tonesR[i] + tr * 0.6) * SfxLevel;
			var (ol, or) = limiter.Next(ml + sl * fxVol, mr + sr * fxVol);
			left[i] = (float)(ol * mainVol);
			right[i] = (float)(or * mainVol);
		}
	}

	/// <summary>
	/// The antechamber's lamp: a faint oil crackle, a few soft ticks a second and now and then a deeper pop, while the
	/// room is up (and once lit). Under everything; it is the room's air, not an event.
	/// </summary>
	void Lamp(double t, double dt)
	{
		if (Context.Heard is not (Room.Choice or Room.Shop or Room.Doors or Room.Title) || t < lampFrom || Quiet)
			return;
		if (rnd.NextDouble() < 7 * dt)
			Noise(sfx, Rnd(0, dt), f: Rnd(2500, 5500), q: 3, a: 0.001, d: Rnd(0.003, 0.008), v: Rnd(0.006, 0.02));
		if (rnd.NextDouble() < 0.6 * dt)
			Noise(sfx, Rnd(0, dt), f: Rnd(500, 900), q: 2, a: 0.001, d: 0.02, v: Rnd(0.015, 0.03));
	}

	/// <summary>From when the lamp crackles (it lights as the arena slides away).</summary>
	double lampFrom;

	/// <summary>A quick rise to 1 and an exponential fall; 0 before it starts.</summary>
	static double Envelope(double u, double attack, double decay) =>
		u < 0 ? 0 : u < attack ? u / attack : Math.Exp(-(u - attack) / (decay / 3));

	/// <summary>The music catches its breath under a heavy hit: it darkens and ducks (its pitch never bends).</summary>
	void Breath(int tier)
	{
		var depth = tier >= 4 ? 1 : tier == 3 ? 0.6 : 0.35;
		if (Now - breathAt < 0.12 && depth <= breathDepth)
			return;
		breathAt = Now;
		breathDepth = depth;
	}

	// ---- Harmony: what the music plays now ----

	/// <summary>The chord the music plays at a time of its own (scheduled chords run a little ahead of what is heard).</summary>
	(int[] Voicing, int Root) ChordAt(double t)
	{
		for (var i = chords.Count - 1; i >= 0; i--)
		{
			if (chords[i].T <= t + 0.001)
				return (chords[i].Voicing, chords[i].Root);
		}
		return Ch["Dm9"];
	}

	(int[] Voicing, int Root) ChordNow()
	{
		var heard = tape.Time;
		for (var i = chords.Count - 1; i >= 0; i--)
		{
			if (chords[i].T <= heard)
				return (chords[i].Voicing, chords[i].Root);
		}
		return Ch["Dm9"];
	}

	/// <summary>The current chord's tones, as semitones above D4, from D4 up three octaves.</summary>
	List<int> Ladder()
	{
		var (voicing, root) = ChordNow();
		var classes = new HashSet<int> { Mod(root) };
		foreach (var v in voicing)
			classes.Add(Mod(v));
		var ladder = new List<int>();
		for (var s = 0; s <= 36; s++)
		{
			if (classes.Contains(Mod(s)))
				ladder.Add(s);
		}
		return ladder;
	}

	static int Mod(int s) => ((s % 12) + 12) % 12;

	double LadderF(int n)
	{
		var ladder = Ladder();
		return St(D4, ladder[Math.Clamp(n, 0, ladder.Count - 1)]);
	}

	// ---- Building blocks ----

	ToneVoice ToneV(double when, string type = "sine", double f = 440, double? f2 = null, double a = 0.004, double d = 0.2, double v = 0.3)
	{
		var fp = new Param(f).Set(f, when);
		if (f2 is { } to)
			fp.Exp(to, when + a + d);
		var g = new Param(0.0001).Set(0.0001, when).Exp(v, when + a).Exp(0.0001, when + a + d);
		return new ToneVoice { Type = type, F = fp, Gain = g, Start = when, End = when + a + d + 0.05 };
	}

	NoiseVoice NoiseV(double when, string ft = "bandpass", double f = 1000, double? f2 = null, double q = 1, double a = 0.002, double d = 0.1, double v = 0.3)
	{
		var fp = new Param(f).Set(f, when);
		if (f2 is { } to)
			fp.Exp(to, when + a + d);
		var g = new Param(0.0001).Set(0.0001, when).Exp(v, when + a).Exp(0.0001, when + a + d);
		var qq = ft == "bandpass" ? q : 0.707;
		return new NoiseVoice
		{
			Filter = new Biquad(ft, qq), F = fp, Gain = g, Noise = noise, Offset = rnd.Next(noise.Length), Rate = Rate,
			Start = when, End = when + a + d + 0.05,
		};
	}

	void Tone(Synth s, double at = 0, string type = "sine", double f = 440, double? f2 = null, double a = 0.004, double d = 0.2, double v = 0.3) =>
		s.Add(ToneV(s.Now + at, type, f, f2, a, d, v * voiceGain));

	void Noise(Synth s, double at = 0, string ft = "bandpass", double f = 1000, double? f2 = null, double q = 1, double a = 0.002, double d = 0.1, double v = 0.3) =>
		s.Add(NoiseV(s.Now + at, ft, f, f2, q, a, d, v * voiceGain));

	/// <summary>
	/// A glockenspiel bar. <paramref name="bright"/> (0 to 1) sets how long it rings and how much of its metal shows:
	/// dull and short for a small number, a full bell for a big one. High notes are softened so a climbing chain does
	/// not grow shrill.
	/// </summary>
	void Glock(double f, double v = 0.12, double at = 0, double bright = 0.5, Synth? into = null)
	{
		var s = into ?? tones;
		v *= Math.Min(1.15, Math.Pow(D4 * 2 / f, 0.4));
		Tone(s, at, f: f, d: 0.4 + 0.6 * bright, v: v);
		Tone(s, at, f: f * 2.76, d: 0.1 + 0.22 * bright, v: v * (0.1 + 0.28 * bright));
		if (bright > 0.5)
			Tone(s, at, f: f * 5.4, d: 0.12, v: v * 0.3 * (bright - 0.5));
	}

	/// <summary>A soft wooden mallet (a toy marimba): the plain voice of an ordinary hit, warm and short.</summary>
	void Mallet(double f, double v, double at = 0)
	{
		v *= Math.Min(1.15, Math.Pow(D4 * 2 / f, 0.3));
		Tone(tones, at, f: f, a: 0.002, d: 0.32, v: v);
		Tone(tones, at, f: f * 3.93, a: 0.001, d: 0.05, v: v * 0.16);
		Noise(tones, at, f: Math.Min(6000, f * 2), q: 3, a: 0.001, d: 0.008, v: v * 0.35);
	}

	/// <summary>A figurine knocks: its material's partials and its click. Harder hits ring longer and click louder.</summary>
	void Knock(string? who, double v, double at = 0, double hard = 0)
	{
		var (material, size) = Foley.Of(who);
		var (click, clickLevel) = Foley.Click(material);
		var f0 = Foley.Pitch(material) / size * Rnd(0.935, 1.065);
		var touch = Rnd(0.82, 1.14);
		foreach (var (ratio, decay, partial) in Foley.Modes(material))
		{
			var pressure = ratio > 1 ? touch : 1;
			Tone(sfx, at + Rnd(0, 0.0016), f: f0 * ratio * Rnd(0.995, 1.005), a: 0.001,
				d: decay * (1 + 0.35 * hard), v: v * partial * pressure);
		}
		Noise(sfx, at, f: click * Rnd(0.88, 1.12), q: 1.25, a: 0.0007, d: 0.017 + 0.024 * hard, v: v * clickLevel * touch);
		if (material == Material.Stone)
			Noise(sfx, at, "lowpass", 1800, 600, a: 0.001, d: 0.06 + 0.06 * hard, v: v * 0.6);
		if (material is Material.Clay or Material.Straw)
			Noise(sfx, at, "lowpass", material == Material.Clay ? 700 : 900, a: 0.002, d: 0.05, v: v * 0.6);
	}

	/// <summary>A defeated figurine topples: a knock, then two or three quicker ones as it settles.</summary>
	void Topple(string? who)
	{
		BrushStroke(3500, 570, 0.21, 0.25, crest: 0.14, spread: 0.52, grain: 221);
		var at = 0.014;
		var gap = Rnd(0.092, 0.114);
		for (var i = 0; i < 4; i++)
		{
			Knock(who, 0.255 * Math.Pow(0.66, i) * Rnd(0.87, 1.14), at);
			at += gap;
			gap *= 0.63;
		}
		// Lower edge flutters away under the chips.
		BrushStroke(840, 220, 0.242, 0.225, 0.025, 0.19, -0.37, 45, 1.8);
	}

	/// <summary>A plucked string (Karplus-Strong), rendered once per pitch and cached.</summary>
	float[] String(double f)
	{
		var key = (int)Math.Round(f * 10);
		if (strings.TryGetValue(key, out var data))
			return data;
		data = new float[Rate * 2];
		// The causal two-tap average contributes half a sample of delay. Tune the remaining
		// fraction with an all-pass so damping stays independent of the pitch correction.
		var period = Rate / f;
		var n = Math.Max(2, (int)(period - 0.5));
		var fraction = Math.Clamp(period - n - 0.5, 0, 1);
		var ratio = Math.Tan(Math.PI * fraction / period) / Math.Tan(Math.PI / period);
		var a = (1 - ratio) / (1 + ratio);
		var ring = new double[n];
		for (var i = 0; i < n; i++)
			ring[i] = rnd.NextDouble() * 2 - 1;
		for (var k = 0; k < 4; k++)
		{
			var first = ring[0];
			for (var i = 0; i < n; i++)
				ring[i] = 0.5 * (ring[i] + (i + 1 == n ? first : ring[i + 1]));
		}
		var avg = ring.Average();
		for (var i = 0; i < n; i++)
			ring[i] -= avg;
		var p = 0;
		var prev = ring[^1];
		var filter = 0.0;
		var body = 0.0;
		var rollOff = 1 - Math.Exp(-Math.Tau * 3150 / Rate);
		for (var i = 0; i < data.Length; i++)
		{
			var x = ring[p];
			var fade = Math.Min(1, Math.Min(i / (0.0015 * Rate), (data.Length - i - 1) / (0.04 * Rate)));
			body += (x - body) * rollOff;
			data[i] = (float)(fade * body);
			var damped = 0.4978 * (x + prev);
			prev = x;
			ring[p] = a * damped + filter;
			filter = damped - a * ring[p];
			if (++p == n)
				p = 0;
		}
		strings[key] = data;
		return data;
	}

	void Lute(Synth s, double f, double when, double v = 0.2, bool echo = true) =>
		s.Add(new SampleVoice { Data = String(f), Gain = s == music ? v : v * voiceGain, Start = when, End = when + 2, Lute = echo });

	/// <summary>Strums the chord the music is playing (or another), low to high.</summary>
	void Strum(int count, double at, double v, double spread = 0.03, (int[] Voicing, int Root)? chord = null, Synth? into = null)
	{
		var s = into ?? tones;
		var (voicing, root) = chord ?? ChordNow();
		var bass = Mod(root) > 4 ? Mod(root) - 12 : Mod(root);
		int[] notes = [bass, .. voicing, voicing[1] + 12, voicing[2] + 12];
		Array.Sort(notes);
		for (var i = 0; i < Math.Min(count, notes.Length); i++)
			Lute(s, St(D3, notes[i]), s.Now + at + i * spread, v * Rnd(0.9, 1.05), false);
	}

	// ---- Sound effects: toy foley for the board, a glockenspiel in the music's chord for the numbers ----

	/// <summary>
	/// Plays an effect now. <paramref name="n"/> is a step of the note ladder, a tier (hit, stamp) or a duration in
	/// milliseconds (slide); <paramref name="who"/> and <paramref name="other"/> name figurines by sprite.
	/// </summary>
	public void Play(string name, int n = 0, bool big = false, string? who = null, string? other = null)
	{
		if (Quiet)
			return;
		voiceGain = Repeat(name + n);
		PlayNow(name, n, big, who, other);
		voiceGain = 1;
	}

	/// <summary>
	/// How loud a sound may be if the same one just played: each repeat within 120 ms is softer (down to 40 %), so
	/// a burst of the same cue reads as one gesture instead of a pile-up.
	/// </summary>
	double Repeat(string key)
	{
		var now = Now;
		var run = lastCue.TryGetValue(key, out var last) && now - last.At < 0.12 ? last.Run + 1 : 0;
		lastCue[key] = (now, run);
		return Math.Max(0.4, Math.Pow(0.75, run));
	}

	/// <summary>
	/// The delay, from <paramref name="at"/> seconds from now, to the music's nearest eighth from there on (never more
	/// than a third of an eighth early): a musical flourish lands on the theme's pulse instead of across it.
	/// </summary>
	double Grid(double at)
	{
		if (origin < 0 || !MusicOn)
			return at;
		var heard = tape.Time + at;
		var k = Math.Ceiling((heard - origin) / Eighth - 0.33);
		return Math.Max(0, at + origin + k * Eighth - heard);
	}

	void PlayNow(string name, int n, bool big, string? who, string? other)
	{
		switch (name)
		{
			case "tap":
				Foot(who);
				break;
			case "cast":
				CastSound(who, other, n);
				break;
			case "block":
				// Muted shield closing. No chain, low end or count.
				BrushStroke(5100, 1400, 0.088, 0.27, crest: 0.13, q: 1.8);
				Knock(who, 0.12);
				Knock("garde", 0.11, 0.041);
				break;
			case "blink":
				BrushStroke(3600, 430, 0.105, 0.14, crest: 0.31, spread: -0.51);
				BrushStroke(440, 2900, 0.136, 0.18, 0.088, 0.49, 0.45);
				break;
			case "place":
				Place(who);
				break;
			case "rune":
				BrushStroke(2200, 830, 0.135, 0.17, crest: 0.21, spread: 0.33);
				Tone(tones, f: LadderF(3), a: 0.006, d: 0.38, v: 0.073);
				break;
			case "pay":
				BrushStroke(1750, 210, 0.255, 0.24, crest: 0.27, grain: 43);
				Tone(sfx, f: 238, f2: 101, a: 0.021, d: 0.28, v: 0.09);
				break;
			case "resource":
				Resource(who);
				break;
			case "relic":
				Relic();
				break;
			case "pass":
				Pass();
				break;
			case "tally":
				Tally(n);
				break;
			case "pick":
				BrushStroke(870, 3400, 0.075, 0.143, crest: 0.42, spread: 0.26);
				Knock("hero", 0.068);
				break;
			case "hover":
				// Older callers (a menu button, a HUD element): a button's hover, with its dwell and throttle.
				Hover(Thing.Button);
				break;
			case "slide":
				var span = Math.Clamp(n / 1000.0, 0.06, 1);
				BrushStroke(1450, 520, span, 0.21, crest: 0.57, spread: 0.24, grain: 159);
				for (var g = Rnd(0.01, 0.03); g < span; g += Rnd(0.026, 0.045))
					Noise(sfx, g, f: 3050 * Rnd(0.8, 1.25), q: 2, a: 0.001, d: 0.017, v: Rnd(0.051, 0.115));
				break;
			case "impact":
				Collision(who, other);
				break;
			case "note":
				Note(n, big ? 0.6 : 0.2, false);
				break;
			case "explode":
				Foreground(0.48);
				Noise(sfx, ft: "lowpass", f: 2600, f2: 120, d: 0.56, v: 0.75);
				BrushStroke(1400, 130, 0.47, 0.43, 0.014, 0.09, 0.48, 51);
				BrushStroke(4200, 660, 0.26, 0.17, 0.04, 0.18, -0.53, 242);
				Weight(62, 0.59, 0.42);
				Knock("tonneau", 0.23, hard: 1);
				Breath(4);
				break;
			case "burst":
				// A rock bursts (RockBurst): a dry crack, the stone's knock, then gravel; the explosion's own cue follows.
				Noise(sfx, f: 2600 * Rnd(0.9, 1.1), q: 1.2, a: 0.001, d: 0.03, v: 0.8);
				Knock("rock", 0.5, hard: 1);
				for (var g = 0.03; g < 0.3; g += Rnd(0.02, 0.05))
					Knock("rock", 0.12 * Rnd(0.5, 1) * (1 - g * 2.5), g);
				break;
			case "mark":
				// A shutter snaps shut. The breath travels only on a hand-off.
				Noise(sfx, f: 3200, q: 2.2, d: 0.036, v: 0.15);
				Knock("caisse", 0.111, 0.026);
				if (n > 0)
					BrushStroke(920, 2600, 0.17, 0.108, spread: 0.5, q: 2);
				break;
			case "slowed":
				// A unit slowed (StatusApplied, Slowed): a chain's soft rattle, low.
				for (var i = 0; i < 4; i++)
					Knock("scarabee", 0.06 * (1 - 0.18 * i), i * 0.035);
				Noise(sfx, ft: "lowpass", f: 900, d: 0.12, v: 0.15);
				break;
			case "toll_set":
				// A delayed strike armed (DelayedPlaced): the bell touched, a muted ping that waits.
				Glock(LadderF(2), 0.04, 0, 0.2);
				Tone(sfx, f: LadderF(2) / 2, a: 0.01, d: 0.5, v: 0.06);
				break;
			case "toll":
				// The delayed strike lands at the turn's start (DelayedLanded): the bell rung, low and long, before the hits.
				Mallet(LadderF(0), 0.16);
				Tone(sfx, f: LadderF(0), a: 0.003, d: 1.4, v: 0.18);
				Tone(sfx, f: LadderF(0) * 2.76, a: 0.003, d: 0.7, v: 0.07);
				Glock(LadderF(7), 0.06, 0.02, 0.5);
				Breath(2);
				break;
			case "carry":
				// Carry the ratchet into the next turn without playing the hit ladder.
				for (var i = 0; i < Math.Clamp(n, 1, 6); i++)
					Noise(sfx, i * 0.033, f: 1340 + 225 * i, a: 0.001, d: 0.026, v: 0.144);
				BrushStroke(460, 1210, 0.154, 0.108, crest: 0.7);
				break;
			case "fall":
				// A unit falls into a hole (UnitFell): a falling whistle of air, then its knock far below, muffled.
				Noise(sfx, ft: "bandpass", f: 1400, f2: 300, q: 2, a: 0.02, d: 0.45, v: 0.35);
				Tone(sfx, type: "triangle", f: 520, f2: 140, a: 0.01, d: 0.45, v: 0.12);
				Knock(who, 0.16, 0.5, 1);
				Noise(sfx, 0.5, "lowpass", 300, a: 0.002, d: 0.25, v: 0.35);
				break;
			case "crate":
				// A crate breaks (CellChanged to floor): a wooden crack, then splinters.
				Knock("caisse", 0.55, hard: 1);
				Noise(sfx, f: 2200 * Rnd(0.9, 1.1), q: 1.5, a: 0.001, d: 0.05, v: 0.5);
				for (var g = 0.04; g < 0.32; g += Rnd(0.03, 0.06))
					Knock("caisse", 0.14 * Rnd(0.5, 1) * (1 - g * 2.5), g);
				break;
			case "crack":
				// The edge cracks or gives way (Cracked; n = 1 when it collapses into holes): a low rumble, grit on top.
				Noise(sfx, ft: "lowpass", f: 260, a: 0.05, d: n > 0 ? 0.9 : 0.5, v: n > 0 ? 0.7 : 0.4);
				Tone(sfx, type: "triangle", f: 55, f2: 38, a: 0.04, d: n > 0 ? 0.8 : 0.4, v: n > 0 ? 0.5 : 0.25);
				for (var g = 0.05; g < (n > 0 ? 0.7 : 0.35); g += Rnd(0.04, 0.08))
					Knock("rock", 0.08 * Rnd(0.5, 1), g);
				if (n > 0)
					Breath(3);
				break;
			case "charge":
				for (var i = 0; i < Math.Clamp(n, 1, 12); i++)
					Foot(who, i * 0.07, running: true);
				break;
			case "kill":
				Topple(who);
				break;
			case "coin":
				Coins();
				break;
			case "hurt":
				Wound();
				break;
			case "drum":
				// The enemy's swing can miss. Leave the low thud to actual damage.
				var (_, size) = Foley.Of(who);
				BrushStroke(1750 / size, 430 / size, 0.13, 0.31, crest: 0.28, spread: -0.28, grain: 70, q: 1.5);
				BrushStroke(3700, 1700, 0.083, 0.124, crest: 0.33, spread: -0.25);
				break;
			case "turn":
				if (n != 1 && Now - passAt > 0.235)
					BrushStroke(610, 2450, 0.154, 0.136, crest: 0.57, spread: -0.38, grain: 69);
				break;
			case "win":
				Victory();
				break;
			case "lose":
				Defeat();
				break;
			case "nope":
				BrushStroke(1250, 610, 0.112, 0.154, crest: 0.22, grain: 38);
				Noise(sfx, 0.047, "lowpass", 1000, d: 0.064, v: 0.16);
				break;
			default:
				CueNow(name, n);
				break;
		}
	}

	/// <summary>
	/// A hit lands in a cast (sound design, Significance): <paramref name="tier"/> is the core's hit tier, 0 to 3
	/// (Quiet ×1, Low ×2–3, High ×4–6, Peak ×7 and more). A quiet hit has no tone, only the count-up; a low one a
	/// soft wooden mallet; a high one brings in the glockenspiel; the peak rings the full bell with its sparkle. The
	/// note is one step up the current chord.
	/// </summary>
	public void Chain(int step, int tier, bool figure)
	{
		if (Quiet)
			return;
		tier = Math.Clamp(tier, 0, 3);
		if (tier == 0)
		{
			Ticks(2, 0);
			return;
		}
		Note(step, tier switch { 1 => 0.2, 2 => 0.6, _ => 1 }, figure, tier == 3);
	}

	void Ticks(int count, double sig)
	{
		for (var k = 0; k < count; k++)
			Noise(sfx, 0.035 * (k + 1), f: 3200 + k * 250, q: 6, a: 0.001, d: 0.008, v: (0.022 + 0.025 * sig) * (1 - k * 0.12));
	}

	void Note(int n, double sig, bool accent, bool peak = false)
	{
		// A long roll opens a second register instead of getting stuck at the top of the ladder.
		var step = n <= 9 ? n : 6 + (n - 10) % 4;
		var f = LadderF(step);
		var vary = Rnd(0.91, 1.06);
		Mallet(f, (0.085 + 0.026 * sig) * vary, 0.012);
		if (sig >= 0.6)
		{
			Glock(f, 0.087 * sig * vary, 0.018, sig);
			Tone(tones, 0.02, f: f / 2, a: 0.007, d: 0.35, v: 0.087 * sig);
		}
		if (accent)
			BrushStroke(1200, 3600, 0.097, 0.094, 0.012, 0.37, 0.51);
		if (peak)
		{
			Glock(LadderF(step + 2), 0.063, 0.044, 0.82);
			BrushStroke(3600, 6100, 0.19, 0.076, 0.025, 0.24, -0.5);
		}
		Ticks(2 + (int)Math.Round(4 * sig), sig);
	}

	/// <summary>
	/// A hit lands: a whoosh and the target's knock, weighted by the core's hit tier (0 to 3). Only the peak adds the
	/// sub and makes the music catch its breath. A lethal hit is an accent (a harder knock and a crack), never a tier.
	/// </summary>
	public void Hit(int tier, bool lethal, string? who)
	{
		if (Quiet)
			return;
		var w = Math.Clamp(tier, 0, 3) + 1;
		Foreground(0.45);
		var crowded = Now - collisionAt < 0.08 || Now - hitAt < 0.08;
		hitAt = Now;
		var level = crowded ? 0.66 : 1;
		// The contact stays centred. The trailing ink widens with the multiplier.
		Knock(who, (0.174 + 0.058 * w) * level, hard: w >= 3 || lethal ? 1 : 0.35);
		BrushStroke(2600, 430, 0.068 + w * 0.009, (0.17 + w * 0.051) * level, crest: 0.085, spread: 0.085 * w);
		Noise(sfx, 0.001, "lowpass", 1900, 610, a: 0.001, d: 0.089, v: 0.265 * level);
		if (!crowded)
			Weight(133 - w * 16, 0.205 + 0.063 * w, 0.084 + 0.032 * w);
		if (lethal)
			BrushStroke(4250, 1650, 0.09, 0.176, 0.013, 0.08, -0.39, 236);
		if (w < 4)
			return;
		Weight(52, 0.35 * level, 0.31, 0.026);
		Breath(4);
	}

	/// <summary>
	/// The Mult winds a ratchet and excites a sympathetic string after the contact. Leave the leading
	/// pitch to Chain, especially when a collision, a raise and damage share a single frame.
	/// </summary>
	public void Mult(long mult)
	{
		if (Quiet)
			return;
		var notches = (int)Math.Clamp(mult, 2, 5);
		var v = Repeat("mult");
		for (var k = 0; k < notches; k++)
		{
			var at = 0.017 + k * 0.021;
			Noise(sfx, at, f: 1870 + 375 * k, q: 2.8, a: 0.001, d: 0.017, v: 0.16 * v);
			Tone(sfx, at, f: 570 + 138 * k, a: 0.001, d: 0.022, v: 0.059 * v);
		}
		var step = (int)Math.Clamp(mult, 2, 10);
		var end = 0.015 + notches * 0.021;
		Lute(tones, LadderF(step) / 2, tones.Now + end, 0.127 * v, false);
		if (mult >= 4)
			Lute(tones, LadderF(step + 2) / 2, tones.Now + end + 0.014, 0.08 * v, false);
		if (mult >= 7)
			BrushStroke(1620, 4150, 0.13, 0.096 * v, end, 0.25, 0.48);
	}

	/// <summary>
	/// The turn's total is stamped: <paramref name="tier"/> is the core's turn tier, 0 to 3 (under 25 %, to 50 %, to
	/// 100 % of the fight's enemy HP, and more). A seal closes the sum. The band joins at tier 1.
	/// A record (the core's: ×1.5 the run's best) adds the theme's opening and lifts the music for a bar.
	/// </summary>
	public void Stamp(int tier, bool record)
	{
		if (Quiet)
			return;
		Foreground(0.7);
		StampAt(Math.Clamp(tier, 0, 3) + 1, record);
	}

	/// <summary>The stamp at a weight of 1 to 4: the strum's richness, the sub, the bell run and the duck.</summary>
	void StampAt(int w, bool record)
	{
		Weight(100 - 10 * w, 0.16 + 0.105 * w, 0.11 + 0.051 * w);
		BrushStroke(1140, 340, 0.12 + 0.018 * w, 0.14 + 0.041 * w, crest: 0.18, spread: 0.29);
		Knock("caisse", 0.066 + 0.027 * w, 0.008, 0.6);
		if (w >= 2)
			Strum(w + 1, 0.026, 0.05 + 0.032 * w, 0.018);
		if (w >= 3)
		{
			var startAt = Grid(0.104);
			for (var k = 0; k < w - 1; k++)
				Glock(LadderF(3 + 2 * k), 0.05, startAt + k * Eighth / 3, 0.63 + 0.09 * k);
		}
		if (w == 4)
		{
			BrushStroke(650, 3100, 0.43, 0.126, 0.013, 0.26, -0.66);
			Weight(49, 0.254, 0.45, 0.04);
		}
		stampAt = Now;
		stampDepth = 0.086 * w;
		if (!record)
			return;
		// The theme's lead answers the stamp with a short rising phrase on the current chord: the record is the
		// theme's own.
		var start = Phrase([1, 1, 2], 0.06 + 0.005 * w, false);
		liftAt = Now + start;
		liftDepth = 0.35 + 0.12 * w;
	}

	// ---- Cues: appearances and transitions, called by the game's flow (View/Flow.cs) as each moment starts ----

	/// <summary>
	/// Plays an appearance or a transition as it starts. <paramref name="n"/> is the item's rank (a dealt card) or slot
	/// (a spell taken in hand). All are short and never hold the game; a sped-up moment just starts them sooner.
	/// </summary>
	public void Cue(string name, int n = 0)
	{
		if (Quiet)
			return;
		voiceGain = Repeat(name + n);
		CueNow(name, n);
		voiceGain = 1;
	}

	void CueNow(string name, int n)
	{
		switch (name)
		{
			case "grew":
				Relic(Math.Max(1, n));
				break;
			case "deal":
				// Air around the print, then its edge catches at the end of the deal.
				var up = SlotUp(n);
				BrushStroke(1110 * up, 3360 * up, 0.132, 0.094, crest: 0.37, spread: 0.41, grain: 187);
				Knock("caisse", 0.069, DealSpan - 0.009);
				Noise(sfx, DealSpan, f: 3100 * up, d: 0.026, v: 0.124);
				break;
			case "take":
				// A choice taken toward the bar: a light lift, an airy swish as it flies, and a wooden clack with a lute
				// fifth as it lands in its slot (the kit's lift 60 ms and flight 200 ms).
				Knock("hero", 0.07, 0, 0.2);
				BrushStroke(1420, 3210, 0.2, 0.099, 0.06, 0.65, -0.31);
				Knock("hero", 0.16, 0.26, 0.8);
				Lute(tones, LadderF(0) / 2, tones.Now + 0.27, 0.134, false);
				Lute(tones, LadderF(2) / 2, tones.Now + 0.285, 0.086, false);
				// n: its rarity (0 common to 3 legendary): it glints as it lands.
				TakeShine(n);
				break;
			case "leave":
				// What was not taken slides away, once for all.
				Noise(sfx, ft: "lowpass", f: 2400, f2: 600, a: 0.01, d: 0.14, v: 0.07);
				break;
			case "panel_in":
				// A panel slides in: a soft rising swish and a felt tap as it lands.
				Noise(sfx, f: 700, f2: 2200, q: 0.9, a: 0.05, d: 0.09, v: 0.07);
				Knock("dummy", 0.07, 0.13);
				break;
			case "panel_out":
				Noise(sfx, f: 2000, f2: 600, q: 0.9, a: 0.02, d: 0.1, v: 0.055);
				break;
			case "select":
				BrushStroke(960, 3100 * SlotUp(n), 0.078, 0.143, crest: 0.52, spread: 0.16);
				Knock("hero", 0.09);
				break;
			case "deselect":
				BrushStroke(2850, 710, 0.086, 0.125, crest: 0.29, spread: -0.16);
				break;
			case "splash":
				Splash();
				break;
			case "click" or "back":
				// The key springs back. A keyboard Escape has no preceding press.
				var down = SlabWasDown();
				Knock(name == "back" ? "caisse" : "hero", down ? 0.063 : 0.109, hard: down ? 0 : 0.51);
				BrushStroke(name == "back" ? 2800 : 730, name == "back" ? 680 : 3100, 0.056, 0.115);
				break;
			case "toggle":
				Knock("hero", 0.066, hard: 0.26);
				Knock(n > 0 ? "lanceur" : "caisse", 0.095, 0.027, 0.37);
				break;
			case "slider":
				Noise(sfx, f: 940 * SlotUp(n), q: 2, a: 0.001, d: 0.03, v: 0.095);
				Tone(sfx, f: 380 + 42 * Math.Clamp(n, 0, 10), a: 0.001, d: 0.035, v: 0.045);
				break;
			case "test":
				// The effects' volume heard: a hit's knock and a note, as in a fight.
				Knock("brute", 0.25, 0, 0.3);
				Mallet(LadderF(4), 0.09, 0.02);
				break;
			case "pause_in":
				// The game held: a felt tap and the music goes behind a wall.
				Knock("dummy", 0.12);
				Tone(sfx, type: "triangle", f: 300, f2: 220, d: 0.08, v: 0.05);
				break;
			case "pause_out":
				Knock("dummy", 0.12);
				Tone(sfx, type: "triangle", f: 220, f2: 300, d: 0.08, v: 0.05);
				break;
			case "figure_drop":
				// A figurine drops onto its base as a tableau opens (60 ms apart): its own knock, settling with a smaller
				// one. n = 1: the hero, last, lands heavier and the band answers with a downbeat: the fight is on.
				var hero = n == 1;
				Knock(hero ? "hero" : null, (hero ? 0.22 : 0.11) * Rnd(0.85, 1.1), 0, hero ? 0.8 : 0.2);
				Knock(hero ? "hero" : null, (hero ? 0.08 : 0.04) * Rnd(0.85, 1.1), 0.05);
				if (hero)
				{
					Tone(sfx, 0.01, type: "triangle", f: 98, f2: 50, d: 0.3, v: 0.35);
					Lute(tones, LadderF(0) / 2, tones.Now + 0.02, 0.162, false);
					Lute(tones, LadderF(2) / 2, tones.Now + 0.04, 0.111, false);
				}
				break;
			case "away":
				// The arena slides out to the left (320 ms, easing in): a long, low scrape of the whole table, then the
				// lamp lights 120 ms on (a soft whump of flame) and the room's crackle begins.
				Noise(sfx, ft: "lowpass", f: 250, f2: 1100, a: 0.26, d: 0.12, v: 0.16);
				Noise(sfx, 0.05, f: 900, f2: 1800, q: 1.2, a: 0.22, d: 0.08, v: 0.04);
				Noise(sfx, 0.12, ft: "lowpass", f: 300, f2: 900, a: 0.03, d: 0.25, v: 0.12);
				Noise(sfx, 0.13, f: 3000, f2: 1800, q: 1.5, a: 0.01, d: 0.12, v: 0.03);
				lampFrom = Now + 0.15;
				break;
			case "arrive":
				// The next arena slides in from the right (called as Kit.Arrive starts, 350 ms, easing out, 2 px past and
				// back): the scrape falling, a settle as it lands at ArriveLandMs (310), and the smoke's vortex.
				Noise(sfx, ft: "lowpass", f: 1200, f2: 250, a: 0.02, d: 0.3, v: 0.14);
				Knock("colosse", 0.12, 0.31, 0.4);
				Knock("rock", 0.05, 0.35);
				Whirl(0.22, 0.8, 0.04);
				break;
			case "spin":
				// The fight is won: the spiral backdrop spins fast for half a second (120 ms before `victory`).
				Whirl(0.38, 0.5, 0.035);
				break;
			case "victory":
				Victory();
				break;
			case "run_won":
				RunWon();
				break;
			case "stage":
				// A new stage begins (n = its number, from 1): a deep door, then the ladder climbs one rung per stage.
				Knock("behemoth", 0.3, 0, 1);
				Tone(sfx, type: "triangle", f: 62, f2: 46, d: 0.6, v: 0.35);
				for (var i = 0; i <= Math.Clamp(n, 1, 6); i++)
					Mallet(LadderF(3 + 2 * i), 0.07 + 0.01 * i, 0.25 + i * 0.11);
				break;
			case "heart":
				// A boss's heart taken (+max HP): two soft beats, then a warm fifth on the glockenspiel.
				Tone(sfx, f: 58, f2: 42, d: 0.16, v: 0.5);
				Tone(sfx, 0.2, f: 54, f2: 40, d: 0.2, v: 0.4);
				Glock(LadderF(7), 0.08, 0.45, 0.4);
				Glock(LadderF(11), 0.09, 0.53, 0.55);
				break;
			case "endless":
				// The endless climb begins after the run is won: a low toll that hangs, the music darkening under it.
				Mallet(LadderF(0), 0.14);
				Tone(sfx, type: "triangle", f: LadderF(0) / 2, d: 1.6, v: 0.3);
				Glock(LadderF(4), 0.05, 0.5, 0.3);
				Breath(3);
				break;
			case "gain":
				// A token of the victory flies to the gold (50 ms apart): a soft coin and one step up the music's chord per
				// token, on the music box.
				Knock("bomb", 0.035, 0, 0.2);
				MusicBoxTone(LadderF(5 + Math.Clamp(n, 0, 7)) * 2, 0.035, 0.005);
				break;
			case "gold":
				// The tokens land in the purse: a pouch of coins settling and a last bell.
				for (var k = 0; k < 4; k++)
					Knock("bomb", 0.04 * (1 - k * 0.2), k * 0.025 * Rnd(0.8, 1.2), 0.2);
				Noise(sfx, ft: "lowpass", f: 900, d: 0.08, v: 0.1);
				Glock(LadderF(7), 0.05, Grid(0.05), 0.5);
				break;
			case "door":
				// A door taken: a heavy wooden knock and the latch.
				Knock("colosse", 0.18, 0, 0.5);
				Knock("bomb", 0.08, 0.07);
				break;
			case "shop":
				// One long, brushed chime, leaving space for the cards.
				BrushStroke(1820, 5100, 0.33, 0.062, crest: 0.4, spread: 0.41);
				var chime = LadderF(5);
				Tone(tones, f: chime, a: 0.037, d: 0.92, v: 0.05);
				Tone(tones, f: chime * 2.008, a: 0.062, d: 0.61, v: 0.027);
				break;
			case "warn":
				Pass(true, n > 0);
				break;
			default:
				TouchCue(name, n);
				break;
		}
	}

	/// <summary>The spiral backdrop turning: a few overlapping swishes that climb (or fall), like air drawn round.</summary>
	void Whirl(double rise, double calm, double v)
	{
		for (var i = 0; i < 5; i++)
		{
			var at = i * rise / 5;
			var f = 500 * Math.Pow(2, i * 0.45) * Rnd(0.9, 1.1);
			Noise(sfx, at, f: f, f2: f * 1.8, q: 2.5, a: rise / 3, d: 0.12, v: v * (0.6 + 0.1 * i));
		}
		Noise(sfx, rise, f: 2000, f2: 400, q: 1.2, a: 0.02, d: calm, v: v * 0.7);
	}

	/// <summary>
	/// The splash's signature (about 1.2 s): a figurine set on the table, then the theme's first three notes (A, D, E)
	/// on soft bells over a rolled Dm9, while the music holds its breath; the theme fades in behind as it ends.
	/// </summary>
	void Splash()
	{
		hushUntil = Now + 1.1;
		level.Snap(0);
		Knock("hero", 0.2, 0, 0.6);
		Knock("hero", 0.06, 0.06);
		(int[] Voicing, int Root) dm9 = ([3, 7, 10, 14], 0);
		Strum(6, 0.18, 0.15, 0.06, dm9);
		int[] motif = [7, 12, 14];
		for (var i = 0; i < motif.Length; i++)
			Glock(St(D4 * 2, motif[i]), i == 2 ? 0.06 : 0.05, 0.22 + i * Eighth, i == 2 ? 0.6 : 0.45);
	}

	/// <summary>
	/// A fight won, played by the theme itself (owner, 2026-12-20: effects on top sounded volatile and out of tune):
	/// a soft felt thump now; then, on the music's next eighth past what it has already scheduled, the band's own
	/// flute takes the lead for a rising phrase on the chord it is playing, gliding note to note and holding the last
	/// with its vibrato, over a lute strum of the same chord; the music opens a little around it. About 1.5 s.
	/// </summary>
	void Victory()
	{
		Tone(sfx, type: "triangle", f: 80, f2: 50, d: 0.3, v: 0.25);
		Noise(sfx, ft: "lowpass", f: 600, d: 0.12, v: 0.12);
		var start = Phrase([1, 1, 4], 0.085, true);
		OpensInMs = (int)Math.Round(start * 1000);
		stampAt = Now;
		stampDepth = 0.1;
		liftAt = Now + start;
		liftDepth = 0.3;
	}

	/// <summary>
	/// The run won (the final boss beaten): the fight's victory, longer, the flute climbing to the top of the chord
	/// over a strum, a sparkle of bells as it lands, and the music lifting fully. About 3 s; the screen sets Won after.
	/// </summary>
	void RunWon()
	{
		Tone(sfx, type: "triangle", f: 70, f2: 45, d: 0.5, v: 0.35);
		var start = Phrase([1, 1, 1, 2, 6], 0.1, true);
		OpensInMs = (int)Math.Round(start * 1000);
		for (var i = 0; i < 5; i++)
			Glock(LadderF(10 + i), 0.05, start + 6 * Eighth + i * 0.06, 0.7);
		stampAt = Now;
		stampDepth = 0.15;
		liftAt = Now + start;
		liftDepth = 0.5;
	}

	/// <summary>
	/// A phrase in the theme's voice: the flute (or, music off, the same flute among the effects) climbs the current
	/// chord's tones in arpeggio (as the theme opens: a fourth, then a third) and lands on the highest, each note
	/// <paramref name="lengths"/> eighths long, joined legato; the theme's own tune rests meanwhile. Returns the delay
	/// before it starts, in seconds.
	/// </summary>
	double Phrase(double[] lengths, double v, bool strum)
	{
		var inMusic = MusicOn && origin >= 0;
		var into = inMusic ? music : tones;
		var start = into.Now + 0.05;
		if (inMusic)
		{
			// Past what the sequencer has already scheduled (a quarter second ahead), on the pulse.
			var k = Math.Ceiling((music.Now + 0.27 - origin) / Eighth);
			start = origin + k * Eighth;
		}
		if (inMusic)
		{
			// The tune steps aside: its notes still ringing or already scheduled fade as the phrase comes in.
			foreach (var (end, gain) in leads)
			{
				if (end > start - 0.05)
					gain.FadeOut(start - 0.06, 0.05);
			}
		}
		var (voicing, root) = inMusic ? ChordAt(start) : ChordNow();
		var classes = new HashSet<int> { Mod(root) };
		foreach (var c in voicing)
			classes.Add(Mod(c));
		var picked = new List<int>();
		for (var n = 17; n >= 5 && picked.Count < lengths.Length; n--)
		{
			if (classes.Contains(Mod(n)) && (picked.Count == 0 || picked[^1] - n >= 3))
				picked.Add(n);
		}
		picked.Reverse();
		double? from = null;
		var t = start;
		for (var i = 0; i < picked.Count; i++)
		{
			var f = St(D4, picked[i]);
			var d = lengths[i] * Eighth;
			Flute(f, t, i == picked.Count - 1 ? d : d + 0.01, from, v, into);
			from = f;
			t += d;
		}
		if (strum)
		{
			var bass = Mod(root) > 4 ? Mod(root) - 12 : Mod(root);
			int[] notes = [bass, .. voicing];
			for (var i = 0; i < notes.Length; i++)
				Lute(into, St(D3, notes[i]), start + i * 0.045, 0.13 * Rnd(0.9, 1.05), inMusic);
		}
		if (inMusic)
		{
			phraseUntil = t + Eighth;
			lastLead = null;
		}
		return start - into.Now;
	}

	/// <summary>A music box's tine as an effect: a pure note with a faint upper partial.</summary>
	void MusicBoxTone(double f, double v, double at = 0, Synth? into = null)
	{
		var s = into ?? tones;
		Tone(s, at, f: f, a: 0.002, d: 0.8, v: v);
		Tone(s, at, f: f * 2.98, a: 0.001, d: 0.14, v: v * 0.25);
	}

	// ---- The theme, « La fosse » ----

	static readonly Dictionary<string, (int[] Voicing, int Root)> Ch = new()
	{
		["Dm9"] = ([3, 7, 10, 14], 0), ["G9"] = ([3, 7, 9, 14], 5), ["Cmaj9"] = ([2, 5, 9, 12], -2), ["Bb7s11"] = ([3, 7, 12, 14], -4),
		["A7sus"] = ([2, 5, 7, 12], 7), ["A7b9"] = ([2, 5, 8, 11], 7), ["Fmaj7"] = ([2, 7, 10, 15], 3), ["Gm9"] = ([3, 7, 8, 12], 5),
		["Em7"] = ([2, 5, 9, 12], 2),
	};

	static readonly Dictionary<string, string[][]> Chords = new()
	{
		["I"] = [["Dm9"], ["Dm9"], ["G9"], ["G9"], ["Dm9"], ["Dm9"], ["Bb7s11"], ["A7sus"]],
		["A"] = [["Dm9"], ["G9"], ["Dm9"], ["Cmaj9"], ["Dm9"], ["G9"], ["Bb7s11"], ["A7sus", "A7b9"]],
		["B"] = [["Bb7s11"], ["Cmaj9"], ["Dm9"], ["Fmaj7"], ["Gm9"], ["Dm9"], ["Em7"], ["A7sus", "A7b9"]],
	};

	static readonly (int At, int N, int Len)[][] MelA =
	[
		[(1, 7, 1), (2, 12, 2), (4, 14, 2)], [(0, 15, 3), (3, 14, 1), (4, 12, 2)], [(0, 14, 4)], [(1, 12, 1), (2, 14, 1), (3, 17, 3)],
		[(0, 15, 2), (2, 14, 1), (3, 12, 3)], [(0, 9, 2), (2, 10, 1), (3, 12, 3)], [(0, 14, 3), (3, 12, 2), (5, 10, 1)], [(0, 7, 5)],
	];

	static readonly (int At, int N, int Len)[][] MelB =
	[
		[(0, 3, 2), (2, 5, 2), (4, 7, 2)], [(0, 7, 2), (2, 9, 2), (4, 12, 2)], [(0, 10, 3), (3, 7, 3)], [(0, 14, 2), (2, 12, 2), (4, 10, 2)],
		[(0, 8, 3), (3, 7, 1), (4, 5, 2)], [(0, 3, 4), (4, 2, 2)], [(0, 5, 2), (2, 7, 1), (3, 9, 3)], [(0, 12, 3), (3, 11, 3)],
	];

	static readonly string[] Cycle = ["A", "B", "A2", "Brk"];

	static int ThirdBelow(int n)
	{
		var o = (int)Math.Floor(n / 12.0);
		var k = Array.IndexOf(Dorian, Mod(n));
		if (k < 0)
			return n - 4;
		k -= 2;
		return k < 0 ? (o - 1) * 12 + Dorian[k + 7] : o * 12 + Dorian[k];
	}

	/// <summary>
	/// On a bar line, a change of room turns the theme (team decision, 2026-12-21): leaving the fight for a choice or
	/// the shop starts part B (lower, calmer, in twos: the exit is heard at once); coming back to a fight, or starting
	/// a run from the title, starts part A with the band. Other changes keep the theme's place.
	/// </summary>
	int Turn(int at)
	{
		var room = Context.Heard;
		if (room == sectionRoom || room == Room.Pause || sectionRoom == Room.Pause)
		{
			if (room != Room.Pause)
				sectionRoom = room;
			return at;
		}
		var was = sectionRoom;
		sectionRoom = room;
		var bar = Math.Max(at / 6, 8);
		int Next(int first)
		{
			var b = first;
			while (b < bar)
				b += 32;
			return b * 6;
		}
		if (room is Room.Choice or Room.Shop or Room.Doors && was is Room.Fight)
			return Next(16);
		if (room == Room.Fight && was != Room.Fight)
			return Next(8);
		return at;
	}

	void Sequence(double now, double length)
	{
		if (next < 0)
		{
			next = now + 0.1;
			origin = next;
		}
		while (next < now + length + 0.25)
		{
			if (step % 6 == 0)
				step = Turn(step);
			PlayStep(step, next);
			step++;
			next += Eighth;
		}
	}

	double Hum() => Rnd(-0.008, 0.008);

	double Vel() => Rnd(0.85, 1.1);

	void PlayStep(int i, double t)
	{
		var barAll = i / 6;
		var e = i % 6;
		var hot = Context.Heat;
		var bar = barAll % 8;
		if (e == 0)
			layers = Moods.LayersOf(Context);
		var sec = barAll < 8 ? "I" : Cycle[(barAll - 8) / 8 % 4];
		var harm = sec == "B" ? "B" : sec is "A" or "A2" ? "A" : "I";
		var cell = Chords[harm][bar];
		var split = cell.Length == 2;
		var (voicing, root) = Ch[split ? cell[e < 3 ? 0 : 1] : cell[0]];
		var T = t + Hum();
		if (e == 0 || (split && e == 3))
		{
			Pad(voicing, t, Eighth * (split ? 3 : 6));
			chords.Add((t, voicing, root));
			if (chords.Count > 8)
				chords.RemoveAt(0);
		}
		int[] tones = [root + 12, .. voicing, voicing[1] + 12];
		if (sec == "B")
		{
			if (e % 2 == 0)
				Lute(music, St(D3, tones[new[] { 1, 3, 4 }[e / 2]]), T, 0.17 * Vel());
		}
		else
		{
			int[] pat = [0, 2, 3, 4, 3, 2];
			double[] w = [0.24, 0.1, 0.15, 0.13, 0.1, 0.12];
			if (!(sec == "Brk" && bar >= 4 && e % 3 != 0))
				Lute(music, St(D3, tones[pat[e]] - (e == 0 ? 12 : 0)), T, w[e] * Vel());
		}
		if (layers.Bass && sec != "I" && sec != "Brk")
		{
			if (e == 0)
				Bass(St(D2, root), T, Eighth * 2.6);
			if (e == 3)
				Bass(St(D2, root + 7), T, Eighth * 1.6, 0.14);
			if (e == 5 && sec != "B")
				Bass(St(D2, root + (bar % 2 == 1 ? -2 : 2)), T, Eighth * 0.8, 0.09);
			if (layers.Heavy && e is 0 or 3)
				Bass(St(D2, root - 12), T, Eighth * 2.4, 0.2);
		}
		if (layers.Shaker && barAll >= 4)
		{
			double[] acc = sec == "B" ? [0.05, 0.02, 0.04, 0.02, 0.04, 0.02] : [0.05, 0.018, 0.03, 0.04, 0.018, 0.03];
			music.Add(NoiseV(T, "highpass", 6500, a: 0.006, d: 0.045, v: acc[e] * (sec == "I" ? 0.6 : 1)));
		}
		if (layers.Drum && sec != "I")
		{
			if (e == 0)
				FrameDrum(T, (sec == "Brk" ? 0.14 : 0.3) + 0.3 * hot);
			if (e == 3 && sec != "Brk")
				FrameDrum(T, (layers.Heavy ? 0.3 : 0.13) + 0.2 * hot);
		}
		if (layers.Drum && (hot > 0.45f || layers.Heavy) && e == 5)
			FrameDrum(T, 0.16 * Math.Max(hot, layers.Heavy ? 0.7 : 0));
		if (layers.Shaker && hot > 0.25f)
		{
			var v = (e % 3 == 0 ? 0.05 : 0.03) * hot;
			music.Add(NoiseV(T, "highpass", 7500, d: 0.06, v: v));
			music.Add(NoiseV(T + 0.025, "highpass", 8500, d: 0.05, v: v * 0.6));
		}
		if (layers.Heartbeat && e == 0)
		{
			music.Add(ToneV(T, f: 58, f2: 42, a: 0.006, d: 0.16, v: 0.42));
			music.Add(ToneV(T + 0.17, f: 54, f2: 40, a: 0.006, d: 0.14, v: 0.28));
		}
		Melody(sec, bar, e, t, T, hot);
	}

	void Melody(string sec, int bar, int e, double t, double T, float hot)
	{
		var mel = sec == "B" ? MelB : MelA;
		if (!(sec is "A" or "B" or "A2" || (sec == "Brk" && bar < 4)))
			return;
		if (t < phraseUntil)
		{
			lastLead = null;
			return;
		}
		foreach (var (at, n, len) in mel[bar])
		{
			if (at != e)
				continue;
			var f = St(D4, n);
			var d = len * Eighth * 0.96;
			if (sec == "Brk")
			{
				Lute(music, f, T, 0.16);
				continue;
			}
			if (layers.LuteTune)
			{
				// The band's breather: the tune plucked on the lute, a little held by its echo.
				Lute(music, f, T, 0.19 * Vel());
				lastLead = null;
				continue;
			}
			if (layers.MusicBox)
			{
				MusicBox(f * 2, T);
				lastLead = null;
				continue;
			}
			if (!layers.Lead)
			{
				lastLead = null;
				continue;
			}
			double? joined = lastLead is { } ll && Math.Abs(ll.End - t) < 0.02 ? ll.F : null;
			Flute(f, t, d, joined, sec == "A2" ? 0.07 : 0.06);
			lastLead = (f, t + len * Eighth);
			if (sec == "A2")
				Lute(music, St(D4, ThirdBelow(n)), T + 0.01, 0.12);
			if (hot > 0.55f)
				Lute(music, f / 2, T, 0.12);
		}
	}

	void FrameDrum(double t, double v)
	{
		music.Add(ToneV(t, f: 98, f2: 50, a: 0.004, d: 0.4, v: v));
		music.Add(NoiseV(t, "lowpass", 420, d: 0.05, v: v * 0.45));
	}

	/// <summary>A music box's tine: a pure note with a faint, quick upper partial and a tiny click.</summary>
	void MusicBox(double f, double t)
	{
		music.Add(ToneV(t, f: f, a: 0.002, d: 1.3, v: 0.05));
		music.Add(ToneV(t, f: f * 2.98, a: 0.001, d: 0.18, v: 0.012));
		music.Add(NoiseV(t, "highpass", 5000, a: 0.001, d: 0.006, v: 0.012));
	}

	void Pad(int[] voicing, double t, double d)
	{
		var saws = new List<ToneVoice>();
		for (var k = 0; k < voicing.Length; k++)
		{
			foreach (var det in new[] { -7.0, 7.0 })
			{
				saws.Add(new ToneVoice
				{
					Type = "sawtooth", F = new Param(St(D3, voicing[k])), Gain = new Param(0.011), Detune = det + Rnd(-2, 2),
					Panned = true, PanPos = k % 2 == 1 ? 0.35 : -0.35, Start = t, End = t + d + 1,
				});
			}
		}
		var g = new Param(0.0001).Set(0.0001, t).Exp(1, t + 0.5).Set(1, t + d).Exp(0.0001, t + d + 0.9);
		music.Add(new PadVoice { Saws = [.. saws], Gain = g, Cutoff = 700 + 900 * Context.Heat, Rate = Rate, Start = t, End = t + d + 1 });
	}

	void Bass(double f, double t, double d, double v = 0.22)
	{
		var g = new Param(0.0001).Set(0.0001, t).Exp(v, t + 0.015).Exp(v * 0.5, t + d * 0.6).Exp(0.0001, t + d + 0.08);
		var parts = new Voice[]
		{
			new ToneVoice { Type = "sine", F = new Param(f), Gain = new Param(1), Start = t, End = t + d + 0.1 },
			new ToneVoice { Type = "triangle", F = new Param(f * 2), Gain = new Param(0.18), Start = t, End = t + d + 0.1 },
		};
		music.Add(new GroupVoice { Parts = parts, Gain = g, Start = t, End = t + d + 0.1 });
	}

	/// <summary>
	/// The lead: a soft flute that glides into a note joined to the one before, sways with a vibrato that only arrives
	/// on held notes, and is doubled slightly detuned on both sides.
	/// </summary>
	void Flute(double f, double t, double d, double? legatoFrom, double v, Synth? into = null)
	{
		var target = into ?? music;
		var depth = new Param(0).Set(0, t);
		if (d > 0.45)
			depth.Target(f * 0.0055, t + 0.22, 0.12);
		var rate = Rnd(4.6, 5.4);
		var g = new Param(0.0001).Set(0.0001, t).Exp(v, t + (legatoFrom is null ? 0.07 : 0.025))
			.Set(v * 0.92, t + Math.Max(0.08, d - 0.05)).Exp(0.0001, t + d + 0.16);
		var parts = new List<Voice>();
		foreach (var (det, pan) in new[] { (-5.0, -0.3), (5.0, 0.3), (0.0, 0.0) })
		{
			var fp = new Param(f);
			if (legatoFrom is { } from)
				fp.Set(from, t).Target(f, t, 0.035);
			else
				fp.Set(f, t);
			parts.Add(new ToneVoice
			{
				Type = det != 0 ? "sine" : "triangle", F = fp, Gain = new Param(det != 0 ? 0.5 : 0.22), Detune = det + Rnd(-3, 3),
				Panned = true, PanPos = pan, VibratoDepth = depth, VibratoRate = rate, Start = t, End = t + d + 0.2,
			});
		}
		target.Add(new GroupVoice { Parts = [.. parts], Gain = g, Start = t, End = t + d + 0.2 });
		if (into is null)
		{
			leads.RemoveAll(l => l.End < t - 1);
			leads.Add((t + d + 0.2, g));
		}
		if (legatoFrom is null)
			target.Add(NoiseV(t, "bandpass", f * 2, q: 2, a: 0.02, d: 0.08, v: v * 0.35));
	}
}
