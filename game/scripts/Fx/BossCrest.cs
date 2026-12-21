using Godot;

namespace Arena.Game.Fx;

/// <summary>One 9×11 device per stage, shared by the pennants and the route. Stages are zero-based.</summary>
public static class BossCrest
{
	// A shield, a split shell, a crumbling edge.
	static readonly string[][] Devices =
	[
		[
			"....o....",
			"..ooooo..",
			"oo.....oo",
			"o...o...o",
			"o...o...o",
			"o...o...o",
			".o..o..o.",
			".o..o..o.",
			"..o...o..",
			"...o.o...",
			"....o....",
		],
		[
			"..o...o..",
			"...ooo...",
			"....o....",
			".oo...oo.",
			"oo.o.o.oo",
			"o..o.o..o",
			"o..o.o..o",
			"o..o.o..o",
			".o.o.o.o.",
			".oo...oo.",
			"..o...o..",
		],
		[
			"oo.oo....",
			"oo.oo..oo",
			".......oo",
			"oo.oo....",
			"oo.oo..oo",
			".......oo",
			"oo.oo....",
			"oo.oo....",
			"......oo.",
			"..o...oo.",
			"....o....",
		],
	];

	/// <summary>Draws the mark from its top left, one canvas pixel per bit at scale 1.</summary>
	public static void Draw(CanvasItem canvas, int stage, float x, float y, Color colour, int scale = 1)
	{
		var rows = Devices[stage % Devices.Length];
		for (var j = 0; j < rows.Length; j++)
		{
			for (var i = 0; i < rows[j].Length; i++)
			{
				if (rows[j][i] == 'o')
					canvas.DrawRect(new Rect2(x + i * scale, y + j * scale, scale, scale), colour);
			}
		}
	}
}
