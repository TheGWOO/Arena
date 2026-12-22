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
	public bool ApGained { get; set; }
	public bool MpGained { get; set; }
	public bool HpGained { get; set; }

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
		Ui.Glyph(this, "heart", 112, 11, Hud.Hot, 2);
		Ui.Write(this, value.ToString(), 119, 36, value >= 100 ? 19 : 23, HpGained ? Hud.Mint : colour);
		Hud.Caption(this, $"/ {MaxHpNext}", 119, 53, 10, Hud.Quiet);
		Ui.R(this, 100, 66, 38, 2, Hud.Line);
		Ui.R(this, 100, 66, MathF.Round(38 * Math.Clamp(Hp / Math.Max(1, MaxHp), 0, 1)), 2, Hud.Hot);

		Ui.R(this, 75, 94, 1, 31, Hud.Line);
		ResourceRow(40, "PA", Ap, ApMax, ApBlink, ApNext, Hud.Amber, true);
		ResourceRow(110, "PM", Mp, MpMax, MpBlink, MpNext, Hud.Mint, false);
	}

	void Count(string label, float x, int current, int next, Color tint)
	{
		Ui.Write(this, label, x, 10, 10, tint);
		Ui.Write(this, next.ToString(), x, 28, 20, next == current ? tint : next < current ? Hud.Hot : Hud.Paper);
	}

	void ResourceRow(int x, string label, int left, int max, int blink, int next, Color tint, bool diamond)
	{
		if (diamond ? ApGained : MpGained)
		{
			Hud.RoundBox(this, x - 32, 90, 64, 39, Ui.A(tint, .22f));
			tint = Ui.White;
		}
		var text = next < left ? Hud.Hot : next > left ? Hud.Paper : tint;
		Ui.Write(this, next.ToString(), x - 10, 104, next < 10 ? 21 : 18, text);
		Ui.Write(this, label, x + 10, 106, 10, tint);
		var count = Math.Max(Math.Max(max, left), next);
		var step = Math.Min(8f, 59f / Math.Max(1, count));
		var radius = step * 0.34f;
		var pulse = Math.Sin(Time.GetTicksMsec() * 0.012) > 0;
		for (var i = 0; i < count; i++)
		{
			var spend = i < left && i >= left - blink;
			var face = i >= next ? i < left && pulse ? Hud.Hot : Hud.Line
				: i >= left || spend && pulse ? Hud.Paper : tint;
			var at = new Vector2(x + (i - (count - 1) * .5f) * step, spend ? 120 : 122);
			if (diamond)
			{
				DrawSetTransform(at, Mathf.Pi / 4);
				DrawRect(new Rect2(-radius * .77f, -radius * .77f, radius * 1.54f, radius * 1.54f), face, true, -1, true);
				DrawSetTransform(Vector2.Zero);
			}
			else
				DrawCircle(at, radius, face, true, -1, true);
		}
	}
}
