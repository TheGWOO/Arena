namespace Arena.Game.Sound;

sealed partial class SoundEngine
{
	// Bass relative to D2, right hand relative to D3. Spread the ninth above the third.
	static readonly Dictionary<string, (int[] Voicing, int Root)> Ch = new()
	{
		["Dm9"] = ([3, 7, 10, 14], 0), ["Dm7"] = ([3, 7, 10, 12], 0),
		["Dm11"] = ([3, 7, 10, 17], 0), ["Dm6"] = ([3, 7, 9, 12], 0),
		["G9"] = ([3, 7, 9, 12], 5), ["G6"] = ([5, 9, 12, 14], 5),
		["Gm9"] = ([3, 7, 8, 12], 5), ["C6"] = ([2, 5, 7, 12], -2),
		["Cadd9"] = ([2, 5, 10, 12], -2), ["F6"] = ([3, 7, 10, 12], 3),
		["Bbmaj9"] = ([3, 7, 10, 12], -4), ["Bb6"] = ([3, 5, 10, 12], -4),
		["Am7"] = ([2, 5, 7, 10], -5), ["A7sus"] = ([2, 5, 7, 12], -5),
		["A7"] = ([2, 5, 7, 11], -5), ["Em7"] = ([2, 5, 9, 12], 2),
	};

	// Eighths from the downbeat. The hook begins in the middle register (A3 D4 E4).
	readonly record struct Line(int At, int Note, double Length, double Weight = 1);
	readonly record struct Bar(string Chord, Line[] Tune);

	static readonly Bar[] Head =
	[
		new("Dm9", [new(1, -5, 0.82, 0.76), new(2, 0, 1.84), new(4, 2, 1.71)]),
		new("G9", [new(0, 3, 2.72), new(3, 0, 1.84, 0.87)]),
		new("Dm9", [new(0, 2, 3.68, 0.95)]),
		new("C6", [new(1, 0, 0.84, 0.72), new(2, 2, 0.88, 0.83), new(3, 5, 2.41)]),
		new("Dm7", [new(0, 3, 1.82), new(2, 0, 0.81, 0.83), new(3, -2, 2.52, 0.87)]),
		new("G6", [new(0, -3, 1.72), new(2, 0, 0.85, 0.82), new(3, 2, 2.6)]),
		new("Bbmaj9", [new(0, 0, 2.73), new(3, -2, 1.74, 0.86)]),
		new("A7sus", [new(0, -5, 4.12, 0.83)]),
	];

	static readonly Bar[] Answer =
	[
		new("Dm9", [new(1, 7, 0.81, 0.83), new(2, 12, 1.84), new(4, 14, 1.71, 0.96)]),
		new("G9", [new(0, 15, 2.74)]),
		new("Dm9", [new(0, 14, 3.95, 0.96)]),
		new("Cadd9", [new(1, 12, 0.84, 0.75), new(2, 14, 0.86, 0.79), new(3, 17, 2.58, 0.93)]),
		new("F6", [new(0, 15, 1.72), new(2, 12, 0.83, 0.82), new(3, 10, 2.71, 0.92)]),
		new("Em7", [new(0, 9, 2.65), new(3, 5, 1.72, 0.74)]),
		new("Am7", [new(0, 2, 1.8, 0.82), new(2, 5, 0.81, 0.76), new(3, 7, 2.68)]),
		new("A7sus", [new(0, 2, 3.71, 0.81)]),
	];

	// The lower answering line follows the earlier La fosse B section in groups of two.
	static readonly Bar[] Bridge =
	[
		new("Bb6", [new(0, 3, 1.72, 0.89), new(2, 5, 1.72, 0.76), new(4, 10, 1.69, 0.93)]),
		new("C6", [new(0, 7, 1.62), new(2, 10, 1.71, 0.77), new(4, 12, 1.77)]),
		new("Dm7", [new(0, 10, 2.69), new(3, 7, 1.85, 0.86)]),
		new("Dm11", [new(0, 12, 1.74), new(2, 10, 1.74, 0.86), new(4, 7, 1.81, 0.81)]),
		new("Gm9", [new(0, 8, 2.75), new(3, 7, 0.72, 0.77), new(4, 5, 1.75, 0.81)]),
		new("Dm9", [new(0, 3, 3.61), new(4, 2, 1.65, 0.78)]),
		new("Em7", [new(0, 5, 1.76, 0.89), new(2, 9, 0.8, 0.83), new(3, 12, 2.42)]),
		new("A7", [new(0, 11, 3.95, 0.82)]),
	];

	static readonly Bar[] Air =
	[
		new("Dm9", []), new("Dm9", [new(4, -2, 1.7, 0.75)]),
		new("G9", [new(0, 0, 3.8)]), new("G6", []),
		new("Dm9", []), new("Cadd9", [new(3, 2, 1.62, 0.8)]),
		new("Bbmaj9", [new(0, 0, 3.33)]), new("A7sus", []),
	];

	// Bring the middle register back for the last response.
	static readonly Bar[] Return =
	[
		Head[0], Head[1],
		new("Dm9", [new(1, -5, 0.86, 0.75), new(2, -2, 0.85), new(3, 2, 2.6)]),
		new("Cadd9", [new(0, 0, 3.8)]),
		new("F6", [new(1, 3, 0.73, 0.82), new(2, 7, 1.56), new(4, 10, 1.77)]),
		new("Em7", [new(0, 9, 2.72), new(3, 5, 1.65, 0.86)]),
		new("Am7", [new(0, 2, 1.68), new(2, 5, 0.8, 0.8), new(3, 7, 2.3)]),
		new("A7sus", [new(0, 2, 3.68, 0.88)]),
	];

	static readonly Bar[][] Form = [Head, Answer, Bridge, Air, Head, Bridge, Return, Air];

	static Bar BarAt(int i) => Form[i / 48 % Form.Length][i / 6 % 8];

	static (int[] Voicing, int Root) ChangeAt(int i) => Ch[BarAt(i).Chord];

	static bool Contains((int[] Voicing, int Root) chord, int note) =>
		Mod(chord.Root) == Mod(note) || chord.Voicing.Any(n => Mod(n) == Mod(note));
}
