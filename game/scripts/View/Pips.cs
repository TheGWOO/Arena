using Godot;

namespace Arena.Game.View;

/// <summary>A row of square pips (AP, MP, the floor's fights): full ones lit in their colour, spent ones hollow.</summary>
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
			if (i < full)
			{
				var spending = i >= full - blink && Math.Sin(Time.GetTicksMsec() * 0.012) > 0;
				var c = spending ? new Color(1, 0.95f, 0.8f) : colour;
				Ui.R(this, x, y, PipSize, PipSize, c);
				Ui.R(this, x, y, PipSize, 1, new Color(1, 1, 1, 0.35f));
				Ui.R(this, x, y + PipSize - 1, PipSize, 1, new Color(0, 0, 0, 0.3f));
			}
			else
			{
				Ui.R(this, x, y, PipSize, PipSize, Ui.Line);
				Ui.R(this, x + 2, y + 2, PipSize - 4, PipSize - 4, Ui.Ink);
			}
		}
	}
}
