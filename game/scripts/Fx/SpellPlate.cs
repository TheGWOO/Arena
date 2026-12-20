using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A spell's plate, the same everywhere (the bar's hover, a loot card, the shop, the replace prompt), in the order of
/// docs/design/spells.md §2. At a glance, no words: AP pips; uses (∞, or pips); one targeting glyph (the area's cells,
/// the pattern as arms or corners); the range as numbers, or a glyph for contact and self; "through" only when it
/// needs no line of sight; a mini-grid of the reach with the area on one example target. Then the payoff: the Base in
/// its teal box, the effects as icon and number, the figures it can form in gold. Archetype chips on the top edge.
/// An upgrade shows what it changes, before › after, in gold. Drawn by code on the 640×360 canvas, 82×122 pixels.
/// </summary>
[GlobalClass]
public sealed partial class SpellPlate : Control
{
	public static readonly Vector2 PlateSize = new(82, 122);

	SpellDef? spell, before;
	int rangeBonus;

	public override void _Ready()
	{
		CustomMinimumSize = PlateSize;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	/// <summary>
	/// Shows <paramref name="s"/>. <paramref name="was"/>: the spell before an upgrade, whose changes show in gold.
	/// <paramref name="bonus"/>: the build's range bonus, shown in gold when the spell can take it.
	/// </summary>
	public void Setup(SpellDef s, SpellDef? was = null, int bonus = 0)
	{
		spell = s;
		before = was;
		rangeBonus = s.RangeBoostable ? bonus : 0;
		CustomMinimumSize = PlateSize;
		QueueRedraw();
	}

	static readonly Color Ink = new("1a1420"), Box = new("1d1922"), Panel2 = new("29232f"), Rim = new("3b3343"),
		Rim2 = new("5a4e64"), Text = new("f4ecdf"), Dim = new("a197a8"), Gold = new("ffb81c"), Teal = new("3ec7c0"),
		TealFill = new("173634"), Cell = new("2a2430"), Reach = new("4a4054");

	public override void _Draw()
	{
		if (spell is not { } s)
			return;
		var w = PlateSize.X;
		var h = PlateSize.Y;
		// the slab: shadow, lip, face, rim, lit top edge
		R(0, 3, w, h, new Color(0, 0, 0, 0.45f));
		R(0, 0, w, h, Rim);
		R(1, 1, w - 2, h - 2, Panel2);
		R(1, 1, w - 2, 1, new Color(1, 1, 1, 0.08f));

		// the emblem
		var upgraded = before is not null;
		R(21, 8, 38, 38, upgraded ? Gold : Rim2);
		R(22, 9, 36, 36, Box);
		DrawTextureRect(Ui.Icon(Ui.EmblemOf(s.Id)), new Rect2(24, 11, 32, 32), false, Text);
		if (upgraded)
		{
			R(53, 3, 11, 8, Gold);
			Glyphs.Draw(this, "chevron", 55, 5, Ink);
		}

		// cost and uses, top right
		var costChanged = upgraded && before!.Cost != s.Cost;
		Pips(w - 4, 6, s.Cost, costChanged ? Gold : Gold, 3);
		if (costChanged)
			Write($"{before!.Cost}›", w - 6 - s.Cost * 4, 4, Dim, HorizontalAlignment.Right);
		if (s.Unlimited)
			Glyphs.Draw(this, "inf", w - 11, 13, Text);
		else if (s.Uses > 1)
			Pips(w - 4, 13, s.Uses, Text, 3);

		// targeting, range, the exception
		var x = 4f;
		if (!(s.OnSelf && !s.IsArea))
		{
			Target(s, x, 49);
			x += 20;
		}
		x = Range(s, x, 53);
		if (s.RangeMax > 1 && !s.LineOfSight)
			Glyphs.Draw(this, "lob", x + 3, 54, Text);

		// the reach
		if (s.RangeMax > 0 || s.IsArea)
			MiniGrid(s, 4, 69);

		// the payoff, bottom row
		x = 4;
		if (s.Base > 0)
		{
			var baseChanged = upgraded && before!.Base != s.Base;
			var label = s.Base.ToString();
			var tw = Ui.Pixel.GetStringSize(label, HorizontalAlignment.Left, -1, 10).X;
			R(x, h - 18, tw + 6, 14, baseChanged ? Gold : Teal);
			R(x + 1, h - 17, tw + 4, 12, TealFill);
			Write(label, x + 3, h - 15, Text);
			x += tw + 9;
		}
		x = Effects(s, x, h - 15);
		var fx = w - 4;
		foreach (var figure in s.Figures)
		{
			var name = figure switch
			{
				Core.Fights.Figure.Dos => "dos",
				Core.Fights.Figure.Collision => "collision",
				_ => "explosion",
			};
			fx -= Glyphs.Size(name).X + 2;
			Glyphs.Draw(this, name, fx + 2, h - 14 + (name == "dos" ? 2 : 0), Gold);
		}

		// archetypes on the top edge
		for (var i = 0; i < s.Zones.Count && i < 2; i++)
			Archetypes.Chip(this, s.Zones[i], -4 + i * 10, -5);
	}

	/// <summary>The area's cells (gold when an area) with the pattern as arms (in line) or corners (diagonal), 17×17.</summary>
	void Target(SpellDef s, float x, float y)
	{
		string[] cells = s.Area switch
		{
			Area.Cross => ["010", "111", "010"],
			Area.Circle => ["111", "101", "111"],
			Area.Line => ["010", "010", "010"],
			_ => ["000", "010", "000"],
		};
		var col = s.IsArea ? Gold : Text;
		for (var j = 0; j < 3; j++)
		{
			for (var i = 0; i < 3; i++)
			{
				if (cells[j][i] == '1')
					R(x + 3 + i * 4, y + 3 + j * 4, 3, 3, col);
			}
		}
		if (s.Pattern == Pattern.Line)
		{
			R(x + 7, y, 3, 2, Text);
			R(x + 7, y + 15, 3, 2, Text);
			R(x, y + 7, 2, 3, Text);
			R(x + 15, y + 7, 2, 3, Text);
		}
		else if (s.Pattern == Pattern.Diagonal)
		{
			foreach (var (cx, cy) in new[] { (0, 0), (15, 0), (0, 15), (15, 15) })
				R(x + cx, y + cy, 2, 2, Text);
		}
	}

	/// <summary>The range: "2-5", or a glyph for contact and self; before › after in gold for an upgrade or a bonus.</summary>
	float Range(SpellDef s, float x, float y)
	{
		if (s.OnSelf)
		{
			Glyphs.Draw(this, "self", x, y, Gold);
			return x + 6;
		}
		if (s.RangeMax <= 1)
		{
			Glyphs.Draw(this, "contact", x, y + 2, Text);
			return x + 8;
		}
		string Span(int lo, int hi) => lo == hi ? $"{hi}" : $"{lo}-{hi}";
		var now = Span(s.RangeMin, s.RangeMax + rangeBonus);
		if (before is { } b && (b.RangeMin != s.RangeMin || b.RangeMax != s.RangeMax))
		{
			x = Write(Span(b.RangeMin, b.RangeMax) + "›", x, y - 2, Dim);
			return Write(now, x, y - 2, Gold);
		}
		return Write(now, x, y - 2, rangeBonus > 0 ? Gold : Text);
	}

	/// <summary>Effects as icon and number: push, pull, turn, teleport, swap, bomb, rock, Saignée's trade.</summary>
	float Effects(SpellDef s, float x, float y)
	{
		switch (s.Effect)
		{
			case SpellEffect.Push:
				Glyphs.Draw(this, "arrow", x, y + 1, Text);
				x = Write($"{s.Amount}", x + 8, y - 1, Text) + 2;
				break;
			case SpellEffect.Pull:
				Glyphs.Draw(this, "pull", x, y + 1, Text);
				x = Write($"{s.Amount}", x + 8, y - 1, Text) + 2;
				break;
			case SpellEffect.Teleport or SpellEffect.Swap or SpellEffect.PlaceBomb or SpellEffect.PlaceRock:
				var icon = s.Effect switch
				{
					SpellEffect.Teleport => "wind",
					SpellEffect.Swap => "swap",
					SpellEffect.PlaceBomb => "bomb",
					_ => "wall",
				};
				DrawTextureRect(Ui.Icon(icon), new Rect2(x, y - 3, 12, 12), false, Text);
				x += 14;
				break;
			case SpellEffect.Bleed:
				x = Write($"-{s.Amount}", x, y - 1, new Color("ff4a3d"));
				Glyphs.Draw(this, "heart", x + 1, y + 1, new Color("ff4a3d"));
				x = Write("›+2", x + 9, y - 1, Text);
				Glyphs.Draw(this, "gem", x + 1, y, Gold);
				x += 9;
				break;
		}
		if (s.Turns)
		{
			Glyphs.Draw(this, "turn", x, y, Gold);
			x += 9;
		}
		return x;
	}

	/// <summary>The reach from the hero (gold, centre), the castable cells lit, the area in gold dither on one example target.</summary>
	void MiniGrid(SpellDef s, float x0, float y0)
	{
		var hi = s.RangeMax + rangeBonus;
		var lo = s.RangeMin;
		var r = Math.Clamp(hi + (s.IsArea ? 1 : 0), 2, 7);
		var cell = hi > 4 ? 2 : 3;
		var pitch = cell + 1;
		int tx = 0, ty = -hi;
		if (s.Pattern == Pattern.Diagonal)
			(tx, ty) = (Math.Min(hi, r), -Math.Min(hi, r));
		var area = new HashSet<(int, int)>();
		switch (s.Area)
		{
			case Area.Cross:
				foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
					area.Add((tx + dx, ty + dy));
				break;
			case Area.Circle:
				for (var dx = -1; dx <= 1; dx++)
				{
					for (var dy = -1; dy <= 1; dy++)
					{
						if (dx != 0 || dy != 0 || !s.OnSelf)
							area.Add((tx + dx, ty + dy));
					}
				}
				break;
			case Area.Line:
				for (var i = 0; i < 3; i++)
					area.Add((0, -Math.Max(lo, 1) - i));
				break;
			default:
				if (hi > 0)
					area.Add((tx, ty));
				break;
		}
		for (var y = -r; y <= r; y++)
		{
			for (var x = -r; x <= r; x++)
			{
				var px = x0 + (x + r) * pitch;
				var py = y0 + (y + r) * pitch;
				R(px, py, cell, cell, InReach(s, x, y, lo, hi) ? Reach : Cell);
				if (area.Contains((x, y)))
				{
					for (var i = 0; i < cell; i++)
					{
						for (var j = 0; j < cell; j++)
						{
							if ((i + j) % 2 == 0)
								R(px + i, py + j, 1, 1, Gold);
						}
					}
				}
				if (x == 0 && y == 0)
					R(px, py, cell, cell, Gold);
			}
		}
	}

	static bool InReach(SpellDef s, int x, int y, int lo, int hi)
	{
		var d = Math.Abs(x) + Math.Abs(y);
		return s.Pattern switch
		{
			Pattern.Line => (x == 0 || y == 0) && d >= lo && d <= hi,
			Pattern.Diagonal => Math.Abs(x) == Math.Abs(y) && Math.Abs(x) >= lo && Math.Abs(x) <= hi,
			_ => d >= lo && d <= hi,
		};
	}

	void Pips(float right, float y, int n, Color c, int size)
	{
		for (var i = 0; i < n; i++)
		{
			var px = right - (n - i) * (size + 1) + 1;
			R(px, y + 1, size, size, new Color(0, 0, 0, 0.6f));
			R(px, y, size, size, c);
		}
	}

	/// <summary>A line of the pixel font at size 10, top-left near (x, y); returns where it ends.</summary>
	float Write(string text, float x, float y, Color c, HorizontalAlignment align = HorizontalAlignment.Left)
	{
		var font = Ui.Pixel;
		var tw = font.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X;
		var left = align == HorizontalAlignment.Right ? x - tw : x;
		var at = new Vector2(MathF.Round(left), MathF.Round(y + 8));
		DrawString(font, at + new Vector2(1, 1), text, HorizontalAlignment.Left, -1, 10, new Color(0, 0, 0, 0.8f));
		DrawString(font, at, text, HorizontalAlignment.Left, -1, 10, c);
		return left + tw;
	}

	void R(float x, float y, float w, float h, Color c) => DrawRect(new Rect2(x, y, w, h), c);
}
