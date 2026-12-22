namespace Arena.Game.Sound;

sealed partial class SoundEngine
{
	// Roots above D2, keys above D3. The board and the two hands read the same changes.
	static readonly Dictionary<string, (int[] Voicing, int Root)> Ch = new()
	{
		["Dm9"] = ([3, 7, 10, 14], 0), ["Dm6"] = ([3, 7, 9, 14], 0), ["Dm/C"] = ([3, 7, 12, 14], -2),
		["G13"] = ([3, 9, 14, 19], 5), ["G9"] = ([3, 7, 9, 12], 5), ["Gm9"] = ([3, 7, 8, 12], 5),
		["Cmaj9"] = ([2, 5, 9, 12], -2), ["C13"] = ([2, 7, 8, 12], -2), ["C/B"] = ([2, 5, 10, 12], -3),
		["Fmaj9"] = ([2, 7, 10, 17], 3), ["F6/A"] = ([3, 5, 10, 12], -5), ["Fmaj7"] = ([2, 7, 10, 15], 3),
		["Am9"] = ([5, 9, 10, 14], -5), ["A9sus"] = ([2, 5, 9, 12], -5), ["A7b9"] = ([2, 5, 8, 11], -5),
		["Bbmaj9"] = ([3, 7, 10, 12], -4), ["Bb#11"] = ([3, 7, 12, 14], -4),
		["Eb#11"] = ([5, 7, 12, 15], 1), ["Em7"] = ([5, 9, 12, 14], 2), ["Em7b5"] = ([5, 8, 12, 14], 2),
	};

	// Start and length in eighths. 0 is D4. A, D, E reach up, then slip back to C.
	readonly record struct Line(double At, int Note, double Length, double Weight = 1);
	readonly record struct Bar(string Chord, Line[] Tune, string? Turn = null);

	static readonly Bar[] Head =
	[
		new("Dm9", [new(0.5, 7, 0.9, 0.76), new(1.5, 12, 1.5), new(3, 14, 1.4, 1.08), new(4.5, 10, 1.5, 0.91)]),
		new("G13", [new(0, 9, 2.45), new(2.5, 7, 1.4, 0.7)]),
		new("Dm/C", [new(0.5, 7, 0.85, 0.77), new(1.5, 12, 1.5), new(3, 14, 0.8), new(4, 15, 2.7)]),
		new("Bb#11", [new(1.5, 14, 0.95, 0.85), new(2.5, 12, 2.3)]),
		new("Gm9", [new(0, 7, 0.85), new(1, 8, 0.5, 0.75), new(1.5, 7, 0.9), new(2.5, 5, 1.95), new(4.5, 3, 0.86, 0.82)]),
		new("Am9", [new(0, 2, 2.95)]),
		new("Bbmaj9", [new(0.5, 3, 0.88, 0.73), new(1.5, 7, 1.42), new(3, 10, 1.52), new(4.5, 7, 1.2, 0.76)]),
		new("A9sus", [new(0, 5, 1.3, 0.82), new(1.5, 2, 2.48)], "A7b9"),
	];

	static readonly Bar[] Reply =
	[
		new("Dm9", [new(0, 0, 3.8, 0.95)]),
		new("Dm/C", [new(3.5, 3, 0.45, 0.65), new(4, 5, 0.46, 0.79), new(4.5, 7, 2.15)]),
		new("G9", [new(1, 9, 0.9), new(2, 12, 1.65), new(4, 9, 1.85, 0.94)]),
		new("Gm9", [new(0, 8, 2.8), new(3, 7, 0.75, 0.8), new(4, 5, 1.26)], "C13"),
		new("Fmaj9", [new(0, 2, 2.51), new(3, 3, 0.91, 0.71), new(4, 7, 2.0)]),
		new("Em7", [new(0, 5, 3.12)]),
		new("Eb#11", [new(1.5, 7, 1.45), new(3, 12, 1.35), new(4.5, 15, 1.5)]),
		new("A9sus", [new(0, 14, 3.34)], "A7b9"),
	];

	static readonly Bar[] Lift =
	[
		Head[0],
		new("C/B", [new(0, 12, 2.4), new(2.5, 9, 2.04, 0.85)]),
		new("Bb#11", [new(0.5, 7, 0.86), new(1.5, 12, 1.45), new(3, 14, 0.65), new(4, 17, 2)]),
		new("F6/A", [new(0, 15, 2.25), new(2.5, 12, 1.45), new(4, 10, 1.85, 0.83)]),
		new("G13", [new(0, 9, 2.7), new(3, 7, 0.8), new(4, 5, 1.75, 0.8)]),
		new("Gm9", [new(0, 3, 2.4), new(2.5, 2, 1.91)], "C13"),
		new("Fmaj7", [new(0.5, 3, 0.85, 0.78), new(1.5, 7, 1.32), new(3, 10, 3.45)]),
		new("Em7", [new(0.5, 9, 1.7), new(3, 8, 1), new(4, 7, 1.4, 0.86)], "A7b9"),
	];

	// Take the band down to low keys and a bass answer. No continuous top line.
	static readonly Bar[] Air =
	[
		new("Dm6", []), new("Dm6", [new(2, 7, 1), new(3, 3, 2.75)]),
		new("Bb#11", [new(0, 2, 2.85)]), new("Em7b5", [], "A7b9"),
		new("Dm9", [new(0.5, -5, 0.89, 0.74), new(1.5, 0, 1.45), new(3, 2, 1.15), new(4.5, -2, 1.26)]),
		new("G9", [new(0, -3, 2.0)]), new("Gm9", []), new("C13", []),
	];

	static readonly Bar[] Bridge =
	[
		new("Fmaj7", [new(0, 7, 2, 0.8), new(2, 10, 2), new(4, 14, 2)]),
		new("Am9", [new(0, 17, 4), new(4, 14, 1.85, 0.83)]),
		new("Bbmaj9", [new(0, 12, 2.8), new(3, 10, 0.6), new(4, 7, 1.7)]),
		new("Gm9", [new(0, 5, 4.12)]),
		new("Em7b5", [new(1, 5, 1), new(2, 8, 1.98), new(4, 12, 2)]),
		new("A9sus", [new(0, 14, 2.3), new(3, 11, 1.3), new(4.5, 8, 1.1)], "A7b9"),
		new("Dm9", [new(0, 7, 2.9), new(3, 3, 1.96, 0.84)]),
		new("G13", [new(0, 2, 2.54)]),
	];

	static readonly Bar[] Coda =
	[
		new("Dm9", [new(0, 0, 3.1)]), new("Dm/C", []),
		new("C/B", [new(0.5, 7, 0.9), new(1.5, 5, 1.43), new(3, 2, 1.5), new(4.5, 0, 1.46, 0.86)]),
		new("Bb#11", [new(0, -2, 2.4)]), new("F6/A", []),
		new("Eb#11", [new(1.5, 3, 1.1, 0.8), new(3, 5, 1.0), new(4, 7, 2.42)]),
		new("Em7b5", [new(1.5, 5, 1), new(2.5, 2, 2.15)]),
		new("A9sus", [], "A7b9"),
	];

	static readonly Bar[][] Form = [Head, Reply, Lift, Air, Bridge, Head, Lift, Coda];

	static Bar BarAt(int i) => Form[i / 48 % Form.Length][i / 6 % 8];

	static (int[] Voicing, int Root) ChangeAt(int i)
	{
		var bar = BarAt(i);
		return Ch[i % 6 >= 3 && bar.Turn is { } turn ? turn : bar.Chord];
	}
}
