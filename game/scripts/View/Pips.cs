using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>A row of square pips (the floor's fights, the par) as small slab tokens: full ones raised in their colour,
/// the others sockets. Under 5 px (a spell's cost in the bar), flat squares.</summary>
[Tool]
sealed partial class Pips : Control
{
	int count = 6, full = 6, blink;
	Color colour = new("ffb81c");

	[Export] public int Count { get => count; set { count = value; QueueRedraw(); } }
	[Export] public int Full { get => full; set { full = value; QueueRedraw(); } }
	[Export] public Color Colour { get => colour; set { colour = value; QueueRedraw(); } }
	[Export] public int PipSize { get; set; } = 7;
	[Export] public int Gap { get; set; } = 3;
	[Export] public bool AlignRight { get; set; }

	/// <summary>How many of the last full pips are shown as about to be spent.</summary>
	public int Blink { get => blink; set { if (blink != value) { blink = value; QueueRedraw(); } } }

	public override void _Process(double delta)
	{
		if (blink > 0)
			QueueRedraw();
	}

	public override void _Draw()
	{
		var y = MathF.Round((Size.Y - PipSize) / 2);
		for (var i = 0; i < count; i++)
		{
			var x = i * (PipSize + Gap) + (AlignRight ? Size.X - (count * (PipSize + Gap) - Gap) : 0);
			var at = new Rect2(x, y, PipSize, PipSize);
			if (PipSize < 5)
			{
				// too small for a token (its notched corners would leave a cross): a flat square with its light
				Ui.R(this, x, y, PipSize, PipSize, i < full ? colour : Ui.Line);
				if (i < full)
					Ui.R(this, x, y, PipSize, 1, new Color(1, 1, 1, 0.35f));
				continue;
			}
			if (i >= full)
			{
				Token.Draw(this, Token.Shape.Slab, at, colour, sunk: true);
				continue;
			}
			var spending = i >= full - blink && Math.Sin(Time.GetTicksMsec() * 0.012) > 0;
			Token.Draw(this, Token.Shape.Slab, at, spending ? colour.Lerp(Colors.White, 0.5f) : colour, lift: spending ? 1 : 0);
		}
	}
}
