using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>A row of flat square pips (the floor's fights, the par, a spell's cost): full ones in their colour, the
/// others in the dark of an empty socket.</summary>
[Tool]
sealed partial class Pips : Control
{
	int count = 6, full = 6, blink;
	Color colour = new("feae34");

	/// <summary>An empty pip (pixel's palette, its dark brown).</summary>
	static readonly Color Empty = new("3e2731");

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
				// too small for a token (its notched corners would leave a cross): a flat square
				Ui.R(this, x, y, PipSize, PipSize, i < full ? colour : Empty);
				continue;
			}
			if (i >= full)
			{
				Token.Draw(this, Token.Shape.Slab, at, Empty, shadow: 0);
				continue;
			}
			var spending = i >= full - blink && Math.Sin(Time.GetTicksMsec() * 0.012) > 0;
			Token.Draw(this, Token.Shape.Slab, at, spending ? colour.Lerp(Colors.White, 0.5f) : colour, lift: spending ? 1 : 0);
		}
	}
}
