using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A named spell with its AP cost, numeric range, Base and action. The tooltip carries the full casting
/// conditions. An upgrade shows the held spell and what changes. The shop's plates are shorter.
/// </summary>
[GlobalClass]
public sealed partial class SpellPlate : Plate
{
	SpellDef? spell, before;

	/// <summary>
	/// Shows <paramref name="s"/>. <paramref name="was"/>: the spell before an upgrade, whose changes show in gold.
	/// <paramref name="bonus"/>: the build's range bonus, applied once, as is the push bonus.
	/// </summary>
	public void Setup(SpellDef s, SpellDef? was = null, int bonus = 0, int push = 0)
	{
		spell = CardText.Effective(s, bonus, push);
		before = was is null ? null : CardText.Effective(was, bonus, push);
		Changed();
	}

	static readonly Color Reach = new("3a4466"), Glow = new("414c73");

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
		var first = niche.End.Y + (tight ? 7 : 9);
		Caption(s.Name, first, Text, title: true);
		Caption($"Portée {CardText.Range(s)}", first + 12, new Color("accef8"));
		var (action, extra) = Summary(s);
		var second = first + (tight ? 24 : 27);
		if (s.Base > 0)
			Caption($"{s.Base} Base", second, Teal, title: true);
		else
			Caption(action, second, Text);
		Caption(s.Base > 0 ? action : extra, second + 11, Text);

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

		var zoom = Short ? 1 : 2;
		var niche = new Rect2(4, 13, w - 8, Short ? 26 : 38);
		Niche(niche, Gold);
		Emblem(this, Art.SpellEmblem(s.Id), niche.GetCenter() - Vector2.One * 9 * zoom, zoom);

		Caption(s.Name, niche.End.Y + 8, Text, title: true);
		var stat = b.Base != s.Base ? "Base" : b.Cost != s.Cost ? "Coût en PA"
			: b.RangeMax != s.RangeMax ? "Portée" : b.Uses != s.Uses ? "Lancers / tour"
			: s.Effect == SpellEffect.Drain ? "Soin" : "Déplacement";
		Caption(stat, niche.End.Y + 21, Gold);
		var y = h - 29;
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

	/// <summary>Short labels for comparing offers. Keep the action whole in the tooltip.</summary>
	(string Action, string Extra) Summary(SpellDef s)
	{
		var n = s.Amount;
		var area = s.Area switch
		{
			Area.Cell => "Une cible",
			Area.Cross => "En croix",
			Area.Line => "En ligne",
			Area.Circle => s.OnSelf ? "Autour de toi" : "En cercle",
			_ => Missed($"area {s.Area}", ""),
		};
		var status = s.Status switch
		{
			SpellStatus.Prey => "Marque la proie",
			SpellStatus.Slowed => "Immobilise",
			SpellStatus.None => "",
			_ => Missed($"spell status {s.Status}", ""),
		};
		return s.Effect switch
		{
			SpellEffect.Push when s.Turns => ($"Pousse {n} + tourne", ""),
			SpellEffect.Push => ($"Repousse de {n}", ""),
			SpellEffect.Pull when s.Status == SpellStatus.Prey => ($"Attire {n} + proie", ""),
			SpellEffect.Pull => ("Attire la cible", n == 1 ? "1 case max." : $"{n} cases max."),
			SpellEffect.Teleport => ("Téléportation", "Case libre"),
			SpellEffect.Swap => ("Échange", "de places"),
			SpellEffect.PlaceBomb => ("Pose une bombe", "à mèche"),
			SpellEffect.PlaceRock => ("Pose un rocher", ""),
			SpellEffect.Detonate => ("Fait exploser", "tes bombes"),
			SpellEffect.Burst => ("Explosion", s.Aim == Core.Content.Aim.Rock ? "sur un rocher" : "sur case vide"),
			SpellEffect.Drain => ($"+{n} PV / ennemi", ""),
			SpellEffect.Rage => ($"-{n} PV", $"+{s.Mult} Mult"),
			SpellEffect.Bleed => ($"-{n} PV", $"+{Rules.BleedAp} PA"),
			SpellEffect.Rewind => ("Retour au", "point de départ"),
			SpellEffect.None when s.Delay => ("Tour suivant", ""),
			SpellEffect.None when s.Turns => ("Retourne", "la cible"),
			SpellEffect.None when status != "" => (status, ""),
			SpellEffect.None when s.Aim == Core.Content.Aim.Prey => ("Sur la proie", ""),
			SpellEffect.None => (area, ""),
			_ => Missed($"spell effect {s.Effect}", ("", "")),
		};
	}

	/// <summary>Check the vocabulary even for a spell never drawn in a smoke run.</summary>
	public void Measure(SpellDef s)
	{
		_ = Summary(s);
		if (!Enum.IsDefined(s.Aim))
			Missed($"aim {s.Aim}", "");
		foreach (var figure in s.Figures)
			if (!Enum.IsDefined(figure))
				Missed($"figure {figure}", "");
	}
}
