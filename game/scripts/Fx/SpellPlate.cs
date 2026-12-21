using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A spell's plate, the same everywhere (the bar's hover, a loot card, the shop, the replace prompt), in the order of
/// docs/design/spells.md §2. At a glance, no words: its emblem in a lit niche; AP pips; uses (∞, or pips); the range as
/// numbers, or a glyph for contact and self; arms or corners when cast in line or diagonal; an arc when it needs no line
/// of sight; the damage pattern if it has an area. Then the payoff: the Base in its teal box, the effects and the
/// figures it can form as keyword pictograms. Its frame is its archetypes' enamel. An upgrade shows what it changes,
/// before › after, in gold. The shop's plates are shorter, with the area beside the range instead of under it.
/// </summary>
[GlobalClass]
public sealed partial class SpellPlate : Plate
{
	SpellDef? spell, before;
	int rangeBonus;

	/// <summary>
	/// Shows <paramref name="s"/>. <paramref name="was"/>: the spell before an upgrade, whose changes show in gold.
	/// <paramref name="bonus"/>: the build's range bonus, shown in gold when the spell can take it.
	/// </summary>
	public void Setup(SpellDef s, SpellDef? was = null, int bonus = 0)
	{
		spell = s;
		before = was;
		rangeBonus = s.RangeBoostable ? bonus : 0;
		Changed();
	}

	static readonly Color Cell = new("2a2430"), Reach = new("4a4054"), NicheDark = new("17121c"), Glow = new("2c2533"),
		Glow2 = new("3a3142");

	public override void _Draw()
	{
		if (spell is not { } s)
			return;
		var w = PlateSize.X;
		var h = Height;
		var tight = Short;
		// the slab: shadow, lip, face, rim, lit top edge, an inner bevel
		if (Shadow)
			R(0, 3, w, h, new Color(0, 0, 0, 0.45f));
		R(0, 0, w, h, Rim);
		R(1, 1, w - 2, h - 2, Panel2);
		R(1, 1, w - 2, 1, new Color(1, 1, 1, 0.08f));
		R(2, h - 3, w - 4, 1, new Color(0, 0, 0, 0.25f));

		// the emblem, big, in a lit niche across the plate (×3 on a tall plate, ×2 in the shop)
		var upgraded = before is not null;
		var niche = new Rect2(4, 4, w - 8, tight ? 42 : 58);
		Niche(niche, upgraded ? Gold : Rim2);
		var zoom = tight ? 2 : 3;
		var at = new Vector2(MathF.Round(niche.GetCenter().X - 18 * zoom / 2f), niche.Position.Y + (tight ? 2 : 1));
		Emblem(this, Art.SpellEmblem(s.Id), at, zoom);
		if (upgraded)
		{
			R(3, 3, 11, 8, Gold);
			Glyphs.Draw(this, "chevron", 5, 5, Ink);
		}
		// the reach: under the niche; lower when there is no area to show, so the face has no hole
		var row = tight ? 49 : s.IsArea ? 65 : 73;

		// cost and uses, top right
		var costChanged = upgraded && before!.Cost != s.Cost;
		Pips(w - 4, 6, s.Cost, Gold, 3);
		if (costChanged)
			Write($"{before!.Cost}›", w - 6 - s.Cost * 4, 4, Dim, align: HorizontalAlignment.Right);
		if (s.Unlimited)
			Glyphs.Draw(this, "inf", w - 11, 13, Text);
		else if (s.Uses > 1)
			Pips(w - 4, 13, s.Uses, Text, 3);

		// Dofus-like: the range in numbers, the aiming exceptions as glyphs, then the damage pattern if any
		var x = Range(s, 4, row, tight ? 2 : 3);
		if (s.Pattern is Pattern.Line or Pattern.Diagonal)
		{
			Aim(s, x + 3, row);
			x += 20;
		}
		if (s.RangeMax > 1 && !s.LineOfSight)
		{
			Glyphs.Draw(this, "lob", x + 3, row + 5, Text);
			x += 10;
		}
		// what it must aim at, when that is a rule of its own: only the prey
		if (AimGlyph(s) is { } aim)
			Keywords.Chip(this, aim, x + 3, row + 4);
		if (s.IsArea && tight)
			AreaPattern(s, w - 28, row, 4, 5);
		else if (s.IsArea)
			AreaPattern(s, MathF.Round(w / 2 - 12), 80, 4, 5);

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
		// effects and figures as keyword pictograms (mots'), twice the size when the row has room
		var scale = Effects(s, x, h, 2, false) + FiguresWidth(s, 2) + 4 <= w - 4 ? 2 : 1;
		Effects(s, x, h, scale, true);
		var fx = w - 4 - FiguresWidth(s, scale);
		foreach (var name in Figures(s))
			fx += Keywords.Chip(this, name, fx, Top(h, scale), scale: scale) + 2;

		// archetypes: the plate's own frame is the enamel (the owner's pick), half and half for two
		Archetypes.Enamel(this, s.Zones, new Rect2(0, 0, w, h));
	}

	/// <summary>
	/// The emblem's niche: a recessed, lamp-lit hollow, its rim lit on top and shaded below, a soft glow behind the
	/// emblem (dithered rings), so the picture sits in light rather than on a flat face.
	/// </summary>
	void Niche(Rect2 r, Color rim)
	{
		var (x, y, w, h) = (r.Position.X, r.Position.Y, r.Size.X, r.Size.Y);
		R(x, y, w, h, rim);
		R(x + 1, y + 1, w - 2, h - 2, NicheDark);
		var cx = x + w / 2f;
		var cy = y + h / 2f + 1;
		for (var py = 1; py < h - 1; py++)
		{
			for (var px = 1; px < w - 1; px++)
			{
				var dx = (x + px + 0.5f - cx) / (w * 0.5f);
				var dy = (y + py + 0.5f - cy) / (h * 0.5f);
				var d = dx * dx + dy * dy;
				var even = (px + py) % 2 == 0;
				Color? c = d < 0.28f ? (d < 0.12f && even ? Glow2 : Glow) : d < 0.5f && even ? Glow : d < 0.75f && even && py % 2 == 0 ? Glow : null;
				if (c is { } col)
					R(x + px, y + py, 1, 1, col);
			}
		}
		R(x + 1, y + 1, w - 2, 1, new Color(0, 0, 0, 0.45f));
		R(x + 1, y + h - 2, w - 2, 1, new Color(1, 1, 1, 0.07f));
	}

	/// <summary>How the spell is aimed, only when not free: arms (in line) or corners (diagonal), 17×17.</summary>
	void Aim(SpellDef s, float x, float y)
	{
		if (s.Pattern == Pattern.Line)
		{
			R(x + 7, y, 3, 5, Text);
			R(x + 7, y + 12, 3, 5, Text);
			R(x, y + 7, 5, 3, Text);
			R(x + 12, y + 7, 5, 3, Text);
			return;
		}
		foreach (var (cx, cy) in new[] { (0, 0), (14, 0), (0, 14), (14, 14) })
			R(x + cx, y + cy, 3, 3, Text);
		foreach (var (cx, cy) in new[] { (4, 4), (11, 4), (4, 11), (11, 11) })
			R(x + cx, y + cy, 2, 2, Text);
	}

	/// <summary>
	/// The damage pattern alone (the owner's call, Dofus-like): the cells one cast hits, gold dither, on a 5×5 grid.
	/// Cross on the target; circle around the hero (marked) when cast on self; a line of 3 away from the hero.
	/// </summary>
	void AreaPattern(SpellDef s, float x0, float y0, int cell, int pitch)
	{
		var rows = AreaRows(s);
		for (var y = 0; y < 5; y++)
		{
			for (var x = 0; x < 5; x++)
			{
				var ch = rows[y][x];
				var px = x0 + x * pitch;
				var py = y0 + y * pitch;
				R(px, py, cell, cell, ch == '0' ? Cell : Reach);
				if (ch == '1')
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
				if (ch == 'h')
					R(px + 2, py + 2, 3, 3, Text);
			}
		}
	}

	/// <summary>The range: "2-5", or a glyph for contact and self; before › after in gold for an upgrade or a bonus.</summary>
	float Range(SpellDef s, float x, float y, int scale)
	{
		// contact and self at the size of the numbers they stand for
		if (s.OnSelf)
		{
			Glyphs.Draw(this, "self", x, y, Gold, scale);
			return x + 5 * scale + 1;
		}
		if (s.RangeMax <= 1)
		{
			Glyphs.Draw(this, "contact", x, y + 2 + scale, Text, scale);
			return x + 7 * scale + 1;
		}
		string Span(int lo, int hi) => lo == hi ? $"{hi}" : $"{lo}-{hi}";
		var now = Span(s.RangeMin, s.RangeMax + rangeBonus);
		if (before is { } b && (b.RangeMin != s.RangeMin || b.RangeMax != s.RangeMax))
		{
			x += Write(Span(b.RangeMin, b.RangeMax) + "›", x, y + 2, Dim);
			return x + Write(now, x, y + 2, Gold);
		}
		return x + Write(now, x, y - 3, rangeBonus > 0 ? Gold : Text, size: 20);
	}

	static readonly string[] LineRows = ["00100", "00100", "00100", "00h00", "00000"];

	static string[] AreaRows(SpellDef s) => s.Area switch
	{
		Area.Cross => ["00000", "00100", "01110", "00100", "00000"],
		Area.Circle when s.OnSelf => ["00000", "01110", "01h10", "01110", "00000"],
		Area.Circle => ["00000", "01110", "01110", "01110", "00000"],
		Area.Line => LineRows,
		var a => Missed($"area {a}", LineRows),
	};

	static IEnumerable<string> Figures(SpellDef s) => s.Figures.Select(f => f switch
	{
		Core.Fights.Figure.Dos => "dos",
		Core.Fights.Figure.Collision => "collision",
		Core.Fights.Figure.Explosion => "explosion",
		Core.Fights.Figure.Fall => "chute",
		var other => Missed($"figure {other}", "explosion"),
	});

	/// <summary>Lays out <paramref name="s"/>'s plate without drawing it (<see cref="Plate.Survey"/>).</summary>
	public void Measure(SpellDef s)
	{
		Effects(s, 0, 60, 1, false);
		_ = AimGlyph(s);
		_ = FiguresWidth(s, 1);
		if (s.IsArea)
			_ = AreaRows(s);
	}

	/// <summary>The keyword of what the spell must aim at, when it is not the plain unit, cell or free cell.</summary>
	static string? AimGlyph(SpellDef s) => s.Aim switch
	{
		Core.Content.Aim.Unit or Core.Content.Aim.Cell or Core.Content.Aim.Empty => null,
		// a burst's rock is in its effect already (rocher › explosion)
		Core.Content.Aim.Rock => null,
		Core.Content.Aim.Prey => "proie",
		var a => Missed<string?>($"aim {a}", null),
	};

	float FiguresWidth(SpellDef s, int scale) => Figures(s).Sum(f => Keywords.GlyphSize(f, scale).X + 2);

	/// <summary>The top of a pictogram centred on the bottom row.</summary>
	static float Top(float h, int scale) => MathF.Round(h - 11 - 3.5f * scale);

	/// <summary>
	/// Effects as keyword pictogram and number: push, pull, turn, teleport, swap, bomb, rock; Saignée's trade. Returns
	/// where they end; draws only when <paramref name="draw"/>.
	/// </summary>
	float Effects(SpellDef s, float x, float h, int scale, bool draw)
	{
		var top = Top(h, scale);
		float Kw(string id, float at) => draw ? Keywords.Chip(this, id, at, top, scale: scale) : Keywords.GlyphSize(id, scale).X;
		float Number(int n, float at) => at + Write($"{n}", at, h - 16, Text, draw: draw);
		switch (s.Effect)
		{
			case SpellEffect.Push:
				x = Number(s.Amount, x + Kw("poussee", x) + 1) + 3;
				break;
			case SpellEffect.Pull:
				x = Number(s.Amount, x + Kw("attraction", x) + 1) + 3;
				break;
			case SpellEffect.Teleport or SpellEffect.Swap or SpellEffect.PlaceBomb or SpellEffect.PlaceRock:
				var id = s.Effect switch
				{
					SpellEffect.Teleport => "teleport",
					SpellEffect.Swap => "echange",
					SpellEffect.PlaceBomb => "meche",
					_ => "rocher",
				};
				x += Kw(id, x) + 3;
				break;
			case SpellEffect.Detonate:
				// your bombs, all at once: the fuse › the explosion
				x += Kw("meche", x) + 1;
				x += Write("›", x, h - 16, Dim, draw: draw);
				x += Kw("explosion", x) + 3;
				break;
			case SpellEffect.Burst:
				// the aimed rock bursts
				x += Kw("rocher", x) + 1;
				x += Write("›", x, h - 16, Dim, draw: draw);
				x += Kw("explosion", x) + 3;
				break;
			case SpellEffect.Drain:
				// heals per enemy struck
				x += Write($"+{s.Amount}", x, h - 16, Heal, draw: draw);
				if (draw)
					Glyphs.Draw(this, "heart", x + 1, h - 14, Heal);
				x += 9;
				break;
			case SpellEffect.Rage:
				// pay HP, the turn's Mult rises
				x += Write($"-{s.Amount}", x, h - 16, Red, draw: draw);
				if (draw)
					Glyphs.Draw(this, "heart", x + 1, h - 14, Red);
				x += 9;
				x += Write("›", x, h - 16, Dim, draw: draw);
				x += Write($"+{s.Mult}", x, h - 16, Gold, draw: draw) + 1;
				x += Kw("mult", x) + 3;
				break;
			case SpellEffect.Bleed:
				x += Write($"-{s.Amount}", x, h - 16, Red, draw: draw);
				if (draw)
					Glyphs.Draw(this, "heart", x + 1, h - 14, Red);
				x += 9;
				x += Write($"›+{Rules.BleedAp}", x, h - 16, Text, draw: draw);
				if (draw)
					Glyphs.Draw(this, "gem", x + 1, h - 15, Gold);
				x += 9;
				break;
			case SpellEffect.Rewind:
				// back to where the turn began
				if (draw)
					Glyphs.Draw(this, "back", x, top + 1, Text);
				x += Glyphs.Size("back").X + 3;
				break;
			case SpellEffect.None:
				break;
			default:
				Missed($"spell effect {s.Effect}", 0);
				break;
		}
		// what it leaves: the prey's mark, the shackle; then the bell of a delayed strike
		switch (s.Status)
		{
			case SpellStatus.None:
				break;
			case SpellStatus.Prey:
				x += Kw("proie", x) + 3;
				break;
			case SpellStatus.Slowed:
				x += Kw("entrave", x) + 3;
				break;
			default:
				Missed($"spell status {s.Status}", 0);
				break;
		}
		if (s.Delay)
			x += Kw("differe", x) + 3;
		if (s.Turns)
			x += Kw("tourner", x) + 3;
		return x;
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

}
