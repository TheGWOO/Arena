namespace Arena.Core.Grid;

/// <summary>The four facings and directions on the grid. Y grows downward, as on screen.</summary>
public enum Direction { Up, Right, Down, Left }

/// <summary>A cell of the grid, also used as an offset between two cells.</summary>
public readonly record struct Cell(int X, int Y)
{
	public static Cell operator +(Cell a, Cell b) => new(a.X + b.X, a.Y + b.Y);
	public static Cell operator -(Cell a, Cell b) => new(a.X - b.X, a.Y - b.Y);
	public static Cell operator *(Cell a, int k) => new(a.X * k, a.Y * k);

	public int Manhattan(Cell other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

	/// <summary>Steps counting diagonals as one: 1 for the eight cells around.</summary>
	public int Chebyshev(Cell other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));

	public bool IsAdjacent(Cell other) => Manhattan(other) == 1;

	/// <summary>The direction from this cell to another on the same row or column, or null.</summary>
	public Direction? LineTo(Cell other)
	{
		if (other == this)
			return null;
		if (other.X == X)
			return other.Y < Y ? Direction.Up : Direction.Down;
		if (other.Y == Y)
			return other.X < X ? Direction.Left : Direction.Right;
		return null;
	}

	/// <summary>The direction that best faces another cell: the axis with the larger gap, vertical on a tie.</summary>
	public Direction? Toward(Cell other)
	{
		var d = other - this;
		if (d == default)
			return null;
		if (Math.Abs(d.X) > Math.Abs(d.Y))
			return d.X > 0 ? Direction.Right : Direction.Left;
		return d.Y > 0 ? Direction.Down : Direction.Up;
	}

	public override string ToString() => $"({X},{Y})";
}

public static class Directions
{
	public static readonly IReadOnlyList<Direction> All = [Direction.Up, Direction.Right, Direction.Down, Direction.Left];

	public static Cell Offset(this Direction d) => d switch
	{
		Direction.Up => new Cell(0, -1),
		Direction.Right => new Cell(1, 0),
		Direction.Down => new Cell(0, 1),
		_ => new Cell(-1, 0),
	};

	public static Direction Opposite(this Direction d) => (Direction)(((int)d + 2) % 4);
}
