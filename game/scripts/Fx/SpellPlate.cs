using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A spell's plate, the same everywhere (the bar's hover, a loot card, the shop, the replace prompt), in the order of
/// docs/design/graphic-grammar.md, "Reading at a glance". At a glance, no words: the slate face (a spell), its emblem in
/// a niche, the AP cost as gold gems top left, the Base big in its teal box. Then: uses (∞, or pips); the range as
/// numbers, or the self glyph; arms or corners when cast in line or diagonal; an arc when it needs no line of sight;
/// the damage pattern at the right if it has an area; the effects and figures as keyword pictograms. Its frame is its
/// archetypes' enamel. An upgrade is another drawing: a gold bookmark, the held spell's emblem, and only what changes,
/// before › after. The shop's plates are shorter.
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

	static readonly Color Cell = new("1c2033"), Reach = new("3a4466"), Glow = new("414c73");

	public override void _Draw()
	{
		if (spell is not { } s)
			return;
		var w = PlateSize.X;
		var h = Height;
		var tight = Short;
		// an upgrade: its own silhouette, pointed at the top
		if (before is { } was)
		{
			Upgrade(s, was, w, h);
			return;
		}
		// the sheet, flat: a hard shadow, the rim, the spell's night face
		if (Shadow)
			R(0, 3, w, h, new Color(0, 0, 0, 0.45f));
		R(0, 0, w, h, Rim);
		R(1, 1, w - 2, h - 2, SpellFace);

		// the emblem, big, in a niche across the plate (×3 on a tall plate, ×2 in the shop)
		var niche = new Rect2(4, 4, w - 8, tight ? 42 : 58);
		Niche(niche, Reach);
		var zoom = tight ? 2 : 3;
		var at = new Vector2(MathF.Round(niche.GetCenter().X - 18 * zoom / 2f), niche.Position.Y + (tight ? 2 : 1));
		Emblem(this, Art.SpellEmblem(s.Id), at, zoom);
		// the reach, under the niche
		var row = tight ? 49 : 68;

		// the uses, top right: ∞, or pips
		if (s.Unlimited)
			Glyphs.Draw(this, "inf", w - 13, 6, Text);
		else if (s.Uses > 1)
			Pips(w - 6, 6, s.Uses, Text, 3);

		// Dofus-like: the range in numbers, the aiming exceptions as glyphs, then the damage pattern if any, at the right;
		// the range smaller only when all of it would not fit
		var room = s.IsArea ? w - 6 - AreaSize : w - 4;
		var size = ReachRow(s, 4, row, 20, false) <= room ? 20 : 10;
		ReachRow(s, 4, row, size, true);
		if (s.IsArea)
			AreaPattern(s, w - 4 - AreaSize, row + 1, 3, 4);

		// the payoff, bottom row: the Base, the one big number of the face, in its teal box
		var x = 4f;
		if (s.Base > 0)
			x += BaseBox(s.Base.ToString(), x, h - 26, Teal) + 3;
		// effects and figures as keyword pictograms (mots'), twice the size when the row has room; centred on the Base
		var row2 = h - 4;
		var scale = Effects(s, x, row2, 2, false) + FiguresWidth(s, 2) + 4 <= w - 4 ? 2 : 1;
		Effects(s, x, row2, scale, true);
		var fx = w - 4 - FiguresWidth(s, scale);
		foreach (var name in Figures(s))
			fx += Keywords.Chip(this, name, fx, Top(row2, scale), scale: scale) + 2;

		// archetypes: the plate's own frame is the enamel (the owner's pick), half and half for two
		Archetypes.Enamel(this, s.Zones, new Rect2(0, 0, w, h));
		// its rarity: a fillet inside the frame, its seal astride the foot; the cost,
		// top left where every card game puts it: a gold gem and its number, over the niche's corner
		var tier = TierOf(s.Rarity);
		Tactile.Fillet(this, new Rect2(2, 2, w - 4, h - 4), tier);
		Tactile.Corners(this, new Rect2(0, 0, w, h), tier);
		Tactile.Seal(this, w / 2, h, tier);
		Cost(s.Cost);
	}

	/// <summary>The cost, top left over the niche's corner: a gold gem with its number.</summary>
	void Cost(int n)
	{
		// one gold gem, the HUD's AP, big enough to hold its number
		Token.Draw(this, Token.Shape.Gem, new Rect2(1, 1, 21, 21), Gold, shadow: 0.6f);
		var label = n.ToString();
		var tw = Write(label, 0, 0, Ink, draw: false);
		Write(label, MathF.Round(11.5f - tw / 2), 7, Ink, shadow: false);
	}

	/// <summary>The Base in its box (20 px, teal fill), top-left at (x, y), the rim in <paramref name="rim"/>; returns its width.</summary>
	float BaseBox(string label, float x, float y, Color rim, Color? ink = null)
	{
		var tw = Write(label, 0, 0, Text, 20, draw: false);
		R(x, y, tw + 7, 22, rim);
		R(x + 1, y + 1, tw + 5, 20, TealFill);
		Write(label, x + 4, y + 1, ink ?? Text, 20);
		return tw + 7;
	}

	/// <summary>
	/// An upgrade: not a new spell, so not its sheet. The spell family's face on a sheet pointed at the top, a gold
	/// chevron in the point (pixel's silhouette); the held spell's emblem (×2) so you know which; then only what changes,
	/// big: its property, before › after in gold.
	/// </summary>
	void Upgrade(SpellDef s, SpellDef b, float w, float h)
	{
		const float peak = 9;
		Vector2[] Shape(float i) => [new(i, peak + i), new(w / 2, i), new(w - i, peak + i), new(w - i, h - i), new(i, h - i)];
		if (Shadow)
			DrawColoredPolygon(Shape(0).Select(p => p + new Vector2(0, 3)).ToArray(), new Color(0, 0, 0, 0.45f));
		DrawColoredPolygon(Shape(0), Rim);
		if (s.Zones.Count > 0)
		{
			// the enamel, half and half for two archetypes
			DrawColoredPolygon(Shape(0), Archetypes.Colour(s.Zones[^1]));
			var half = new[] { new Vector2(-1, -1), new Vector2(MathF.Round(w / 2), -1), new Vector2(MathF.Round(w / 2), h + 1), new Vector2(-1, h + 1) };
			foreach (var left in Geometry2D.IntersectPolygons(Shape(0), half))
				DrawColoredPolygon(left, Archetypes.Colour(s.Zones[0]));
		}
		DrawColoredPolygon(Shape(2), SpellFace);
		var gs = Glyphs.Size("upgrade");
		Glyphs.Draw(this, "upgrade", MathF.Round(w / 2 - gs.X / 2), 4, Gold);

		var niche = new Rect2(4, 13, w - 8, 38);
		Niche(niche, Gold);
		Emblem(this, Art.SpellEmblem(s.Id), new Vector2(MathF.Round(niche.GetCenter().X - 18), niche.Position.Y + 1), 2);

		// what changes, centred in what the emblem leaves
		var y = MathF.Round(niche.End.Y + (h - niche.End.Y - 22) / 2) - 1;
		var width = Change(s, b, 0, y, false);
		Change(s, b, MathF.Round((w - width) / 2), y, true);
	}

	/// <summary>The changed property, before › after, 20 px; returns its width, draws only when <paramref name="draw"/>.</summary>
	float Change(SpellDef s, SpellDef b, float x, float y, bool draw)
	{
		var start = x;
		float Arrow(float at) => at + Write("›", at + 2, y + 6, Dim, draw: draw) + 4;
		float Big(string t, float at, Color c) => at + Write(t, at, y + 1, c, 20, draw);
		if (b.Base != s.Base)
		{
			if (!draw)
				return BaseWidth(b.Base) + BaseWidth(s.Base) + 14;
			x += BaseBox(b.Base.ToString(), x, y, Rim2, Dim);
			x = Arrow(x);
			x += BaseBox(s.Base.ToString(), x, y, Gold, Gold);
			return x - start;
		}
		// an icon of the property, ×2, then before › after; the uses as "×N"
		if (b.Uses != s.Uses)
		{
			x = Big($"×{b.Uses}", x, Dim);
			x = Arrow(x);
			return Big($"×{s.Uses}", x, Gold) - start;
		}
		var (icon, was, now) = b.Cost != s.Cost ? ("gem", b.Cost, s.Cost)
			: b.RangeMax != s.RangeMax ? ("range", b.RangeMax, s.RangeMax)
			: (EffectKeyword(s), b.Amount, s.Amount);
		var keyword = Core.Content.KeywordText.IsKeyword(icon);
		var size = keyword ? Keywords.GlyphSize(icon, 2) : Glyphs.Size(icon, 2);
		if (draw)
		{
			var top = MathF.Round(y + 11 - size.Y / 2);
			if (keyword)
				Keywords.Chip(this, icon, x, top, scale: 2);
			else
				Glyphs.Draw(this, icon, x, top, icon == "gem" ? Gold : icon == "heart" ? Red : Text, 2);
		}
		x += size.X + 3;
		x = Big(was.ToString(), x, Dim);
		x = Arrow(x);
		x = Big(now.ToString(), x, Gold);
		return x - start;
	}

	float BaseWidth(int n) => Write(n.ToString(), 0, 0, Text, 20, draw: false) + 7;

	/// <summary>The pictogram of an effect whose amount an upgrade raises: its keyword (push, pull), or a glyph.</summary>
	static string EffectKeyword(SpellDef s) => s.Effect switch
	{
		SpellEffect.Push => "poussee",
		SpellEffect.Pull => "attraction",
		SpellEffect.Drain or SpellEffect.Bleed or SpellEffect.Rage => "heart",
		_ => "arrow",
	};

	/// <summary>
	/// The emblem's niche, flat: a dark hollow in its rim, one flat disc of glow behind the emblem (no falloff), so the
	/// picture stands on a field of its own.
	/// </summary>
	void Niche(Rect2 r, Color rim)
	{
		var (x, y, w, h) = (r.Position.X, r.Position.Y, r.Size.X, r.Size.Y);
		R(x, y, w, h, rim);
		R(x + 1, y + 1, w - 2, h - 2, Reach);
		var cx = x + w / 2f;
		var cy = y + h / 2f + 1;
		for (var py = 1; py < h - 1; py++)
		{
			for (var px = 1; px < w - 1; px++)
			{
				var dx = (x + px + 0.5f - cx) / (w * 0.5f);
				var dy = (y + py + 0.5f - cy) / (h * 0.5f);
				if (dx * dx + dy * dy < 0.5f)
					R(x + px, y + py, 1, 1, Glow);
			}
		}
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

	/// <summary>The damage pattern's width: 5 cells of 3 pixels, a pixel apart.</summary>
	const int AreaSize = 19;

	/// <summary>
	/// The reach from (x, y): the range, then how it is aimed when not free (arms, corners), no line of sight needed,
	/// only the prey. Returns where it ends; draws only when <paramref name="draw"/>.
	/// </summary>
	float ReachRow(SpellDef s, float x, float y, int size, bool draw)
	{
		x = Range(s, x, y, size, draw);
		if (s.Pattern is Pattern.Line or Pattern.Diagonal)
		{
			if (draw)
				Aim(s, x + 3, y);
			x += 20;
		}
		if (s.RangeMax > 1 && !s.LineOfSight)
		{
			// the arc at the range's size: at scale 1 beside a big number it read as a speck
			var scale = size == 20 ? 2 : 1;
			if (draw)
				Glyphs.Draw(this, "lob", x + 3, size == 20 ? y : y + 5, Text, scale);
			x += 3 + Glyphs.Size("lob", scale).X;
		}
		// what it must aim at, when that is a rule of its own: only the prey
		if (AimGlyph(s) is { } aim)
			x += 3 + (draw ? Keywords.Chip(this, aim, x + 3, y + 4) : Keywords.GlyphSize(aim).X);
		return x;
	}

	/// <summary>The range: "2-5", contact "1", or the self glyph; in gold with the build's bonus.</summary>
	float Range(SpellDef s, float x, float y, int size, bool draw)
	{
		if (s.OnSelf)
		{
			var scale = size == 20 ? 2 : 1;
			if (draw)
				Glyphs.Draw(this, "self", x, y + (size == 20 ? 0 : 3), Gold, scale);
			return x + Glyphs.Size("self", scale).X + 1;
		}
		string Span(int lo, int hi) => lo == hi ? $"{hi}" : $"{lo}-{hi}";
		var now = s.RangeMax <= 1 ? "1" : Span(s.RangeMin, s.RangeMax + rangeBonus);
		var top = size == 20 ? y - 3 : y + 2;
		return x + Write(now, x, top, rangeBonus > 0 ? Gold : Text, size, draw);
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
