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
	Texture2D? print;

	static string PathFor(string id) => $"res://art/prints/{id}.png";

	/// <summary>
	/// Shows <paramref name="s"/>. <paramref name="was"/>: the spell before an upgrade, whose changes show in gold.
	/// <paramref name="bonus"/>: the build's range bonus, applied once, as is the push bonus.
	/// </summary>
	public void Setup(SpellDef s, SpellDef? was = null, int bonus = 0, int push = 0)
	{
		print = GD.Load<Texture2D>(PathFor(s.Id));
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		spell = CardText.Effective(s, bonus, push);
		before = was is null ? null : CardText.Effective(was, bonus, push);
		Changed();
	}

	public override void _Draw()
	{
		if (spell is not { } s || print is null)
			return;
		if (before is { } was)
		{
			Upgrade(s, was, Width, Height);
			return;
		}

		var tier = TierOf(s.Rarity);
		var metal = tier == Tactile.Tier.Common ? Rim2 : Tactile.TierColour(tier);
		var cut = Wide ? 6 : 4;
		if (Shadow)
			Plaque(0, 3, Width, Height, cut, new Color(0, 0, 0, 0.45f));
		Plaque(0, 0, Width, Height, cut, metal);
		var edge = tier == Tactile.Tier.Common ? 1 : 2;
		Plaque(edge, edge, Width - edge * 2, Height - edge * 2, cut - 1, SpellFace);
		if (tier >= Tactile.Tier.Rare)
		{
			Plaque(3, 3, Width - 6, Height - 6, 4, metal);
			Plaque(4, 4, Width - 8, Height - 8, 3, SpellFace);
		}

		var foot = Height - (Wide ? 62 : 54);
		var top = Wide ? 27 : 5;
		DrawTextureRect(print, new Rect2(5, top, Width - 10, foot - top - 1), false);
		R(7, foot, Width - 14, 1, Rim);
		// Archetype enamel stays on the separator so the perimeter can read as rarity.
		for (var i = 0; i < s.Zones.Count; i++)
			R(7 + i * 10, foot, 9, 1, Archetypes.Colour(s.Zones[i]));

		var (action, extra) = Summary(s);
		if (Wide)
		{
			Plaque(8, 8, 30, 15, 3, Gold);
			Letter($"{s.Cost} PA", 8, 15, 30, 10, Ink, true);
			Letter(s.Name, 43, 15, Width - 50, 15, Text);
			// A pack keeps all three lines by shrinking the diagram, never the description.
			int step = Width < 120 ? 6 : 10;
			var diagram = Width - 6 - step * 3;
			var room = diagram - 12;
			if (s.Base > 0)
			{
				var digits = s.Base.ToString();
				var number = Heading.GetStringSize(digits, fontSize: 20).X;
				Letter(digits, 9, foot + 14, number + 1, 20, Teal);
				Letter("Base", 13 + number, foot + 16, room - number - 4, 12, Text);
			}
			else
				Letter(action, 9, foot + 15, room, 13, Teal);
			Letter(s.Base > 0 ? action : extra, 9, foot + 31, room, 11, Text);
			Letter($"Portée {CardText.Range(s)}", 9, foot + 46, room, 11, Dim);
			Diagram(s, diagram, foot + 30 - step * 1.5f, step);
		}
		else
		{
			Plaque(4, 4, 24, 13, 3, Gold);
			Letter($"{s.Cost} PA", 4, 10, 24, 9, Ink, true);
			Letter(s.Name, 5, foot + 7, Width - 10, 11, Text, true);
			Letter(s.Base > 0 ? $"{s.Base} Base" : action, 5, foot + 19, Width - 10, 11, Teal, true);
			Letter(s.Base > 0 ? action : extra, 5, foot + 30, Width - 10, 10, Text, true);
			Letter($"Portée {CardText.Range(s)}", 5, foot + 41, Width - 10, 10, Dim, true);
		}
		Tactile.Seal(this, Width / 2, Height, tier);
	}

	void Plaque(float x, float y, float w, float h, float cut, Color c)
	{
		DrawColoredPolygon([new(x + cut, y), new(x + w - cut, y), new(x + w, y + cut), new(x + w, y + h - cut),
			new(x + w - cut, y + h), new(x + cut, y + h), new(x, y + h - cut), new(x, y + cut)], c);
	}

	void Diagram(SpellDef s, float x, float y, int step)
	{
		for (var row = 0; row < 3; row++)
		{
			for (var col = 0; col < 3; col++)
			{
				var centre = row == 1 && col == 1;
				var active = s.Area switch
				{
					Area.Circle => !centre || !s.OnSelf,
					Area.Cross => row == 1 || col == 1,
					Area.Line => row == 1,
					_ => centre,
				};
				Plaque(x + col * step, y + row * step, step - 1, step - 1, 1, active ? Gold : new Color("42374f"));
			}
		}
	}

	/// <summary>The Base in its box (20 px, teal fill), top-left at (x, y), the rim in <paramref name="rim"/>; returns its width.</summary>
	float BaseBox(string label, float x, float y, Color rim, Color? ink = null)
	{
		var tw = Stat(label, 0, 0, Text, 20, draw: false);
		R(x, y, tw + 7, 22, rim);
		R(x + 1, y + 1, tw + 5, 20, TealFill);
		Stat(label, x + 4, y + 1, ink ?? Text, 20);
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

		var niche = new Rect2(5, 14, w - 10, h - 74);
		DrawTextureRect(print, niche, false);
		R(6, niche.End.Y, w - 12, 1, Rim);
		Caption(s.Name, niche.End.Y + 9, Text, title: true);
		var stat = b.Base != s.Base ? "Base" : b.Cost != s.Cost ? "Coût en PA"
			: b.RangeMax != s.RangeMax ? "Portée" : b.Uses != s.Uses ? "Lancers / tour"
			: s.Effect == SpellEffect.Drain ? "Soin" : "Déplacement";
		Caption(stat, niche.End.Y + 24, Gold);
		var y = h - 29;
		var width = Change(s, b, 0, y, false);
		Change(s, b, MathF.Round((w - width) / 2), y, true);
	}

	/// <summary>The changed property, before › after, 20 px; returns its width, draws only when <paramref name="draw"/>.</summary>
	float Change(SpellDef s, SpellDef b, float x, float y, bool draw)
	{
		var start = x;
		float Arrow(float at) => at + Stat("›", at + 2, y + 6, Dim, draw: draw) + 4;
		float Big(string t, float at, Color c) => at + Stat(t, at, y + 1, c, 20, draw);
		if (b.Base != s.Base)
		{
			if (!draw)
				return BaseWidth(b.Base) + BaseWidth(s.Base) + Arrow(0);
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

	float Stat(string value, float x, float y, Color colour, int size = 10, bool draw = true)
	{
		if (draw)
			Ui.Write(this, value, x, y + size / 2f, size, colour, align: HorizontalAlignment.Left);
		return Heading.GetStringSize(value, fontSize: size).X;
	}

	float BaseWidth(int n) => Stat(n.ToString(), 0, 0, Text, 20, draw: false) + 7;

	/// <summary>The pictogram of an effect whose amount an upgrade raises: its keyword (push, pull), or a glyph.</summary>
	static string EffectKeyword(SpellDef s) => s.Effect switch
	{
		SpellEffect.Push => "poussee",
		SpellEffect.Pull => "attraction",
		SpellEffect.Drain or SpellEffect.Bleed or SpellEffect.Rage => "heart",
		_ => "arrow",
	};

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
		var (action, extra) = Summary(s);
		// Smallest widths in the pack and the shop, at the smallest allowed type.
		foreach (var line in new[] { action, extra, $"Portée {CardText.Range(s)}" })
			if (Heading.GetStringSize(line, fontSize: 8).X > 72)
				Missed($"label too wide on {s.Id}: {line}", false);
		if (!ResourceLoader.Exists(PathFor(s.Id)))
			Missed($"print {s.Id}", false);
		if (!Enum.IsDefined(s.Aim))
			Missed($"aim {s.Aim}", "");
		foreach (var figure in s.Figures)
			if (!Enum.IsDefined(figure))
				Missed($"figure {figure}", "");
	}
}
