using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The hero's stats in the bottom bar, without words, as tokens: a heart and a red slab in its trough for the HP; gold
/// gems for AP, blue discs for MP, each spent one a socket. The AP or MP about to be spent lift and pulse.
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

	const int Step = 10;
	static readonly Color Trough = new("3a1c20"), HpRed = new("c9433b");

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		var w = Size.X;
		var pulse = Math.Sin(Time.GetTicksMsec() * 0.012) > 0;

		Ui.Glyph(this, "heart", 0, 2, Ui.Red);
		var bw = w - 38;
		Token.Draw(this, Token.Shape.Slab, new Rect2(10, 2, bw, 7), Trough, sunk: true);
		var lit = MathF.Round(bw * Math.Clamp(Hp / Math.Max(1, MaxHp), 0, 1));
		if (lit >= 2)
			Token.Draw(this, Token.Shape.Slab, new Rect2(10, 2, lit, 7), HpRed, shadow: 0);
		var hp = (int)MathF.Round(Hp);
		if (MaxHpNext != MaxHp || HpNext != hp)
			Ui.Write(this, $"{HpNext}/{MaxHpNext}", w, 5, 10, MaxHpNext < MaxHp ? Ui.Red : Ui.Teal, align: HorizontalAlignment.Right);
		else
			Ui.Write(this, hp.ToString(), w, 5, 10, hp * 3 <= MaxHp ? Ui.Red : Ui.Text, align: HorizontalAlignment.Right);

		Row(Token.Shape.Gem, 13, Ap, ApMax, ApBlink, ApNext, Ui.Gold);
		Row(Token.Shape.Disc, 26, Mp, MpMax, MpBlink, MpNext, Ui.Blue);

		// A stat an offer would change: the tokens it adds pulse white in their sockets, the ones it takes pulse red, its
		// number is the after.
		void Row(Token.Shape shape, float y, int left, int max, int blink, int next, Color colour)
		{
			for (var i = 0; i < Math.Max(Math.Max(max, left), next); i++)
			{
				var on = i < left;
				var spending = on && i >= left - blink;
				var gained = !on && i < next;
				var lost = on && i >= next;
				var at = new Rect2(i * Step, y, 9, 9);
				if (!on && !(gained && pulse))
					Token.Draw(this, shape, at, colour, sunk: true);
				else if (gained)
					Token.Draw(this, shape, at, Colors.White);
				else if (lost)
					Token.Draw(this, shape, at, pulse ? Ui.Red : colour, sunk: !pulse);
				else if (spending)
					Token.Draw(this, shape, at, pulse ? colour.Lerp(Colors.White, 0.5f) : colour, lift: 1);
				else
					Token.Draw(this, shape, at, colour);
			}
			var shown = next != left ? next : left - blink;
			Ui.Write(this, shown.ToString(), w, y + 3, 10, next < left ? Ui.Red : next > left ? Colors.White : colour, align: HorizontalAlignment.Right);
		}
	}
}
