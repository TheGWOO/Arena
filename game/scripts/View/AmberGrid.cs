using Arena.Core.Grid;
using Godot;

namespace Arena.Game.View;

// The four corners of each cell, sprite feet and mouse share this projection.
static class AmberGrid
{
	public static Vector2 At(float x, float y) => new(355 + (x - 3.5f) * (45 + 1.05f * y), 44 + 39 * y + .42f * y * y);

	public static Cell Hit(Vector2 p)
	{
		if (p.Y < At(0, 0).Y || p.Y >= At(0, 7).Y)
			return new Cell(-1, -1);
		float y = (MathF.Sqrt(39 * 39 + 1.68f * (p.Y - 44)) - 39) / .84f;
		float x = (p.X - 355) / (45 + 1.05f * y) + 3.5f;
		return new Cell((int)MathF.Floor(x), (int)MathF.Floor(y));
	}

	public static void Check()
	{
		int n = 0;
		foreach (float v in new[] { .02f, .5f, .98f })
			foreach (float u in new[] { .02f, .5f, .98f })
				for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++)
				{
					if (Hit(At(x + u, y + v)) != new Cell(x, y))
						throw new InvalidOperationException("Bad projection");
					n++;
				}
		GD.Print($"Picking on projected floor: {n} matches");
	}
}
