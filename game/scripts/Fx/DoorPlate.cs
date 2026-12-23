using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A door to the next fight, a tall plate: an arch standing on the table, its reward at the top in its kind's
/// shape (spell: a square plate; relic: a round medallion; upgrade: a plate and a gold chevron), the foes waiting on
/// their red bases, and their combined starting HP. A boss's arch has a red rim.
/// </summary>
[GlobalClass]
public sealed partial class DoorPlate : Plate
{
	TableauDef? door;
	long? enemyHp;
	readonly List<Texture2D> foes = [];
	internal override Vector2 PictureBand => new(60, Height - 25);

	public void Setup(TableauDef d, GameContent content, long? total = null)
	{
		door = d;
		enemyHp = total;
		foes.Clear();
		foreach (var glyph in string.Concat(d.Layout))
		{
			if (content.EnemyByGlyph(glyph) is { IsObject: false } enemy)
				foes.Add(Art.Sprite(Art.SpriteOf(enemy.Id)));
		}
		Changed();
	}

	static readonly Color Box = new("4f2230"), Doorway = new("190e21"), Base = new("7a2a3d");

	public override void _Draw()
	{
		if (door is not { } d)
			return;
		var (w, h) = (Width, Height);
		var rim = d.Boss ? Red : d.LootKind == Reward.Rare ? Gold : Rim2;
		if (Shadow)
			Arch(0, 3, w, h, new Color(0, 0, 0, 0.45f));
		Arch(0, 0, w, h, rim);
		Arch(1, 1, w - 2, h - 2, Box);
		Arch(6, 6, w - 12, h - 6, rim);
		Arch(7, 7, w - 14, h - 7, Doorway);

		// Leave space between the token and its name on the wide doors.
		var c = new Vector2(MathF.Round(w / 2), Wide ? 26 : 30);
		// a token stands upright, 11×14 at ×2 (art's), or the code's stand-in at that size
		var upright = new Rect2(c.X - 11, c.Y - 14, 22, 28);
		switch (d.LootKind)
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
				Missed($"door reward {d.LootKind}", 0);
				break;
		}

		var gain = d.LootKind switch
		{
			Reward.Relic or Reward.Rare => "Relique",
			Reward.Spell => "Sort",
			Reward.Upgrade => "Forge",
			_ => "",
		};
		Caption(gain, Wide ? 49 : 51, d.LootKind == Reward.Rare ? Gold : Text, title: true);

		// Keep full-size silhouettes on a roomy arch and a separate footprint for each foe in a crowd.
		var panorama = Wide && foes.Count <= 4;
		if (panorama)
			Horizon(d.LootKind == Reward.Rare);
		var pitch = MathF.Min(Wide ? 32 : 22, MathF.Floor((w - 14) / Math.Max(1, Math.Min(4, foes.Count))));
		for (var i = 0; i < foes.Count; i++)
		{
			var row = i / 4;
			var inRow = Math.Min(4, foes.Count - row * 4);
			var cx = MathF.Round(w / 2 - inRow * pitch / 2f + (i % 4) * pitch + pitch / 2f);
			var baseY = (panorama ? 120 : Wide ? 96 : 78) + row * (Wide ? 32 : 21);
			Token.Draw(this, Token.Shape.Disc, new Rect2(cx - 7, baseY - 3, 15, 6), Base);
			var t = foes[i];
			var scale = MathF.Min(1, pitch / Math.Max(t.GetWidth(), t.GetHeight()));
			var (fw, fh) = (MathF.Round(t.GetWidth() * scale), MathF.Round(t.GetHeight() * scale));
			DrawTextureRect(t, new Rect2(cx - MathF.Floor(fw / 2f), baseY - (fh - 2), fw, fh), false);
		}

		// what it promises, read as a plate's tier: the seal at its foot (OfferCard sets it: a rare or a legendary reward)
		Tactile.Seal(this, w / 2, h, Rarity ?? Tactile.Tier.Common);

		// Compare absolute totals on the same scale as the goal bar. The art preview has no run.
		if (enemyHp is { } hp)
		{
			var label = $"{Ui.Number(hp)} PV";
			int size = Wide ? 13 : 10;
			var tw = Ui.Display.GetStringSize(label, fontSize: size).X;
			var x = MathF.Round((w - tw - 9) / 2);
			Glyphs.Draw(this, "skull", x, h - 19, Red);
			Ui.Write(this, label, x + 10, h - 16, size, new Color("ff8269"), align: HorizontalAlignment.Left);
		}
	}

	// A cut sunset above the ridge. The darker foreground separates the feet from the reward.
	void Horizon(bool rare)
	{
		var w = Width;
		var sun = new Vector2(rare ? w - 39 : 39, 82);
		var light = rare ? Gold : new Color("ff6236");
		DrawCircle(sun, 21, light);
		for (int i = 0; i < 7; i++)
			R(sun.X - 22, 75 + i * 4, 44, i < 3 ? 1 : 2, Doorway);
		R(sun.X - 25, 70, 16, 1, Doorway);
		R(sun.X - 28, 70, 9, 1, light);
		R(sun.X + 13, 65, 13, 1, light);
		DrawColoredPolygon([new(7, 83), new(22, 78), new(41, 85), new(70, 81), new(w - 18, 73),
			new(w - 7, 77), new(w - 7, 116), new(7, 116)], rare ? Box : new Color("412033"));
		DrawColoredPolygon([new(7, 89), new(20, 85), new(57, 90), new(w - 23, 84), new(w - 7, 90),
			new(w - 7, 129), new(7, 129)], Ink);
		R(7, 119, w - 14, 2, Box);
		R(10, 123, 32, 1, Rim);
		R(w - 58, 126, 40, 1, Box);
		R(w - 32, 122, 22, 1, Rim);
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
