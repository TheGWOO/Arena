namespace Arena.Game.Sound;

/// <summary>
/// Two articulations made from the same four instruments. A pluck across the front of the note
/// and a muted breath behind it, under one live envelope. See tools/sound/voices for the takes.
/// </summary>
sealed class Duo : Voice
{
	const int Rate = 22050, Length = 35280;
	static readonly int[] Roots = [62, 67, 71, 75];
	static readonly float[] Notes = Read();

	static float[] Read()
	{
		using var stream = typeof(Duo).Assembly.GetManifestResourceStream("Arena.Duo")
			?? throw new InvalidDataException("Missing embedded duo.pcm");
		using var reader = new BinaryReader(stream);
		var notes = new float[2 * Roots.Length * Length];
		for (var i = 0; i < notes.Length; i++)
			notes[i] = reader.ReadInt16() / 32768f;
		return notes;
	}

	readonly int offset;
	readonly double speed, blend;
	readonly Param gain;

	public Duo(double hz, double colour, Param envelope)
	{
		var key = 69 + 12 * Math.Log2(hz / 440);
		var index = 0;
		while (index + 1 < Roots.Length && key > (Roots[index] + Roots[index + 1]) * 0.5)
			index++;
		offset = index * Length;
		speed = Rate * Math.Pow(2, (key - Roots[index]) / 12);
		blend = colour;
		gain = envelope;
	}

	static double Sample(int i, double f) => Notes[i] + (Notes[i + 1] - Notes[i]) * f;

	public override (double L, double R) Next(double t, double dt)
	{
		var position = (t - Start) * speed;
		var i = (int)position;
		if (i >= Length - 1)
			return (0, 0);
		var jade = Sample(offset + i, position - i);
		var amber = Sample(offset + i + Roots.Length * Length, position - i);
		var v = gain.At(t);
		return ((jade * (1 - blend) + amber * blend * 0.82) * v,
			(jade * (1 - blend) * 0.82 + amber * blend) * v);
	}
}
