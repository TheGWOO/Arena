using Godot;

namespace Arena.Game.View;

/// <summary>One of the grammar's small glyphs as a control (heart, AP gem, MP boot, hourglass, skull, shield, coin).</summary>
[Tool]
sealed partial class Bit : Control
{
	string glyph = "heart";
	Color colour = new("ff4a3d");

	[Export] public string Glyph { get => glyph; set { glyph = value; QueueRedraw(); } }
	[Export] public Color Colour { get => colour; set { colour = value; QueueRedraw(); } }
	[Export] public int Zoom { get; set; } = 1;

	public override void _Draw()
	{
		var size = Ui.GlyphSize(glyph) * Zoom;
		Ui.Glyph(this, glyph, MathF.Round((Size.X - size.X) / 2), MathF.Round((Size.Y - size.Y) / 2), colour, Zoom);
	}
}
