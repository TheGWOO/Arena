using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A door to the next fight, a tall plate: an arch standing on the table, its reward at the top in its kind's
/// shape (spell: a square plate; relic: a round medallion; upgrade: a plate and a gold chevron), the foes waiting on
/// their red bases, and the extra HP in red. A boss's arch has a red rim.
/// </summary>
[GlobalClass]
public sealed partial class DoorPlate : Plate
{
	TableauDef? door;
	readonly List<Texture2D> foes = [];

	public void Setup(TableauDef d, GameContent content)
	{
		door = d;
		foes.Clear();
		foreach (var glyph in string.Concat(d.Layout))
		{
			if (content.EnemyByGlyph(glyph) is { IsObject: false } enemy)
				foes.Add(Art.Sprite(Art.SpriteOf(enemy.Id)));
		}
		Changed();
	}

	static readonly Color Box = new("1d1922"), Doorway = new("0f0c13"), Base = new("8a2b33");

	public override void _Draw()
	{
		if (door is not { } d)
			return;
		var (w, h) = (PlateSize.X, Height);
		var rim = d.Boss ? Red : Rim2;
		if (Shadow)
			Arch(0, 3, w, h, new Color(0, 0, 0, 0.45f));
		Arch(0, 0, w, h, rim);
		Arch(1, 1, w - 2, h - 2, Panel2);
		Arch(7, 7, w - 14, h - 7, Doorway);

		// the reward as a pack shows its contents: its kind's token (Plate.KindToken), the kind's silhouette in small
		var c = new Vector2(MathF.Round(w / 2), 30);
		// a token stands upright, 11×14 at ×2 (art's), or the code's stand-in at that size
		var upright = new Rect2(c.X - 11, c.Y - 14, 22, 28);
		switch (d.Reward)
		{
			case Reward.Relic:
				KindToken(this, Kind.Relic, upright);
				break;
			case Reward.Spell:
				KindToken(this, Kind.Spell, upright);
				break;
			case Reward.Upgrade:
				KindToken(this, Kind.Upgrade, upright);
				break;
			case Reward.Rare:
				KindToken(this, Kind.Relic, upright, rare: true);
				break;
			case Reward.None:
				break;
			default:
				Missed($"door reward {d.Reward}", 0);
				break;
		}

		var gain = d.Reward switch
		{
			Reward.Relic or Reward.Rare => "RELIQUE",
			Reward.Spell => "SORT",
			Reward.Upgrade => "FORGE",
			_ => "",
		};
		Caption(gain, 51, d.Reward == Reward.Rare ? Gold : Text, title: true);

		// the foes on their bases (tokens, as on the board), up to four a row; each figurine at its own size, its feet
		// on its next-to-last row, standing on the base
		const int pitch = 17;
		for (var i = 0; i < foes.Count; i++)
		{
			var row = i / 4;
			var inRow = Math.Min(4, foes.Count - row * 4);
			var cx = MathF.Round(w / 2 - inRow * pitch / 2f + (i % 4) * pitch + pitch / 2f);
			var baseY = 77 + row * 21;
			Token.Draw(this, Token.Shape.Disc, new Rect2(cx - 7, baseY - 3, 15, 6), Base);
			var t = foes[i];
			var (fw, fh) = (t.GetWidth(), t.GetHeight());
			DrawTextureRect(t, new Rect2(cx - MathF.Floor(fw / 2f), baseY - (fh - 2), fw, fh), false);
		}

		// what it promises, read as a plate's tier: the seal at its foot (OfferCard sets it: a rare or a legendary reward)
		Tactile.Seal(this, w / 2, h, Rarity ?? Tactile.Tier.Common);

		// the extra HP
		if (d.HpPercent > 100)
		{
			var label = $"+{d.HpPercent - 100}%";
			var tw = Ui.Pixel.GetStringSize(label, HorizontalAlignment.Left, -1, 10).X;
			var x = (w - tw - 9) / 2;
			Glyphs.Draw(this, "heart", x, h - 17, Red);
			Write(label, x + 9, h - 17, Red);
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
}
