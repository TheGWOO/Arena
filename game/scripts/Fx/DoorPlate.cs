using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A door to the next fight, 82×122 like the plates: an arch standing on the table, its reward at the top in its kind's
/// shape (spell: a square plate; relic: a round medallion; upgrade: a plate and a gold chevron), the foes waiting on
/// their red bases, and the extra HP in red. A boss's arch has a red rim. No words.
/// </summary>
[GlobalClass]
public sealed partial class DoorPlate : Control, IHeld
{
	/// <summary>Draws its own shadow; off when held, the hand draws one.</summary>
	public bool Shadow { get; set; } = true;

	TableauDef? door;
	readonly List<Texture2D> foes = [];

	public override void _Ready()
	{
		CustomMinimumSize = SpellPlate.PlateSize;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public void Setup(TableauDef d, GameContent content)
	{
		door = d;
		foes.Clear();
		foreach (var glyph in string.Concat(d.Layout))
		{
			if (content.EnemyByGlyph(glyph) is { IsObject: false } enemy)
				foes.Add(Ui.Sprite(Ui.SpriteOf(enemy.Id)));
		}
		CustomMinimumSize = SpellPlate.PlateSize;
		QueueRedraw();
	}

	static readonly Color Box = new("1d1922"), Panel2 = new("29232f"), Rim2 = new("5a4e64"), Text = new("f4ecdf"),
		Gold = new("ffb81c"), Red = new("ff4a3d"), Doorway = new("0f0c13"), Base = new("8a2b33"), BaseFill = new("1a1520");

	public override void _Draw()
	{
		if (door is not { } d)
			return;
		var (w, h) = (SpellPlate.PlateSize.X, SpellPlate.PlateSize.Y);
		var rim = d.Boss ? Red : Rim2;
		if (Shadow)
			Arch(0, 3, w, h, new Color(0, 0, 0, 0.45f));
		Arch(0, 0, w, h, rim);
		Arch(1, 1, w - 2, h - 2, Panel2);
		Arch(7, 7, w - 14, h - 7, Doorway);

		// the reward, its kind's shape
		var c = new Vector2(w / 2, 30);
		switch (d.Reward)
		{
			case "relic":
				DrawCircle(c, 14, Rim2);
				DrawCircle(c, 13, Box);
				DrawTextureRect(Ui.Icon("gem"), new Rect2(c.X - 8, c.Y - 8, 16, 16), false, Text);
				break;
			case "spell":
			case "upgrade":
				var up = d.Reward == "upgrade";
				R(c.X - 13, c.Y - 13, 26, 26, up ? Gold : Rim2);
				R(c.X - 12, c.Y - 12, 24, 24, Box);
				DrawTextureRect(Ui.Icon(up ? "up" : "sword"), new Rect2(c.X - 8, c.Y - 8, 16, 16), false, Text);
				if (up)
				{
					R(c.X + 8, c.Y - 17, 11, 8, Gold);
					Glyphs.Draw(this, "chevron", c.X + 10, c.Y - 15, Box);
				}
				break;
		}

		// the foes on their bases (tokens, as on the board), up to four a row; each figurine at its own size, its feet
		// on its next-to-last row, standing on the base
		const int pitch = 17;
		for (var i = 0; i < foes.Count; i++)
		{
			var row = i / 4;
			var inRow = Math.Min(4, foes.Count - row * 4);
			var cx = MathF.Round(w / 2 - inRow * pitch / 2f + (i % 4) * pitch + pitch / 2f);
			var baseY = 71 + row * 22;
			Token.Draw(this, Token.Shape.Disc, new Rect2(cx - 7, baseY - 3, 15, 6), Base);
			var t = foes[i];
			var (fw, fh) = (t.GetWidth(), t.GetHeight());
			DrawTextureRect(t, new Rect2(cx - MathF.Floor(fw / 2f), baseY - (fh - 2), fw, fh), false);
		}

		// the extra HP
		if (d.HpPercent > 100)
		{
			var label = $"+{d.HpPercent - 100}%";
			var tw = Ui.Pixel.GetStringSize(label, HorizontalAlignment.Left, -1, 10).X;
			var x = (w - tw - 9) / 2;
			Glyphs.Draw(this, "heart", x, h - 17, Red);
			var at = new Vector2(MathF.Round(x + 9), h - 9);
			DrawString(Ui.Pixel, at + new Vector2(1, 1), label, HorizontalAlignment.Left, -1, 10, new Color(0, 0, 0, 0.8f));
			DrawString(Ui.Pixel, at, label, HorizontalAlignment.Left, -1, 10, Red);
		}
	}

	/// <summary>A rect whose top is a half circle, drawn in pixel rows.</summary>
	void Arch(float x, float y, float w, float h, Color c)
	{
		var r = w / 2;
		for (var j = 0; j < r; j++)
		{
			var dy = r - j - 0.5f;
			var half = MathF.Round(MathF.Sqrt(MathF.Max(0, r * r - dy * dy)));
			R(x + r - half, y + j, half * 2, 1, c);
		}
		R(x, y + r, w, h - r, c);
	}

	void R(float x, float y, float w, float h, Color c) => DrawRect(new Rect2(x, y, w, h), c);
}
