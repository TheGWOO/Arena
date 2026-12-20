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

	/// <summary>What an offer under the pointer would make of them (the same when nothing is hovered).</summary>
	public int HpNext { get; set; }
	public int MaxHpNext { get; set; } = 1;
	public int ApNext { get; set; }
	public int MpNext { get; set; }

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
		if (MaxHpNext != MaxHp || HpNext != hp)
			Ui.Write(this, $"{HpNext}/{MaxHpNext}", w, 5, 10, MaxHpNext < MaxHp ? Ui.Red : Ui.Teal, align: HorizontalAlignment.Right);
		else
			Ui.Write(this, hp.ToString(), w, 5, 10, hp * 3 <= MaxHp ? Ui.Red : Ui.Text, align: HorizontalAlignment.Right);

		Row("ap", 14, Ap, ApMax, ApBlink, ApNext, Ui.Gold, 10);
		Row("mp", 27, Mp, MpMax, MpBlink, MpNext, Ui.Blue, 10);

		// A stat an offer would change: the gems it adds pulse white, the ones it takes pulse red, its number is the after.
		void Row(string glyph, float y, int left, int max, int blink, int next, Color colour, int step)
		{
			for (var i = 0; i < Math.Max(Math.Max(max, left), next); i++)
			{
				var on = i < left;
				var spending = on && i >= left - blink && pulse;
				var gained = !on && i < next;
				var lost = on && i >= next;
				var c = gained ? (pulse ? Colors.White : colour) : lost ? (pulse ? Ui.Red : Ui.Line2) : !on ? Ui.Line2 : spending ? new Color(1, 0.95f, 0.8f) : colour;
				Ui.Glyph(this, glyph, i * step + (glyph == "mp" ? 1 : 0), y, c);
			}
			var shown = next != left ? next : left - blink;
			Ui.Write(this, shown.ToString(), w, y + 3, 10, next < left ? Ui.Red : next > left ? Colors.White : colour, align: HorizontalAlignment.Right);
		}
	}
}
