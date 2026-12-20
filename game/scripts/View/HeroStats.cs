using Godot;

namespace Arena.Game.View;

/// <summary>
/// The hero's stats in the bottom bar, without words: a heart, a bar and the HP; gold gems for AP; blue boots for MP.
/// The AP or MP about to be spent pulse.
/// </summary>
sealed partial class HeroStats : Control
{
	public float Hp { get; set; }
	public int MaxHp { get; set; } = 1;
	public int Ap { get; set; }
	public int ApMax { get; set; }
	public int ApBlink { get; set; }
	public int Mp { get; set; }
	public int MpMax { get; set; }
	public int MpBlink { get; set; }

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		var w = Size.X;
		var pulse = Math.Sin(Time.GetTicksMsec() * 0.012) > 0;

		Ui.Glyph(this, "heart", 0, 2, Ui.Red);
		var bw = w - 38;
		Ui.R(this, 10, 3, bw, 5, new Color("3a1c20"));
		var lit = MathF.Round(bw * Math.Clamp(Hp / Math.Max(1, MaxHp), 0, 1));
		Ui.R(this, 10, 3, lit, 5, new Color("c9433b"));
		Ui.R(this, 10, 3, lit, 1, new Color("ff8a7a"));
		var hp = (int)MathF.Round(Hp);
		Ui.Write(this, hp.ToString(), w, 5, 10, hp * 3 <= MaxHp ? Ui.Red : Ui.Text, align: HorizontalAlignment.Right);

		Row("ap", 14, Ap, ApMax, ApBlink, Ui.Gold, 10);
		Row("mp", 27, Mp, MpMax, MpBlink, Ui.Blue, 10);

		void Row(string glyph, float y, int left, int max, int blink, Color colour, int step)
		{
			for (var i = 0; i < Math.Max(max, left); i++)
			{
				var on = i < left;
				var spending = on && i >= left - blink && pulse;
				var c = !on ? Ui.Line2 : spending ? new Color(1, 0.95f, 0.8f) : colour;
				Ui.Glyph(this, glyph, i * step + (glyph == "mp" ? 1 : 0), y, c);
			}
			Ui.Write(this, (left - blink).ToString(), w, y + 3, 10, colour, align: HorizontalAlignment.Right);
		}
	}
}
