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
	float Foot => Height - (Wide ? 64 : 54);
	internal override Vector2 PictureBand => before is null ? new(Wide ? 26 : 18, Foot) : new(12, Height - 56);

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
		var metal = tier == Tactile.Tier.Common ? new Color("b76a65") : Tactile.TierColour(tier);
		var cut = Wide ? 6 : 4;
		if (Shadow)
			Plaque(0, 3, Width, Height, cut, new Color(0, 0, 0, 0.45f));
		// Dark cut below the face, then a continuous metal lip. A second fine line is reserved for gold.
		var depth = Wide ? 2 : 1;
		Plaque(0, 0, Width, Height, cut, metal.Darkened(0.52f));
		Plaque(0, 0, Width, Height - depth, cut, metal);
		var edge = Wide || tier != Tactile.Tier.Common ? 2 : 1;
		Plaque(edge, edge, Width - edge * 2, Height - depth - edge * 2, cut - 1, SpellFace);
		if (tier >= Tactile.Tier.Rare)
		{
			Plaque(3, 3, Width - 6, Height - depth - 6, cut - 2, metal);
			Plaque(4, 4, Width - 8, Height - depth - 8, cut - 3, SpellFace);
		}

		var foot = Foot;
		var top = Wide ? 26 : 5;
		PrintIn(new Rect2(5, top, Width - 10, foot - top - 1));
		var enamel = s.Zones.Count > 0 ? Archetypes.Colour(s.Zones[0]) : Rim;
		Plaque(4, foot, Width - 8, Height - depth - foot - 4, cut - 3, SpellFace.Lerp(enamel, 0.08f));
		R(7, foot, Width - 14, 1, Rim);
		// Archetype enamel stays on the separator so the perimeter can read as rarity.
		for (var i = 0; i < s.Zones.Count; i++)
			R(7 + i * 10, foot, 9, 1, Archetypes.Colour(s.Zones[i]));

		var (action, extra) = Summary(s);
		if (Wide)
		{
			SpellHeading(s);
			// A pack keeps all three lines by shrinking the diagram, never the description.
			int step = Width < 120 ? 6 : 10;
			var diagram = Width - 6 - step * 3;
			var room = diagram - 12;
			if (s.Base > 0)
			{
				var digits = s.Base.ToString();
				var number = Heading.GetStringSize(digits, fontSize: 21).X;
				Letter(digits, 9, foot + 14, number + 1, 21, Teal);
				Letter("Base", 13 + number, foot + 16, room - number - 4, 12, Text, face: Hud.Detail);
			}
			else
				Letter(action, 9, foot + 15, room, 13, Teal);
			Letter(s.Base > 0 ? action : extra, 9, foot + 31, room, 12, Text, face: Hud.Detail);
			Letter($"Portée {CardText.Range(s)}", 9, foot + 46, room, 11, Dim, face: Hud.Detail);
			Diagram(s, diagram, foot + 30 - step * 1.5f, step);
		}
		else
		{
			Plaque(4, 4, 24, 13, 3, Gold);
			Letter($"{s.Cost} PA", 4, 10, 24, 9, Ink, true);
			Letter(s.Name, 5, foot + 7, Width - 10, 11, Text, true);
			Letter(s.Base > 0 ? $"{s.Base} Base" : action, 5, foot + 19, Width - 10, 11, Teal, true);
			Letter(s.Base > 0 ? action : extra, 5, foot + 30, Width - 10, 10, Text, true, Hud.Detail);
			Letter($"Portée {CardText.Range(s)}", 5, foot + 41, Width - 10, 10, Dim, true, Hud.Detail);
		}
		Tactile.Seal(this, Width / 2, Height, tier);
	}

	// In the pack leave a wider title column. Break long names between words above the print.
	void SpellHeading(SpellDef s)
	{
		var narrow = Width < 120;
		var costWidth = narrow ? 24 : 30;
		Plaque(8, 8, costWidth, 15, 3, Gold);
		Letter($"{s.Cost} PA", 8, 15, costWidth, narrow ? 9 : 10, Ink, true);
		var x = 12 + costWidth;
		var room = Width - x - 7;
		var split = s.Name.LastIndexOf(' ');
		if (split > 0 && Heading.GetStringSize(s.Name, fontSize: 12).X > room)
		{
			Letter(s.Name[..split], x, 10, room, 11, Text);
			Letter(s.Name[(split + 1)..], x, 21, room, 11, Text);
			return;
		}
		Letter(s.Name, x, 15, room, narrow ? 14 : 16, Text);
	}

	// All illustrations are landscape prints. Never flatten them to fit a short forge or stretch a replacement.
	void PrintIn(Rect2 box)
	{
		if (print is null)
			return;
		var source = print.GetSize();
		var size = (source * MathF.Min(box.Size.X / source.X, box.Size.Y / source.Y)).Round();
		DrawTextureRect(print, new Rect2((box.GetCenter() - size / 2).Round(), size), false);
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
				Plaque(x + col * step, y + row * step, step - 1, step - 1, 1, active ? Gold : new Color("48465e"));
			}
		}
	}

	/// <summary>An upgrade keeps the held spell's print, the changed property and a single gold result.</summary>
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

		var niche = new Rect2(5, 12, w - 10, h - 68);
		PrintIn(niche);
		R(6, niche.End.Y, w - 12, 1, Rim);
		Caption(s.Name, niche.End.Y + 7, Text, title: true);
		var (stat, was, now) = b.Base != s.Base ? ("Base", b.Base, s.Base)
			: b.Cost != s.Cost ? ("Coût en PA", b.Cost, s.Cost)
			: b.RangeMax != s.RangeMax ? ("Portée", b.RangeMax, s.RangeMax)
			: b.Uses != s.Uses ? ("Lancers / tour", b.Uses, s.Uses)
			: (s.Effect == SpellEffect.Drain ? "Soin" : "Déplacement", b.Amount, s.Amount);
		Caption(stat, niche.End.Y + 20, Text);

		// Keep the arrow in one column, even when a value gains a digit.
		var mid = w / 2;
		var y = h - 17;
		var prefix = b.Uses != s.Uses ? "×" : "";
		Letter($"{prefix}{was}", mid - 37, y, 29, 16, Dim, true);
		Letter($"{prefix}{now}", mid + 7, y, 30, 21, Gold, true);
		DrawColoredPolygon([new(mid - 4, y - 5), new(mid - 1, y - 5), new(mid + 4, y),
			new(mid - 1, y + 5), new(mid - 4, y + 5), new(mid + 1, y)], Text);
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
			SpellEffect.None when s.Status == SpellStatus.Prey && Rules.PreyMult > 0 => (status, $"+{Rules.PreyMult} Mult / coup"),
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
