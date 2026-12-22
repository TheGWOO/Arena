using System.Diagnostics;

namespace Arena.Game.Sound;

// Only compiled into the listening tool. Exercise the actual voices and score, including private
// chord and voice bounds, without shipping debug hooks or another copy of the score in the game.
sealed partial class SoundEngine
{
	public static void Verify()
	{
		static void Require(bool ok, string detail)
		{
			if (!ok)
				throw new InvalidOperationException(detail);
		}

		foreach (var (name, chord) in Ch)
		{
			var line = Climb(chord, 3);
			Require(line.Count == 3 && line.All(n => Mod(n) == Mod(chord.Root)
				|| chord.Voicing.Any(v => Mod(v) == Mod(n))), $"Legendary over {name}");
		}
		for (var i = 0; i < Form.Length * 48; i++)
		{
			var chord = ChangeAt(i);
			Require(chord.Voicing.Length == 4, $"Keyboard at step {i}");
			Require(Contains(chord, chord.Root + 7), $"Bass fifth at step {i}");
			var (tone, weight) = Figure(i);
			Require(weight == 0 || Contains(chord, tone), $"Picked note at step {i}");
			Require(BarAt(i).Tune.Zip(BarAt(i).Tune.Skip(1)).All(pair =>
				pair.First.At + pair.First.Length <= pair.Second.At), $"Overlapping melody at {i}");
			Require(BarAt(i).Tune.All(n => n.At >= 0 && n.Length > 0 && n.At + n.Length <= 6 &&
				Contains(chord, n.Note)), $"Tune at {i}");
			var pair = i - i % 12;
			Require(Contains(chord, CommonTone(pair)), $"Held upper note at {i}");
			foreach (var (lengths, shape) in new (int[], int[])[]
			{
				([1, 1, 2], [0, 5, 7]), ([1, 2, 3], [0, 5, 7]), ([1, 2, 1, 2, 5], [0, 5, 7, 5, 12]),
			})
			{
				var pos = i;
				var previous = int.MinValue;
				for (var j = 0; j < shape.Length; j++)
				{
					var answer = AnswerNote(pos, lengths[j], shape[j], previous);
					for (var k = 0; k < lengths[j]; k++)
						Require(Contains(ChangeAt(pos + k), answer), $"Answer at {pos + k} from {i}");
					previous = answer;
					pos += lengths[j];
				}
			}
		}

		// At the same chord a gesture must have exactly the same samples whether
		// the figure has already sounded or the action is the first sound in the run.
		var first = new SoundEngine(seed: 7);
		var picked = new SoundEngine(seed: 7);
		for (var i = 0; i < Form.Length * 48; i++)
		{
			var (note, weight) = Figure(i);
			if (weight > 0)
				picked.Pick(note, i * Eighth, weight);
		}
		Require(picked.strings.Count == 0 && picked.harp.Count > 0, "Picking primed an effect");
		Require(first.String(D3).SequenceEqual(picked.String(D3)), "Picking altered the effect stream");

		// Exercise all six recorded roots, the upper transpositions and their release.
		foreach (var rate in new[] { 44100, 48000 })
		{
			for (var note = -5; note <= 17; note++)
			{
				var gate = new Param(0.08).Set(0.08, 0.6).Exp(0.00001, 0.705);
				var voice = new UprightVoice(St(D4, note), gate);
				var peak = 0.0;
				for (var frame = 0; frame < rate; frame++)
				{
					var (left, right) = voice.Next((double)frame / rate, 1.0 / rate);
					peak = Math.Max(peak, Math.Max(Math.Abs(left), Math.Abs(right)));
				}
				Require(peak > 0.02 && peak < 0.4, $"Upright at {note} and {rate} Hz");
				Require(voice.Next(3, 1.0 / rate) == (0, 0), "Upright sample end");
			}
		}

		var grain = new Grit();
		for (var i = 0; i < 80; i++)
			grain.Next(0.13, -0.07, 1, 1);
		Require(grain.Next(0.11, -0.08, 0, 0) == (0.11, -0.08), "Dry music bypass");
		for (var i = 0; i < 12; i++)
			grain.Next(0, 0, 1, 1);
		Require(grain.Next(0, 0, 1, 1) == (0, 0), "Trailing digital residue");

		var grid = new SoundEngine();
		grid.Play("splash");
		grid.Sequence(0, 0);
		var duration = Form.Length * 48 * Eighth + 0.1;
		// Traverse the whole score using the production scheduling path without rendering a song.
		for (var i = 0; i < Form.Length * 48; i++)
		{
			var time = 0.1 + i * Eighth;
			grid.Sequence(time, 0);
			Require(grid.step == i + 1 && Math.Abs(grid.next - time - Eighth) < 1e-10, $"Pulse {i}");
			Require(grid.ChordAt(time) == ChangeAt(i), $"Heard chord at {i}");
			grid.music.Clear();
		}
		Require(Math.Abs(grid.next - duration) < 1e-10, "Form length");

		static float[] Take(Action<SoundEngine> cue, bool muted = false)
		{
			var e = new SoundEngine { MusicOn = false, EffectsVolume = muted ? 0 : 1 };
			e.PrimeVolumes();
			cue(e);
			var samples = new float[22050];
			e.Render(samples, new float[samples.Length]);
			Require(samples.All(x => float.IsFinite(x) && Math.Abs(x) < 0.7), "Nonfinite or clipped output");
			return samples;
		}
		var pass = Take(e => e.Play("pass"));
		var gain = new Param(1).Set(1, 0).Exp(0.01, 1);
		var before = gain.At(0.499);
		gain.FadeOut(0.5, 0.026);
		Require(Math.Abs(gain.At(0.499) - before) < 1e-8, "Interrupted lead attack");
		var silence = Take(e => { e.Play("toll"); e.Silence(); });
		Require(silence.Skip(3584).All(x => Math.Abs(x) < 0.003), "Effects tail after silence");
		var hit = Take(e => e.Hit(0, false, "brute"));
		Require(pass.Max() > 0.002 && pass.Max() < hit.Max(), "Pass versus contact");
		Require(pass.Skip(11025).All(x => Math.Abs(x) < 0.005), "Long tail on control change");
		Require(Take(e => e.Play("turn", 1)).All(x => x == 0), "Empty handover must be silent");
		Require(Take(e => e.Cue("warn")).Max() > pass.Max(), "Danger must carry weight");
		Require(Take(e => e.Hit(3, true, "brute"), true).All(x => x == 0), "Muted effects");
		Require(Take(e => { e.Quiet = true; e.Mult(7); e.Stamp(3, true); e.Rare(3); }).All(x => x == 0), "Skip");
		var bonus = Take(e => e.Play("bonus"));
		var opening = Take(e => e.Play("shell_open", who: "scarabee"));
		Require(bonus.Max() > 0.001 && bonus.Sum(x => x * x) < opening.Sum(x => x * x), "Silent or outsized bonus");
		Require(Take(e => { e.Quiet = true; e.Play("bonus"); e.Play("shell_open"); }).All(x => x == 0), "Skipped chain");
		Require(Take(e => e.Rare(0)).All(x => x == 0), "No glint on common");
		Require(Take(e => e.Play("pass")).SequenceEqual(pass), "Same seed must reproduce a gesture");
		var last = 0.0;
		for (var i = 1; i <= 3; i++)
		{
			var cue = Take(e => e.Rare(i));
			var energy = cue.Sum(x => x * x);
			Require(energy > last, $"Rarity energy at {i}");
			last = energy;
		}
		var engine = new SoundEngine();
		// During the held tape the gain must stay at zero through the restart block.
		var stop = new SoundEngine { EffectsVolume = 0 };
		stop.PrimeVolumes();
		var buffer = new float[44100];
		var other = new float[buffer.Length];
		stop.Render(buffer, other);
		stop.Play("lose");
		for (var i = 0; i < 3; i++)
			stop.Render(buffer, other);
		Require(buffer.Skip(26400).Take(240).All(x => Math.Abs(x) < 0.001), "Tape restart click");
		var l = new float[737];
		var r = new float[l.Length];
		for (var i = 0; i < 430; i++)
		{
			if (i % 7 == 0)
			{
				engine.Mult(i / 7 + 2);
				engine.Hit(3, true, "garde");
				engine.Chain(i / 7, 3, true);
				engine.Play("impact", who: "garde");
				engine.Play("shell_open", who: "scarabee");
			}
			if (i % 80 == 0)
				engine.Rare(3);
			if (i % 80 == 12)
				engine.Cue("hurry");
			engine.Render(l, r);
			Require(l.Concat(r).All(x => float.IsFinite(x) && Math.Abs(x) < 0.7), "Stress headroom");
			var playing = engine.ChordNow();
			Require(engine.Ladder().All(n => Mod(n) == Mod(playing.Root)
				|| playing.Voicing.Any(v => Mod(v) == Mod(n))), "Hit outside sounding chord");
		}
		Console.WriteLine($"Verified {Ch.Count} chords, control, quiet, rarity, deterministic onset and stress mix.");
	}

	public static void Hour()
	{
		var e = new SoundEngine(seed: 719);
		var watch = Stopwatch.StartNew();
		var left = new float[e.Rate];
		var right = new float[e.Rate];
		Console.WriteLine("minute,rms_dBFS,peak_dBFS,max_delta,seconds_elapsed");
		for (var minute = 1; minute <= 60; minute++)
		{
			double energy = 0, peak = 0, delta = 0;
			for (var s = 0; s < 60; s++)
			{
				// Leave the first quarter-hour uninterrupted. Then stress transitions at varying bar offsets.
				if (minute > 15)
				{
					e.Context.Room = s switch { >= 55 => Room.Shop, >= 50 => Room.Choice, _ => Room.Fight };
					e.Context.Boss = minute % 3 == 0 && s < 50;
					e.Context.Danger = s is >= 40 and < 48 ? 0.8f : 0;
					e.Context.Heat = s is >= 22 and < 31 ? 0.9f : 0;
					if (s % 5 == 2 && s < 49)
						e.Hit(s % 4, false, "brute");
					if (s == 50)
						e.Cue("victory");
					if (s == 52)
						e.Rare(minute % 4);
				}
				e.Render(left, right);
				for (var i = 0; i < left.Length; i++)
				{
					energy += left[i] * left[i] + right[i] * right[i];
					peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
					if (i > 0)
						delta = Math.Max(delta, Math.Max(Math.Abs(left[i] - left[i - 1]), Math.Abs(right[i] - right[i - 1])));
				}
			}
			if (!double.IsFinite(energy) || energy == 0 || peak > 0.7 || e.chords.Count > 10 || e.leads.Count > 64)
				throw new InvalidOperationException($"Long render at minute {minute}");
			var rms = 10 * Math.Log10(energy / (120 * e.Rate));
			Console.WriteLine(FormattableString.Invariant($"{minute},{rms:F2},{20 * Math.Log10(peak):F2},{delta:F4},{watch.Elapsed.TotalSeconds:F2}"));
		}
	}
}
