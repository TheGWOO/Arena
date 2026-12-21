using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.View;
using PlateKind = Arena.Game.Fx.Plate.Kind;

namespace Arena.Game;

/// <summary>What the tooltip says about whatever is under the pointer (docs/design/keywords.md). Its panel is <see cref="Overlay"/>'s.</summary>
public sealed partial class FightScreen
{
	// ---- Tier 2: what the pointer is over, in one or two lines ----

	/// <summary>A cell of the board's own: a hole, a crate, a crack.</summary>
	List<string>? CellInfo(Arena.Core.Grid.Cell cell) =>
		shownHoles.Contains(cell) ? ["Trou", "Un ennemi poussé dedans : {chute}."]
		: shownCrates.Contains(cell) ? ["Caisse", "Une {collision} ou une {explosion} la casse."]
		: shownCracks.Contains(cell) ? ["Fissure", "Devient un {trou} à ton prochain tour."]
		: null;

	internal List<string>? HoverInfo()
	{
		if (HoveredUnit is { } id && (Selected is null || HoverUi is not null || Hovered is null))
		{
			if (id == HeroId)
				return [Fight.Loadout.Hero.Name, $"{{red:{Fight.Hp} PV}} · {{gold:{ActionPoints} PA}} · {{blue:{MovementPoints} PM}}",
					.. Fight.Loadout.Hero.Trait is { } t ? [$"{t.Name} : {t.Text}"] : Array.Empty<string>()];
			if (Fight.UnitById(id) is { } u)
				return UnitInfo(u);
		}
		if (Hovered is { } rune && Fight.IsRune(rune) && Fight.UnitAt(rune) is null)
			return ["Rune", $"{Fight.Loadout.Effects.Where(e => e.Kind == EffectKind.Runes).Sum(e => e.Amount)} Base à l'ennemi qui y entre."];
		if (Hovered is { } cell && HoverUi is null && Selected is null && Fight.UnitAt(cell) is null && CellInfo(cell) is { } about)
			return about;
		if (Hovered is { } danger && HoverUi is null && Selected is null && DangerMap.GetValueOrDefault(danger) is > 0 and var hurt)
			return ["Finir ici", $"{{red:-{hurt} PV}}"];
		switch (HoverUi)
		{
			case { } s when s.StartsWith("spell") && int.Parse(s[5..]) < Bar.Count:
				var sp = Bar[int.Parse(s[5..])];
				return [sp.Name, $"{{gold:{sp.Cost} PA}} · {Ui.Reach(sp)}", .. SpellNote(sp)];
			case { } r when r.StartsWith("relic") && int.Parse(r[5..]) < run.Relics.Count:
				var relic = run.Relics[int.Parse(r[5..])];
				// a growing relic says what it gives now
				return Hud.GrownLabel(relic, hud.GrownStacks(relic.Id)) is { } now ? [relic.Name, relic.Text, $"Actuel : {now}"] : [relic.Name, relic.Text];
			case "trait" when Fight.Loadout.Hero.Trait is { } heroTrait:
				return [heroTrait.Name, heroTrait.Text];
			case "hp":
				return [$"PV {run.Hp}/{run.MaxHp}", $"+{content.Rules.HealAfterFight} après une victoire."];
			case { } o when o.StartsWith("offer") && OfferAt(int.Parse(o[5..])) is { } offer:
				return OfferInfo(offer);
			case "opened" when run.OpenedPack is { } opened:
				return [opened.Name];
			case "placing" when Pending is { } placing && (placing.Shop ? run.Cards[placing.Index] : run.Offers[placing.Index]) is { } placed:
				return [placed.Name];
			case "pack" when run.Pack is { } pack:
				return [pack.Name, pack.Zone != "" ? $"Choisis 1 parmi {pack.Size}, {Ui.ZoneName(pack.Zone)}." : $"Choisis 1 parmi {pack.Size}."];
			case "pact" when run.Pact is { } pact:
				return [pact.Name, PactLine(pact), "Jamais obligatoire."];
			case { } d when d.StartsWith("door") && int.Parse(d[4..]) is var door && door < run.Doors.Count:
				return [run.LegendaryPromised(run.Doors[door]) ? "Une légendaire" : run.Doors[door].Reward switch { Reward.Spell => "Sorts", Reward.Relic => "Reliques", Reward.Rare => "Reliques rares", _ => "La forge" },
					run.Doors[door].HpPercent > 100 ? $"{{red:PV ennemis +{run.Doors[door].HpPercent - 100} %}}" : "Ennemis de base"];
			case "ap":
				return [$"{{gold:{ActionPoints} PA}}", "Le coût des sorts. Rendus chaque tour."];
			case "mp":
				return [$"{{blue:{MovementPoints} PM}}", "Tes pas. Rendus chaque tour."];
			case "pool":
				return ["PV des ennemis", "Vide la barre pour gagner."];
			case "incoming":
				return IncomingDamage > 0 ? [$"{{red:-{IncomingDamage} PV}} si tu finis ici"] : ["À l'abri ici"];
			case "gold":
				return [$"{run.Gold} or", $"+{content.Shop.GoldPerFight} par victoire, +{content.Shop.GoldClean} sans dégâts."];
			case "total":
				return ["Le tour", "{teal:Base} × {mult|Mult du tour}.", $"Record : {Ui.Number(Math.Max(run.BestTurn, Fight.BestTurn))}"];
			case "turn":
				return Fight.Fury > 0
					? [$"Tour {Fight.Turn} · Fureur {Fight.Fury}", "{red:Les ennemis s'enragent :} {fureur}."]
					: [$"Tour {Fight.Turn}/{Fight.Par}", "Après, les ennemis s'enragent : {fureur}."];
			case "end":
				return Fight.Status == FightStatus.Playing ? ["Fin du tour · Espace"] : null;
			case "undo":
				return ["Annuler le pas · Z"];
			case "run":
				return ["La partie · Tab"];
			case "climb":
				return [run.Endless ? "Boss du palier" : "Boss final", $"{{red:{Ui.Number(run.Endless ? run.StageBossHp : run.FinalBossHp)} PV}}"];
		}
		return null;
	}

	/// <summary>
	/// The keywords the hovered thing's definitions explain, beside its tooltip: those its lines name, then those its
	/// spell shows by code (its plate's icons), each once.
	/// </summary>
	internal IReadOnlyList<string> HoverKeywords(IEnumerable<string> lines)
	{
		var keys = lines.SelectMany(Keywords.In).ToList();
		var spell = HoverSpell?.Spell ?? (HoverUi is { } o && o.StartsWith("offer") && OfferAt(int.Parse(o[5..])) is { Spell: { } sp } ? sp : null);
		if (spell is not null)
			keys.AddRange(Keywords.Of(spell));
		return keys.Distinct().ToList();
	}

	/// <summary>A spell's one line of text, only where no icon says it (docs/design/spells.md §2).</summary>
	static string[] SpellNote(SpellDef sp) => sp.Effect is SpellEffect.PlaceBomb or SpellEffect.Bleed or SpellEffect.Swap ? [sp.Text] : [];

	/// <summary>The spell whose sheet the pointer asks for: a bar slot (an offer is its own sheet already).</summary>
	internal (SpellDef Spell, SpellDef? Was, int RangeBonus)? HoverSpell
	{
		get
		{
			var bonus = run.Loadout.RangeBonus;
			return HoverSlot is { } slot ? (Bar[slot], null, bonus) : null;
		}
	}

	/// <summary>A pact's trade in its values' colours: what it costs › what it gives.</summary>
	static string PactLine(PactDef p)
	{
		var costs = new List<string>();
		if (p.Hp > 0)
			costs.Add($"-{p.Hp} PV");
		if (p.MaxHp > 0)
			costs.Add($"-{p.MaxHp} PV max");
		if (p.EnemyHp > 0)
			costs.Add($"{{red:combat suivant +{p.EnemyHp} % PV}}");
		var gains = new List<string>();
		if (p.Gold > 0)
			gains.Add($"{{gold:+{p.Gold} or}}");
		if (p.Gain == Reward.Relic)
			gains.Add("{gold:une relique}");
		else if (p.Gain == Reward.Upgrade)
			gains.Add("{gold:une amélioration}");
		return $"{string.Join(", ", costs)} › {string.Join(", ", gains)}";
	}

	/// <summary>Whether what the tooltip is about is a rare relic: its token is gold.</summary>
	internal bool HoverRare() => HoverUi switch
	{
		{ } r when r.StartsWith("relic") && int.Parse(r[5..]) is var i && i < run.Relics.Count => run.Relics[i].Rare,
		{ } o when o.StartsWith("offer") && OfferAt(int.Parse(o[5..])) is { Relic: { } relic } => relic.Rare,
		{ } d when d.StartsWith("door") && int.Parse(d[4..]) is var door && door < run.Doors.Count => run.Doors[door].Reward == Reward.Rare,
		_ => false,
	};

	/// <summary>
	/// The kind of what the tooltip is about, for its header's token (graphic-grammar.md, "The tooltip's anatomy"): a
	/// spell, a relic, an upgrade, a pack's content, a pact, a door's reward; null for the rest.
	/// </summary>
	internal PlateKind? HoverKind()
	{
		static PlateKind Of(Offer o) => o.IsRelic ? PlateKind.Relic : o.Upgrade is not null ? PlateKind.Upgrade : PlateKind.Spell;
		static PlateKind? Holds(PackDef p) => p.Kind switch { PackKind.Spell => PlateKind.Spell, PackKind.Relic => PlateKind.Relic, _ => null };
		if (HoveredUnit is not null && HoverUi is null)
			return null;
		return HoverUi switch
		{
			{ } s when s.StartsWith("spell") => PlateKind.Spell,
			{ } r when r.StartsWith("relic") => PlateKind.Relic,
			{ } o when o.StartsWith("offer") && OfferAt(int.Parse(o[5..])) is { } offer => Of(offer),
			"placing" when Pending is { } p && (p.Shop ? run.Cards[p.Index] : run.Offers[p.Index]) is { } placed => Of(placed),
			"pack" when run.Pack is { } pack => Holds(pack),
			"opened" when run.OpenedPack is { } opened => Holds(opened),
			"pact" => PlateKind.Pact,
			{ } d when d.StartsWith("door") && int.Parse(d[4..]) is var door && door < run.Doors.Count => run.Doors[door].Reward switch
			{
				Reward.Spell => PlateKind.Spell,
				Reward.Upgrade => PlateKind.Upgrade,
				_ => PlateKind.Relic,
			},
			_ => null,
		};
	}

	/// <summary>An upgrade's glance line: only what changes, before › after, in gold.</summary>
	static string UpgradeLine(SpellDef was, SpellDef now) =>
		was.Base != now.Base ? $"{{gold:Base {was.Base} › {now.Base}}}"
		: was.Uses != now.Uses ? $"{{gold:{was.Uses}×/tour › {now.Uses}×/tour}}"
		: was.Cost != now.Cost ? $"{{gold:{was.Cost} PA › {now.Cost} PA}}"
		: was.RangeMax != now.RangeMax ? $"{{gold:Portée {was.RangeMax} › {now.RangeMax}}}"
		: $"{{gold:{was.Amount} › {now.Amount}}}";

	/// <summary>An offer's tooltip: its name, then what it does (an upgrade: what it changes).</summary>
	static List<string> OfferInfo(Offer offer)
	{
		if (offer.Spell is { } sp)
		{
			if (offer.Upgrade is { } up)
			{
				var now = Run.Upgraded(sp, up);
				return [now.Name, UpgradeLine(sp, now)];
			}
			return [sp.Name, Overlay.SpellLine(sp)];
		}
		return [offer.Name, offer.Text];
	}

	List<string> UnitInfo(Unit u)
	{
		var d = u.Def;
		var lines = new List<string> { $"{d.Name} · {u.Hp} PV" };
		var steps = Fight.StepsOf(u);
		var walk = steps > 0 ? $"{{blue:{steps} pas}} · " : "";
		lines.Add(d.Attack switch
		{
			Attack.Melee => $"{walk}{{red:frappe {Fight.DamageOf(u)}}} au contact",
			Attack.Ranged => $"{walk}{{red:tire {Fight.DamageOf(u)}}} à {d.RangeMin}–{d.RangeMax}",
			_ => "",
		});
		// What sets it apart, in its keywords: a guard, an explosion, a fuse.
		if (Keywords.In(d.Text ?? "").Count > 0)
			lines.Add(d.Text!);
		return lines.Where(l => l != "").ToList();
	}
}
