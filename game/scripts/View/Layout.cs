using Arena.Core.Grid;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// Where things are. The board lives on a 480×270 pixel stage scaled ×4 to the 1920×1080 canvas; numbers and the
/// interface are drawn at full resolution on top (art direction, 3.2).
/// </summary>
static class Layout
{
	public const int Scale = 4;
	public const int StageW = 480, StageH = 270;
	public const int Cell = 28;
	public const int Cells = 7;
	public const int BoardX = (StageW - Cell * Cells) / 2;
	public const int BoardY = 37;

	/// <summary>The top-left of a cell on the stage, in stage pixels.</summary>
	public static Vector2 CellOrigin(Vector2 cell) => new(BoardX + cell.X * Cell, BoardY + cell.Y * Cell);

	/// <summary>The centre of a unit's base on the stage.</summary>
	public static Vector2 BaseCentre(Vector2 cell) => CellOrigin(cell) + new Vector2(Cell / 2, Cell - 7);

	/// <summary>A cell's centre on the full-resolution canvas.</summary>
	public static Vector2 ScreenCentre(Vector2 cell) => (CellOrigin(cell) + new Vector2(Cell / 2f, Cell / 2f)) * Scale;

	public static Vector2 ToScreen(Vector2 stage) => stage * Scale;

	/// <summary>The cell under a canvas position, or null off the board.</summary>
	public static Cell? CellAt(Vector2 screen)
	{
		var p = screen / Scale - new Vector2(BoardX, BoardY);
		if (p.X < 0 || p.Y < 0)
			return null;
		var c = new Cell((int)(p.X / Cell), (int)(p.Y / Cell));
		return c.X < Cells && c.Y < Cells ? c : null;
	}

	public static Vector2 V(Cell c) => new(c.X, c.Y);

	public static Vector2 V(Direction d) => V(d.Offset());

	// The interface's fixed homes, on the 1920×1080 canvas.
	public static readonly Rect2 TotalBox = new(64, 210, 420, 200);
	public static readonly Rect2 BaseBox = new(64, 432, 190, 84);
	public static readonly Rect2 MultBox = new(294, 432, 190, 84);
	public static readonly Rect2 HeroBox = new(64, 560, 420, 250);
	public static Rect2 SpellSlab(int i) => new(1436, 150 + i * 116, 420, 100);
	public static readonly Rect2 QueueBox = new(1436, 742, 420, 250);
	public static readonly Rect2 EndTurn = new(810, 958, 300, 78);
}
