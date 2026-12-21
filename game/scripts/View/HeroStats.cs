using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>Actual resources stay readable while lifted pips show the cost under the pointer.</summary>
sealed partial class HeroStats : Control
{
	bool compact;

	public bool Compact
	{
		set
		{
			compact = value;
			Box("HpTip", value ? new Rect2(0, 0, 52, 44) : new Rect2(96, 4, 51, 77));
			Box("ApTip", value ? new Rect2(52, 0, 40, 44) : new Rect2(6, 86, 68, 48));
			Box("MpTip", value ? new Rect2(92, 0, 40, 44) : new Rect2(76, 86, 68, 48));
		}
	}

	void Box(string name, Rect2 rect)
	{
		var box = GetNode<Control>(name);
		box.Position = rect.Position;
		box.Size = rect.Size;
	}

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
		var hp = (int)MathF.Round(Hp);
		var change = MaxHpNext != MaxHp || HpNext != hp;
		var value = change ? HpNext : hp;
		var colour = change ? HpNext < hp ? Hud.Hot : Hud.Mint : hp * 3 <= MaxHp ? Hud.Hot : Hud.Paper;
		if (compact)
		{
			Ui.Glyph(this, "heart", 18, 3, Hud.Hot, 2);
			Ui.Write(this, value.ToString(), 25, 26, 20, colour);
			Ui.Write(this, $"/{MaxHpNext}", 25, 40, 10, change ? colour : Hud.Quiet);
			Count("PA", 71, Ap, ApNext, Hud.Amber);
			Count("PM", 111, Mp, MpNext, Hud.Mint);
			return;
		}
		Ui.Glyph(this, "heart", 110, 17, new Color("982239"), 3);
		Ui.Glyph(this, "heart", 110, 15, Hud.Hot, 3);
		Ui.R(this, 113, 18, 3, 3, Hud.Paper);
		Ui.Write(this, value.ToString(), 120, 50, value >= 100 ? 20 : 30, colour);
		Ui.R(this, 100, 69, 40, 4, Hud.Line);
		Ui.R(this, 100, 69, MathF.Round(40 * Math.Clamp(Hp / Math.Max(1, MaxHp), 0, 1)), 4, Hud.Hot);

		DrawSetTransform(new Vector2(0, -14));
		Ui.R(this, 74, 105, 1, 39, Hud.Line);
		// The two gestures sit over the smaller unit letters: an impact and a wing.
		DrawColoredPolygon([new(42, 110), new(49, 108), new(48, 102), new(52, 107), new(60, 103),
			new(56, 109), new(63, 110), new(55, 112), new(54, 116), new(50, 112), new(46, 115),
			new(47, 111)], Hud.Amber);
		Ui.R(this, 50, 109, 4, 2, Hud.Paper);
		DrawColoredPolygon([new(112, 115), new(118, 107), new(134, 102), new(129, 107),
			new(122, 109), new(130, 108), new(126, 111), new(120, 112), new(125, 113),
			new(121, 115)], Hud.Mint);
		ResourceRow(40, "PA", Ap, ApMax, ApBlink, ApNext, Hud.Amber, Token.Shape.Gem);
		ResourceRow(110, "PM", Mp, MpMax, MpBlink, MpNext, Hud.Mint, Token.Shape.Disc);
	}

	void Count(string label, float x, int current, int next, Color tint)
	{
		Ui.Write(this, label, x, 10, 10, tint);
		Ui.Write(this, next.ToString(), x, 28, 20, next == current ? tint : next < current ? Hud.Hot : Hud.Paper);
	}

	void ResourceRow(int x, string label, int left, int max, int blink, int next, Color tint, Token.Shape shape)
	{
		var text = next < left ? Hud.Hot : next > left ? Hud.Paper : tint;
		Ui.Write(this, next.ToString(), x - 10, 117, next < 10 ? 30 : 20, text);
		Ui.Write(this, label, x + 12, 122, 10, tint);
		var count = Math.Max(Math.Max(max, left), next);
		var step = Math.Min(10, 60 / Math.Max(1, count));
		var d = step - 1;
		var pulse = Math.Sin(Time.GetTicksMsec() * 0.012) > 0;
		for (var i = 0; i < count; i++)
		{
			var spend = i < left && i >= left - blink;
			var face = i >= next ? i < left && pulse ? Hud.Hot : Hud.Line
				: i >= left || spend && pulse ? Hud.Paper : tint;
			var at = new Rect2(x - count * step / 2 + i * step, 136, d, d);
			Token.Draw(this, shape, at, face, lift: spend ? 2 : 0, shadow: 0);
		}
	}
}
