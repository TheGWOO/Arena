using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The climb, top left (docs/design/climb.md, docs/design/graphic-grammar.md « Phase 4 »): one group of pips per
/// stage, a slab per fight and a skull for its boss; the fights behind you pale gold, the current one gold and raised,
/// the ones ahead sockets; the final boss's skull always lit, the run's promise. In the endless climb: ∞ and the stage's
/// number in gold, then its own fights. After the last skull, that boss's HP in red: the titan waiting.
/// </summary>
sealed partial class Climb : Control
{
	const int Pip = 7, Gap = 3, StageGap = 6;

	static readonly Color Done = new("c9a45c"), BossAhead = new("6e1f2c");

	/// <summary>The stages, the fights of a stage, where the run is (stage and step, from 0).</summary>
	public int Stages { get; set; } = 3;
	public int Steps { get; set; } = 3;
	public int Stage { get; set; }
	public int Step { get; set; }

	/// <summary>The HP of the boss the pips end on: the final boss, or in the endless climb the stage's.</summary>
	public long BossHp { get; set; }

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		var y = MathF.Round((Size.Y - Pip) / 2);
		var x = 0f;
		var endless = Stage >= Stages;
		if (endless)
		{
			// The end card's climb-on mark, then the stage: the same ∞ on the card's slab and here.
			Glyphs.Draw(this, "inf", x, y + 1, Ui.Gold);
			x += 9;
			var label = (Stage + 1).ToString();
			Ui.Write(this, label, x, y + 3, 10, Ui.Gold, align: HorizontalAlignment.Left);
			x += Ui.Pixel.GetStringSize(label, HorizontalAlignment.Left, -1, 10).X + 3;
		}
		var first = endless ? Stage : 0;
		var last = endless ? Stage : Stages - 1;
		for (var g = first; g <= last; g++)
		{
			for (var i = 0; i < Steps; i++)
			{
				var place = g < Stage || g == Stage && i < Step ? -1 : g == Stage && i == Step ? 0 : 1;
				if (i == Steps - 1)
					Skull(x, y, place, final: !endless && g == Stages - 1);
				else if (place < 0)
					Token.Draw(this, Token.Shape.Slab, new Rect2(x, y, Pip, Pip), Done, shadow: 0.6f);
				else if (place == 0)
					Token.Draw(this, Token.Shape.Slab, new Rect2(x, y, Pip, Pip), Ui.Gold, lift: 1, shadow: 0.6f);
				else
					Token.Draw(this, Token.Shape.Slab, new Rect2(x, y, Pip, Pip), Ui.Line2, sunk: true);
				x += Pip + Gap;
			}
			x += StageGap - Gap;
		}
		if (BossHp > 0)
			Ui.Write(this, Ui.Badge(BossHp), x - StageGap + Gap, y + 3, 10, Ui.Red, align: HorizontalAlignment.Left);
	}

	/// <summary>A boss: a skull, dim ahead, red when it is the next fight, pale once beaten; the final one always lit.</summary>
	void Skull(float x, float y, int place, bool final)
	{
		var c = place < 0 ? Done : place == 0 || final ? Ui.Red : BossAhead;
		var lift = place == 0 ? 1 : 0;
		Glyphs.Draw(this, "skull", x, y - lift, c);
	}
}
