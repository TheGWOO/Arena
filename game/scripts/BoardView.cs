using Arena.Core.Grid;
using Arena.Core.Rounds;
using Godot;

namespace Arena.Game;

/// <summary>
/// Draws the grid, the hero and the targets, and reports the cell under the mouse. It only reads the round; the screen
/// decides what a click does.
/// </summary>
public partial class BoardView : Control
{
	public const float CellSize = 118f;
	const float Gap = 4f;

	static readonly Color CellColor = new("2b2f3a");
	static readonly Color ReachColor = new("2c4a66");
	static readonly Color CastColor = new("6b4a1c");
	static readonly Color PreviewColor = new("f2c14e");
	static readonly Color ObstacleColor = new("5a606b");
	static readonly Color HeroColor = new("e8c35a");
	static readonly Color BackColor = new("ff5c5c");

	public Round? Round { get; set; }
	public IReadOnlyCollection<Cell> Reach { get; set; } = [];
	public IReadOnlyCollection<Cell> CastCells { get; set; } = [];
	public IReadOnlyCollection<Cell> PreviewCells { get; set; } = [];
	public Cell? Hovered { get; private set; }

	public event Action<Cell, MouseButton>? CellClicked;
	public event Action<Cell?>? HoverChanged;

	public Vector2 CenterOf(Cell c) => new((c.X + 0.5f) * CellSize, (c.Y + 0.5f) * CellSize);

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Stop;
		if (Round is { } r)
			Size = new Vector2(r.Size * CellSize, r.Size * CellSize);
	}

	public override void _GuiInput(InputEvent e)
	{
		if (e is InputEventMouseMotion motion)
		{
			var cell = CellAt(motion.Position);
			if (cell != Hovered)
			{
				Hovered = cell;
				HoverChanged?.Invoke(cell);
				QueueRedraw();
			}
		}
		else if (e is InputEventMouseButton { Pressed: true } button && CellAt(button.Position) is { } clicked)
		{
			CellClicked?.Invoke(clicked, button.ButtonIndex);
			AcceptEvent();
		}
	}

	public void SetHovered(Cell? cell)
	{
		Hovered = cell;
		HoverChanged?.Invoke(cell);
		QueueRedraw();
	}

	Cell? CellAt(Vector2 p)
	{
		if (Round is null)
			return null;
		var c = new Cell((int)Mathf.Floor(p.X / CellSize), (int)Mathf.Floor(p.Y / CellSize));
		return Round.InBounds(c) ? c : null;
	}

	public override void _Draw()
	{
		if (Round is not { } round)
			return;
		var font = ThemeDB.FallbackFont;

		for (var y = 0; y < round.Size; y++)
		{
			for (var x = 0; x < round.Size; x++)
			{
				var cell = new Cell(x, y);
				var color = CastCells.Contains(cell) ? CastColor : Reach.Contains(cell) ? ReachColor : CellColor;
				DrawRect(CellRect(cell), color);
				if (PreviewCells.Contains(cell))
					DrawRect(CellRect(cell), PreviewColor, filled: false, width: 4f);
			}
		}
		if (Hovered is { } hovered)
			DrawRect(CellRect(hovered), Colors.White with { A = 0.7f }, filled: false, width: 2f);

		foreach (var obstacle in round.Obstacles)
		{
			var r = CellRect(obstacle).Grow(-14f);
			DrawRect(r, ObstacleColor);
			DrawRect(r, ObstacleColor.Darkened(0.4f), filled: false, width: 3f);
		}

		foreach (var target in round.Targets)
			DrawTarget(round, target, font);

		var hero = CenterOf(round.Hero);
		DrawCircle(hero, CellSize * 0.32f, HeroColor);
		DrawArc(hero, CellSize * 0.32f, 0, Mathf.Tau, 48, HeroColor.Darkened(0.5f), 3f);
		DrawString(font, hero + new Vector2(-40, 9), "Héros", HorizontalAlignment.Center, 80, 22, new Color("2a2110"));
	}

	void DrawTarget(Round round, Target target, Font font)
	{
		var r = CellRect(target.Cell).Grow(-12f);
		var body = target.Def.Behaviour == Arena.Core.Content.Behaviour.Brute ? new Color("b8453f") : new Color("c9b48a");
		DrawRect(r, body);

		// The back edge, where hits count « de dos ».
		var back = target.Facing.Opposite().Offset();
		var center = CenterOf(target.Cell);
		var half = r.Size.X / 2;
		var backCenter = center + new Vector2(back.X, back.Y) * (half - 4);
		var along = new Vector2(back.Y, back.X) * (half - 6);
		DrawLine(backCenter - along, backCenter + along, BackColor, 8f);

		// The facing: a triangle on the front edge.
		var front = target.Facing.Offset();
		var f = new Vector2(front.X, front.Y);
		var tip = center + f * (half + 8);
		var side = new Vector2(f.Y, f.X) * 16;
		DrawColoredPolygon([tip, center + f * (half - 14) + side, center + f * (half - 14) - side], Colors.White);

		var ink = new Color("1d1d1d");
		DrawString(font, new Vector2(r.Position.X, center.Y + 2), target.Def.Name, HorizontalAlignment.Center, r.Size.X, 16, ink);
		DrawString(font, new Vector2(r.Position.X, center.Y + 24), $"{target.Hp}/{target.Def.Hp}", HorizontalAlignment.Center, r.Size.X, 18, ink);

		var intention = SpellText.Intention(round.IntentionOf(target));
		if (intention.Length > 0)
		{
			var color = round.IntentionOf(target) == Intention.Strike ? new Color("7a0f0f") : ink with { A = 0.65f };
			DrawString(font, new Vector2(r.Position.X, r.Position.Y + 28), intention, HorizontalAlignment.Center, r.Size.X, 15, color);
		}
	}

	Rect2 CellRect(Cell c) =>
		new(new Vector2(c.X * CellSize + Gap / 2, c.Y * CellSize + Gap / 2), new Vector2(CellSize - Gap, CellSize - Gap));
}
