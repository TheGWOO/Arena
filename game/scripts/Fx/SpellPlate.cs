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
	float Header => Wide ? 30 : 23;
	bool doubleAction;
	float Foot => Height - (Wide ? 75 : doubleAction ? 57 : 52);
	internal override Vector2 PictureBand => before is null ? new(Header, Foot) : new(19, Height - 44);

	static readonly Color Bronze = new("aa7263"), Paper = new("201929"), Rule = new("554152"), Loss = new("ff8174");

	/// <summary>
	/// Shows <paramref name="s"/>. <paramref name="was"/>: the spell before an upgrade, whose changes show in gold.
	/// <paramref name="bonus"/>: the build's range bonus, applied once, as is the push bonus.
	/// </summary>
	public void Setup(SpellDef s, SpellDef? was = null, int bonus = 0, int push = 0)
	{
		print = Prints.Get(s.Id);
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		spell = CardText.Effective(s, bonus, push);
		doubleAction = spell.Base > 0 && Summary(spell).Extra.Length != 0;
		before = was is null ? null : CardText.Effective(was, bonus, push);
		Changed();
	}

	public override void _Draw()
	{
		if (spell is not { } s || print is null)
			return;
		if (before is { } was)
		{
			Upgrade(s, was);
			return;
		}

		var tier = TierOf(s.Rarity);
		var metal = tier switch
		{
			Tactile.Tier.Common => Bronze,
			Tactile.Tier.Uncommon => Tactile.TierColour(tier),
			_ => Gold,
		};
		Frame(metal, tier >= Tactile.Tier.Rare);
		SpellHeading(s);
		PrintIn(new Rect2(5, Header, Width - 10, Foot - Header - 2));
		RuleBelowPrint(s, Foot);
		Outcome(s);
		Targeting(s);
		Tactile.Seal(this, Width / 2, Height, tier);
	}

	void Frame(Color metal, bool fineLine)
	{
		if (Shadow)
			Hud.RoundBox(this, 0, 3, Width, Height, new Color(0, 0, 0, 0.45f), 4);
		Hud.RoundBox(this, 0, 0, Width, Height, metal.Darkened(.55f), 4);
		Hud.RoundBox(this, 0, 0, Width, Height - 2, metal, 4);
		Hud.RoundBox(this, 1, 1, Width - 2, Height - 4, SpellFace, 3);
		if (!fineLine)
			return;
		Hud.RoundBox(this, 2, 2, Width - 4, Height - 6, metal.Darkened(.32f), 2);
		Hud.RoundBox(this, 3, 3, Width - 6, Height - 8, SpellFace, 1);
	}

	// Keep the cost out of the picture. The smallest format stacks the digits above PA.
	void SpellHeading(SpellDef s)
	{
		var big = Width >= 120;
		int edge = Wide ? 7 : 4;
		int tab = big ? 30 : Wide ? 25 : 16;
		if (Wide)
		{
			Hud.RoundBox(this, edge, 7, tab, 16, Gold, 2);
			Letter($"{s.Cost} PA", edge, 15, tab, big ? 11 : 10, Ink, true);
		}
		else
		{
			Hud.RoundBox(this, edge, 4, tab, 18, Gold, 2);
			Letter(s.Cost.ToString(), edge, 9, tab, 11, Ink, true);
			Letter("PA", edge, 17, tab, 8, Ink, true);
		}
		var x = edge + tab + (Wide ? 5 : 2);
		var room = Width - x - edge;
		Letter(s.Name, x, Wide ? 13 : 9, room, big ? 16 : Wide ? 14 : 11, Text);
		Letter(CardText.Uses(s), x, Wide ? 25 : 18, room, Wide ? 10 : 8, Dim, face: Hud.Detail);
	}

	// The archetype inks share the hairline below the print. The rim belongs to rarity alone.
	void RuleBelowPrint(SpellDef s, float y)
	{
		R(4, y, Width - 8, Height - y - 5, Paper);
		R(5, y, Width - 10, 1, Rule);
		var x = Width / 2 - 5 * s.Zones.Count;
		for (var i = 0; i < s.Zones.Count; i++)
			R(x + i * 10, y, 9, 1, Archetypes.Colour(s.Zones[i]));
	}

	void Outcome(SpellDef s)
	{
		var (action, extra) = Summary(s);
		// Give named rules the same accent as their definitions. Ordinary verbs stay in the body ink.
		var rule = s.Status == SpellStatus.Prey || s.Aim == Core.Content.Aim.Prey ? Keywords.Colour("proie")
			: s.Turns ? Keywords.Colour("dos")
			: s.Status == SpellStatus.Slowed ? Keywords.Colour("entrave")
			: Text;
		if (s.Base > 0 && extra != "")
		{
			Damage(s.Base, Foot + (Wide ? 11 : 7));
			Letter(action, 5, Foot + (Wide ? 25 : 19), Width - 10, Wide ? 11 : 10, Text, true, Hud.Detail);
			Letter(extra, 5, Foot + (Wide ? 36 : 29), Width - 10, Wide ? 11 : 10, rule, true, Hud.Detail);
			return;
		}
		var y = Foot + (Wide ? 14 : 9);
		var trade = s.Effect is SpellEffect.Bleed or SpellEffect.Rage;
		var main = s.Effect == SpellEffect.Burst ? Keywords.Colour("explosion") : Teal;
		if (s.Base > 0)
			Damage(s.Base, y);
		else
			Letter(action, 5, y, Width - 10, Wide ? 15 : 11, main, true);
		Letter(s.Base > 0 ? action : extra, 5, y + (Wide ? 18 : 12), Width - 10,
			Wide ? 12 : 10, trade ? Loss : rule, true, Hud.Detail);
	}

	// Align the baseline of the smaller words with the large number.
	void Damage(int amount, float y)
	{
		var digits = amount.ToString();
		var unit = Wide ? "dégâts de base" : "de base";
		int size = Wide ? 21 : 15;
		int detail = Width >= 120 ? 12 : Wide ? 11 : 10;
		var number = Heading.GetStringSize(digits, fontSize: size).X;
		var label = Hud.Detail.GetStringSize(unit, fontSize: detail).X;
		if (number + label + 14 > Width)
		{
			unit = "de base";
			label = Hud.Detail.GetStringSize(unit, fontSize: detail).X;
		}
		var room = Math.Min(number, Width - label - 14);
		var x = MathF.Round((Width - room - label - 4) / 2);
		Letter(digits, x, y, room + 1, size, Teal);
		Letter(unit, x + room + 4, y + (Wide ? 2 : 1), label + 1, detail, Text, face: Hud.Detail);
	}

	// Keep the range and cast restriction together. The shape on the right is the affected area.
	string Reach(SpellDef s)
	{
		if (s.OnSelf)
			return s.Effect == SpellEffect.Detonate ? "Tes bombes" : s.IsArea ? "Autour de toi" : "Sur toi";
		var name = s.Pattern switch
		{
			Pattern.Line => Wide ? "Vise en ligne" : "En ligne",
			Pattern.Diagonal => "Diagonale",
			_ => "Portée",
		};
		return $"{name} {CardText.Range(s).Replace('-', '–')}";
	}

	void Targeting(SpellDef s)
	{
		var y = Height - (Wide ? 18 : 13);
		var x = Wide ? 10 : 6;
		var step = Wide ? 6 : 4;
		var cx = Width - x - step * 1.5f;
		R(x, y - (Wide ? 13 : 9), Width - 2 * x, 1, Rule);
		Letter(Reach(s), x, y, Width - 2 * x - 3 * step - 2, Wide ? 12 : 10, Dim, face: Hud.Detail);
		if (!s.IsArea)
		{
			var glyph = s.Effect == SpellEffect.Detonate ? "explosion" : s.OnSelf ? "self"
				: s.Aim == Core.Content.Aim.Prey ? "kw_proie" : s.Aim == Core.Content.Aim.Rock ? "kw_rocher" : "range";
			Glyphs.Draw(this, glyph, cx - 3, y - 3, Gold);
			return;
		}
		for (var row = -1; row <= 1; row++)
		{
			for (var col = -1; col <= 1; col++)
			{
				var active = s.Area switch
				{
					Area.Circle => !s.OnSelf || row != 0 || col != 0,
					Area.Cross => row == 0 || col == 0,
					Area.Line => row == 0,
					_ => false,
				};
				var half = active ? step / 2 - 1 : 0;
				R(cx + col * step - half, y + row * step - half, 2 * half + 1, 2 * half + 1, active ? Gold : Dim);
			}
		}
		var dot = Wide ? 1 : 0;
		R(cx - dot, y - dot, 2 * dot + 1, 2 * dot + 1, s.OnSelf ? Teal : Ink);
	}

	// Never stretch a wide print into a short forge or a narrow replacement.
	void PrintIn(Rect2 box)
	{
		if (print is null)
			return;
		Prints.Draw(this, print, box.Grow(Wide ? -2 : -1));
	}

	/// <summary>The forge keeps the spell's name and shows just the changed property and its values.</summary>
	void Upgrade(SpellDef s, SpellDef b)
	{
		var engraving = CardText.EngravedAction(b, s);
		Frame(engraving is null ? Bronze : Teal, false);
		var mid = Width / 2;
		Glyphs.Draw(this, "upgrade", 6, 7, Gold);
		Letter(s.Name, 17, 11, Width - 22, 12, Text, true);
		var foot = Height - 44;
		PrintIn(new Rect2(5, 19, Width - 10, foot - 21));
		RuleBelowPrint(s, foot);
		if (engraving is not null)
		{
			Caption("Effet ajouté", foot + 9, Dim);
			Letter(engraving, 4, Height - 18, Width - 8, 11, Gold, true, Hud.Detail);
			return;
		}
		var (stat, was, now) = b.Base != s.Base ? ("Dégâts de base", b.Base, s.Base)
			: b.Cost != s.Cost ? ("Coût en PA", b.Cost, s.Cost)
			: b.RangeMax != s.RangeMax ? ("Portée max.", b.RangeMax, s.RangeMax)
			: b.Uses != s.Uses ? ("Lancers / tour", b.Uses, s.Uses)
			: (s.Effect switch
			{
				SpellEffect.Push => "Poussée",
				SpellEffect.Pull => "Attraction",
				SpellEffect.Drain => "PV rendus",
				SpellEffect.Bleed or SpellEffect.Rage => "Coût en PV",
				_ => Missed($"upgrade amount {s.Effect}", "Effet"),
			}, b.Amount, s.Amount);
		Caption(stat, foot + 9, Dim);

		var y = Height - 18;
		Letter(was.ToString(), 5, y, mid - 12, 16, Text, true);
		Letter(now.ToString(), mid + 7, y, mid - 12, 21, Gold, true);
		R(mid - 6, y, 10, 1, Dim);
		for (int i = 0; i < 4; i++)
		{
			R(mid + 3 - i, y - i, 2, 1, Dim);
			R(mid + 3 - i, y + i, 2, 1, Dim);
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
			Area.Line => $"{s.RangeMax} cases en ligne",
			Area.Circle => s.OnSelf ? "8 cases voisines" : "En cercle",
			_ => Missed($"area {s.Area}", ""),
		};
		var status = s.Status switch
		{
			SpellStatus.Prey => "Marque la proie",
			SpellStatus.Slowed => "Entrave 1 tour",
			SpellStatus.None => "",
			_ => Missed($"spell status {s.Status}", ""),
		};
		return s.Effect switch
		{
			SpellEffect.Push => (Wide ? $"Repousse de {CardText.Cells(n)}" : $"Pousse de {CardText.Cells(n)}",
				s.Turns ? "Dos exposé" : status),
			SpellEffect.Pull when s.IsArea => ($"Attire de {CardText.Cells(n)}", "Vers la case libre"),
			SpellEffect.Pull when s.Turns => ($"Attire de {CardText.Cells(n)}", status == "" ? "Dos exposé" : "Proie + dos"),
			SpellEffect.Pull when s.Status == SpellStatus.Prey => (Wide ? $"Attire de {CardText.Cells(n)} max." : $"Attire de {CardText.Cells(n)}", status),
			SpellEffect.Pull => ("Attire la cible", $"{CardText.Cells(n)} max."),
			SpellEffect.Teleport => ("Téléportation", "Case libre"),
			SpellEffect.Swap => ("Échange de place", s.Status == SpellStatus.Prey ? "Marque l’ennemi" : "Avec une unité"),
			SpellEffect.PlaceBomb => ("Pose une bombe", "Explose au choc"),
			SpellEffect.PlaceRock => ("Pose un rocher", "Case libre"),
			SpellEffect.Detonate => ("Détonation", "Immédiate"),
			SpellEffect.Burst => ("Explosion", s.Aim == Core.Content.Aim.Rock ? "sur un rocher" : "sur case vide"),
			SpellEffect.Drain => ($"+{n} PV / ennemi", ""),
			SpellEffect.Rage => ($"+{s.Mult} Mult", $"-{n} PV"),
			SpellEffect.Bleed => ($"+{Rules.BleedAp} PA", $"-{n} PV"),
			SpellEffect.Rewind => ("Retour", "Début du tour"),
			SpellEffect.None when s.Delay => ("Tour suivant", ""),
			SpellEffect.None when s.Turns => ("Retourne la cible", "Dos exposé"),
			SpellEffect.None when s.Status == SpellStatus.Prey && Rules.PreyMult > 0 => ($"+{Rules.PreyMult} Mult / coup", status),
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
		if (Heading.GetStringSize(s.Name, fontSize: 8).X > 56 || Hud.Detail.GetStringSize(CardText.Uses(s), fontSize: 8).X > 56)
			Missed($"spell heading too wide on {s.Id}", false);
		if (s.Base == 0 && Heading.GetStringSize(action, fontSize: 8).X > 72)
			Missed($"label too wide on {s.Id}: {action}", false);
		if (s.Base > 0 && Hud.Detail.GetStringSize(action, fontSize: 8).X > 72
			|| Hud.Detail.GetStringSize(extra, fontSize: 8).X > 72
			|| Hud.Detail.GetStringSize(Reach(s), fontSize: 8).X > 56)
			Missed($"spell summary too wide on {s.Id}", false);
		if (Prints.Get(s.Id) is null)
			Missed($"print {s.Id}", false);
		if (!Enum.IsDefined(s.Aim))
			Missed($"aim {s.Aim}", "");
		foreach (var figure in s.Figures)
			if (!Enum.IsDefined(figure))
				Missed($"figure {figure}", "");
	}
}
