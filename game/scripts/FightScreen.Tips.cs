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
		: shownCrates.Contains(cell) ? [run.IsDepotCrate(cell) ? "Caisse marquée" : "Caisse", "Une {collision} ou une {explosion} la casse."]
		: shownCracks.Contains(cell) ? ["Fissure", "Devient un {trou} à ton prochain tour."]
		: null;

	internal List<string>? HoverInfo(out Unit? enemy)
	{
		enemy = null;
		if (HoveredUnit is { } id && (Selected is null || HoverUi is not null || Hovered is null))
		{
			if (id == HeroId)
				return [Fight.Loadout.Hero.Name, $"{{red:{Fight.Hp} PV}} · {{gold:{ActionPoints} PA}} · {{blue:{MovementPoints} PM}}",
					.. Fight.Loadout.Hero.Trait is { } t ? [$"{t.Name} : {t.Text}"] : Array.Empty<string>()];
			if (Fight.UnitById(id) is { } u)
			{
				if (!u.IsObject)
					enemy = u;
				return UnitInfo(u);
			}
		}
		// During targeting the arrival and danger markers own the cell. At rest, only explain the terrain. HudFx already shows the loss on the tile.
		if (Hovered is { } cell && HoverUi is null && Selected is null && Fight.UnitAt(cell) is null)
		{
			var about = CellInfo(cell);
			if (Fight.IsRune(cell))
				about = ["Rune", $"{Fight.Loadout.Effects.Where(e => e.Kind == EffectKind.Runes).Sum(e => e.Amount)} Base à l'ennemi qui y entre."];
			return about;
		}
		switch (HoverUi)
		{
			case { } s when s.StartsWith("spell") && int.Parse(s[5..]) < Bar.Count:
				var slot = int.Parse(s[5..]);
				return WithRequirement(SpellInfo(BarReading(Bar[slot]), slot), new Offer(Bar[slot], null));
			case { } r when r.StartsWith("relic") && int.Parse(r[5..]) < run.Relics.Count:
				var relic = run.Relics[int.Parse(r[5..])];
				// a growing relic says what it gives now
				var description = RelicInfo(relic);
				if (Hud.GrownLabel(relic, hud.GrownStacks(relic.Id)) is { } now)
					description.Add($"Actuel · {now}");
				if (relic.Effects.FirstOrDefault(e => e.Grow?.CloseAfter > 0)?.Grow is { } growth
					&& hud.GrownStacks(relic.Id) >= growth.CloseAfter)
					description.Add($"{{teal:Bonus actif à toute distance.}} Prochain +{growth.By} à {growth.Radius} cases ou moins.");
				return WithRequirement(description, new Offer(null, relic));
			case "trait" when Fight.Loadout.Hero.Trait is { } heroTrait:
				var usable = Bar.Where(Fight.Loadout.Hero.Supports).Select(spell => spell.Name).Distinct();
				var names = string.Join(" · ", usable);
				return [heroTrait.Name, CardText.Relic(heroTrait),
					names.Length == 0 ? "Aucun sort compatible."
						: !HasSignature ? "Il manque un tir lointain ou un marquage." : $"{{teal:{names}}}",
					.. Between || Fight.TraitReady ? Array.Empty<string>() : ["Déjà utilisé ce tour."]];
			case "hp":
				var stats = Between ? $"PV {run.Hp}/{run.MaxHp}" : $"PV {Fight.Hp}/{Fight.MaxHp}";
				return [stats, $"+{content.Rules.HealAfterFight} après une victoire."];
			case { } o when o.StartsWith("offer") && OfferAt(int.Parse(o[5..])) is { } offer:
				return OfferInfo(offer);
			case { } r when r.StartsWith("hold") && run.Status == RunStatus.Shop
				&& int.TryParse(r[4..], out var index) && OfferAt(index) is { } choice:
				return ReservationInfo(choice, index);
			case "opened" when run.OpenedPack is { } opened:
				return [opened.Name, $"Déjà payé · {opened.Price} or. Garde une carte."];
			case "placing" when PendingOffer is { } placed:
				return OfferInfo(placed);
			case "pack" when run.Pack is { } pack:
				var kind = pack.Kind switch { PackKind.Spell => "sort", PackKind.Relic => "relique", _ => "choix" };
				var zone = pack.Zone == "" ? "" : $" · {Ui.ZoneName(pack.Zone)}";
				return [pack.Name, $"Garde 1 {kind} parmi {pack.Size}{zone}.", "Payé à l’ouverture, sans remboursement.", Balance(pack.Price)];
			case "pact" when run.Pact is { } pact:
				return [pact.Name, PactLine(pact), "Jamais obligatoire."];
			case { } d when d.StartsWith("door") && int.Parse(d[4..]) is var door && door < run.Doors.Count:
				var behind = run.Doors[door];
				var gain = run.LegendaryPromised(behind) ? "Une légendaire" : behind.LootKind switch
				{
					Reward.Spell => "Sorts",
					Reward.Relic => "Reliques",
					Reward.Rare => "Reliques · rare si disponible",
					_ => "La forge",
				};
				var foes = string.Concat(behind.Layout).Select(content.EnemyByGlyph)
					.Where(enemy => enemy is { IsObject: false }).Select(enemy => enemy!.Name);
				var details = new List<string> { gain, string.Join(" · ", foes), $"{{red:{Ui.Number(Route.DoorHp[door])} PV}} au total",
					$"Victoire · {{gold:+{run.ShopRules.GoldFor(behind)} or}}" };
				if (behind.Challenge != Challenge.None)
				{
					details.Add($"Défi · {StageRoute.Feat(behind.Challenge)}");
					details.Add("{teal:Relance offerte en cas de réussite}");
				}
				if (run.EngravingFor(behind) is { } service)
				{
					details.Add($"{{gold:Gravure · {service.Price} or}}");
					details.Add($"{service.Name} · {CardText.EngravingEffect(service)}");
				}
				if (run.Reserved is { } held && Shortfall(held, behind) is { } missing)
					details.Add(missing);
				return details;
			case "ap":
				return [$"{{gold:{ActionPoints} PA}}", "Le coût des sorts. Rendus chaque tour."];
			case "mp":
				return [$"{{blue:{MovementPoints} PM}}", "Tes pas. Rendus chaque tour."];
			case "pool":
				return ["PV des ennemis", "Vide la barre pour gagner."];
			case "challenge":
				return [Fight.ChallengeMet ? "Défi réussi" : "Défi facultatif", Fight.Tableau.Challenge switch
				{
					Challenge.Pair => "Blesse deux ennemis avec le même sort. Les explosions comptent.",
					Challenge.Impact => "Par poussée ou attraction, blesse un ennemi par collision.",
					_ => "Blesse un ennemi en le frappant dans le dos.",
				}, "Gagne le combat pour relancer gratuitement une fois à la prochaine boutique."];
			case "incoming":
				return IncomingDamage > 0 ? [$"{{red:-{IncomingDamage} PV}} si tu finis ici"] : ["À l'abri ici"];
			case "gold":
				return [$"{run.Gold} or", $"Victoire +{content.Shop.GoldPerFight} or · Boss +{content.Shop.GoldBoss} or", $"Sans perte nette de PV · +{content.Shop.GoldClean} or"];
			case "rest" when run.Status == RunStatus.Shop:
				if (run.Rested)
					return ["Soin déjà utilisé"];
				if (run.Hp == run.MaxHp)
					return ["Santé pleine"];
				return ["Se soigner", $"+{Math.Min(run.MaxHp - run.Hp, run.ShopRules.RestHeal)} PV", Balance(run.ShopRules.RestPrice)];
			case "reroll" when run.Status == RunStatus.Shop:
				var lines = new List<string> { $"Relancer {run.FreshSlots} cartes · R", Balance(run.RerollCost) };
				if (run.Reserved is { } locked)
					lines.Add($"{{teal:{locked.Name} reste en place.}}");
				if (run.FreeReroll)
					lines.Add($"{{teal:Défi réussi}} · Puis {run.ShopRules.RerollPrice} or. Offre valable ici.");
				else if (run.ShopRules.RerollStep > 0)
					lines.Add($"Relance suivante · {run.RerollCost + run.ShopRules.RerollStep} or");
				if (!run.CanReroll && run.Gold >= run.RerollCost)
					lines.Add("Aucune offre disponible.");
				return lines;
			case "total":
				return [$"Mult du tour ×{Ui.Number(Fight.TurnMult)}", "{teal:Base} × Mult = dégâts du coup.",
					$"Dos, collision ou explosion : +{Fight.Rules.FigureMult} dès ce coup et pour le reste du tour.",
					.. hud.LastAction,
					$"Record en un tour · {Ui.Number(Math.Max(run.BestTurn, Fight.BestTurn))}"];
			case "turn":
				return Fight.Fury > 0
					? [$"Tour {Fight.Turn} · Fureur {Fight.Fury}", "{red:Les ennemis s'enragent :} {fureur}."]
					: [$"Tour {Fight.Turn}/{Fight.Par}", "Après, les ennemis s'enragent : {fureur}."];
			case "end":
				return Fight.Status == FightStatus.Playing ? ["Fin du tour · Espace"] : null;
			case "undo":
				return ["Annuler le pas · Z"];
			case "run":
				return ["Partie · Tab", "Parcours, boss et équipement."];
			case "climb":
				var route = Route;
				var progress = new List<string> { $"Étage {route.Stage + 1} · Combat {route.Step + 1}/{route.StepCount}" };
				if (!run.Endless && Discoveries.Read(run, Draft).Mark is { } mark)
					progress.Add(mark);
				progress.Add("Parcours et boss dans Partie · Tab");
				return progress;
		}
		return null;
	}

	/// <summary>Fight.Bar already carries the range modifier. Run.Bar and offers carry only upgrades.</summary>
	internal SpellDef BarReading(SpellDef sp) =>
		CardText.Effective(sp, Between ? run.Loadout.RangeBonus : 0, (Between ? run.Loadout : Fight.Loadout).PushBonus);

	internal bool HasSignature => (Between ? run.Loadout : Fight.Loadout).CanUseSignature(Fight.Rules);

	const string PreyShot = "{teal:Ricochet} · si la cible est déjà la {proie}.";

	string SignatureTip(SpellDef spell, RelicDef trait)
	{
		if (!Between && !Fight.TraitReady)
			return $"{trait.Name} · déjà utilisé";
		if (Fight.Loadout.Hero.CanReturnUnmarked(spell))
			return $"{{teal:Ricochet}} · dès {Fight.Rules.FarDistance} cases vers un dos ({Fight.Rules.UnmarkedRicochetPercent} % de Base). Pleine Base sur la {{proie}}.";
		if (Fight.Loadout.Hero.Signature == EffectKind.Ricochet)
			return PreyShot;
		return $"{{teal:{trait.Name}}} · 1 fois par tour";
	}

	List<string> SpellInfo(SpellDef sp, int? slot = null) =>
	[
		slot is null ? sp.Name : $"{sp.Name} · Touche {slot + 1}",
		CardText.Effect(sp, content.Rules),
		$"{{gold:{sp.Cost} PA}} · {CardText.Uses(sp)}",
		CardText.Reach(sp),
		.. slot is not null && Fight.Loadout.Hero.Supports(sp) && HasSignature
			&& Fight.Loadout.Hero.Trait is { } trait
			? new[] { SignatureTip(sp, trait) }
			: Fight.Rules.SharedRicochet && sp.CanBounce
			? new[] { Between || Fight.RicochetReady ? PreyShot : "Ricochet · déjà utilisé" }
			: Array.Empty<string>(),
	];

	string Balance(int price) => run.Gold >= price
		? $"{{gold:Solde · {run.Gold} → {run.Gold - price} or}}"
		: $"{{red:Il manque {price - run.Gold} or.}}";

	internal string? Shortfall(Offer held, TableauDef? door = null)
	{
		var gap = run.ShortfallAfterWin(held, door);
		return gap > 0 ? $"{{red:Il manquera {gap} or sans bonus.}}" : null;
	}

	List<string> ReservationInfo(Offer offer, int index)
	{
		if (!run.CanToggleReservation(index))
			return ["Dernière chance", "Cette carte a déjà été réservée. Tu peux toujours l’acheter."];
		var locked = run.IsReserved(offer);
		var action = locked ? "Libérer" : "Réserver";
		var lines = new List<string> { $"{action} · Maj + {index + 1}", $"{{gold:{offer.Name} · {offer.Price} or}}" };
		if (locked)
		{
			lines.Add("La prochaine relance pourra remplacer cette carte.");
			lines.Add(run.IsLastChance(offer) ? "Impossible de la réserver à nouveau." : "Elle ne sera plus mise de côté.");
			return lines;
		}
		if (run.Reserved is { } previous)
			lines.Add($"Libère {previous.Name}.");
		lines.Add("Reste à la relance. Prend 1 place à la prochaine boutique.");
		if (run.FinalShopAhead)
			lines.Add("Si tu continues après le boss final.");
		if (Shortfall(offer) is { } shortfall)
			lines.Add(shortfall);
		return lines;
	}

	List<string> WithRequirement(List<string> lines, Offer offer)
	{
		var need = run.MissingRequirement(offer);
		if (need != Requirement.None)
			lines.Add(need == Requirement.Prey ? "{red:Proie requise}" : "{red:Bombe requise}");
		return lines;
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
			costs.Add($"{{red:prochains ennemis +{p.EnemyHp} % PV}}");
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
		{ } d when d.StartsWith("door") && int.Parse(d[4..]) is var door && door < run.Doors.Count => run.Doors[door].LootKind == Reward.Rare,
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
			"placing" when PendingOffer is { } placed => Of(placed),
			"pack" when run.Pack is { } pack => Holds(pack),
			"opened" when run.OpenedPack is { } opened => Holds(opened),
			"pact" => PlateKind.Pact,
			{ } d when d.StartsWith("door") && int.Parse(d[4..]) is var door && door < run.Doors.Count => run.Doors[door].LootKind switch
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
		CardText.EngravedAction(was, now) is { } action ? $"{{gold:Gravure · {action}}}"
		: was.Base != now.Base ? $"{{gold:Base {was.Base} › {now.Base}}}"
		: was.Uses != now.Uses ? $"{{gold:{was.Uses}×/tour › {now.Uses}×/tour}}"
		: was.Cost != now.Cost ? $"{{gold:{was.Cost} PA › {now.Cost} PA}}"
		: was.RangeMax != now.RangeMax ? $"{{gold:Portée {was.RangeMax} › {now.RangeMax}}}"
		: now.Effect is SpellEffect.Push or SpellEffect.Pull ? $"{{gold:Déplacement {was.Amount} › {now.Amount} cases}}"
		: $"{{gold:{was.Amount} › {now.Amount} PV}}";

	/// <summary>Separate the Mult of a single hit from the one kept for the rest of the turn.</summary>
	List<string> RelicInfo(RelicDef relic)
	{
		var info = new List<string> { relic.Name, CardText.Relic(relic) };
		if (relic.Effects is not [var e])
			return info;

		if (CardText.Source(relic) is { } source)
		{
			var names = string.Join(", ", run.Bar.Where(source).Select(s => s.Name).Distinct());
			info.Add(e switch
			{
				{ Per: Per.Distance } => names.Length == 0 ? "Aucun sort de dégâts à distance dans ta barre."
					: $"À 4 cases, ce bonus donne +{4 * e.Amount} Base.",
				{ Event: TriggerEvent.Teleported } => names.Length == 0 ? "Aucun téléport dans ta barre."
					: $"Téléport · {names}",
				_ when names.Length == 0 && run.Loadout.ImpactMarker is { } brand => $"Marquage · {brand.Name}",
				_ => names.Length == 0 ? "Aucun sort de ta barre ne marque de proie." : $"Marquage · {names}",
			});
		}
		else if (e is { Kind: EffectKind.Times, Tags: HitTag.Collision, Per: Per.None, Grow: null })
			info.Add($"Exemple · Si la collision porte le tour à ×2, ce seul coup passe à ×{2 * e.Amount}.");
		else if (e.Kind == EffectKind.CollisionFigure)
			info.Add("Une case perdue est une case de poussée bloquée.");
		else if (e is { Kind: EffectKind.On, Event: TriggerEvent.Exploded } or { Grow.Event: TriggerEvent.Exploded })
			info.Add("L’explosion doit toucher un ennemi.");
		else if (e.Grow is { Event: TriggerEvent.Collided })
			info.Add("Seul le choc entre deux unités compte.");
		return info;
	}

	/// <summary>An offer's tooltip: its name, then what it does (an upgrade: what it changes).</summary>
	List<string> OfferInfo(Offer offer)
	{
		List<string> info;
		if (offer.Spell is { } sp)
		{
			var from = BarReading(sp);
			if (offer.Upgrade is { } up)
			{
				var now = BarReading(Run.Upgraded(sp, up));
				info = SpellInfo(now);
				info.Insert(1, UpgradeLine(from, now));
				if (up.Kind == UpgradeKind.Cross)
					info.Add("Tu peux viser une case vide.");
			}
			// A replacement shows the incoming spell on a compact plate.
			else if (Pending is null && run.Status is RunStatus.Reward or RunStatus.Pack && run.Offers.Count <= 3)
			{
				info = CardText.WideOffer(from, content.Rules);
				if (run.Hero.Supports(sp) && run.Hero.Trait is { } trait)
					info.Add($"{{teal:{trait.Name}}}");
				else if (content.Rules.SharedRicochet && from.CanBounce)
					info.Add(PreyShot);
			}
			else
				info = SpellInfo(from);
		}
		else
			info = RelicInfo(offer.Relic!);
		if (run.Status == RunStatus.Shop && offer.Price > 0)
		{
			info.Add(Balance(offer.Price));
			if (run.IsLastChance(offer))
				info.Add("{teal:Dernière chance avant de partir.}");
			else if (run.IsReserved(offer))
				info.Add("{teal:Réservé pour la prochaine boutique.}");
			else if (offer.Upgrade is null && Pending is null)
				info.Add("Réserver · 1 place à la prochaine boutique.");
		}
		else if (run.Status == RunStatus.Reward && run.IsReserved(offer))
			info.Add("{teal:Ce gain libère la réservation.}");
		if (Pending is null && run.NeedsReplace(offer))
			info.Add(offer.IsRelic ? "Remplace une relique." : "Remplace un sort.");
		return WithRequirement(info, offer);
	}

	List<string> UnitInfo(Unit u)
	{
		var d = u.Def;
		var lines = new List<string> { u.IsObject ? $"{d.Name} · {u.Hp} PV" : d.Name };
		var steps = Fight.StepsOf(u);
		var spotter = Fight.SpotterOf(u);
		var range = d.RangeMax + (spotter?.Def.AllyRange ?? 0);
		var walk = steps > 0 ? $"{{blue:{steps} pas}} · " : "";
		lines.Add(d.Attack switch
		{
			Attack.Melee => $"{walk}{{red:frappe {Fight.DamageOf(u)}}} au contact",
			Attack.Ranged => $"{walk}{{red:tire {Fight.DamageOf(u)}}} à {d.RangeMin}–{range}",
			Attack.Charge when d.Id == "fourgon" || Fight.LeaderOf(u) is not null =>
				$"{{blue:{steps} pas}} pour s’aligner\n{{red:charge {Fight.DamageOf(u)}}} dans l’axe",
			_ => "",
		});
		if (Fight.LeaderOf(u) is { } leader)
			lines.Add($"{{gold:{leader.Def.Name} · +{leader.Def.AllySteps} pas inclus}}");
		if (spotter is not null)
			lines.Add($"{{gold:{spotter.Def.Name} · portée +{spotter.Def.AllyRange}}}");
		if (!u.IsObject)
		{
			var facing = u.Facing switch
			{
				Arena.Core.Grid.Direction.Up => "le haut",
				Arena.Core.Grid.Direction.Down => "le bas",
				Arena.Core.Grid.Direction.Left => "la gauche",
				_ => "la droite",
			};
			lines.Add($"Regarde vers {facing}");
		}
		if (d.Has(Quirk.FrontGuard) && !u.GuardReady)
			lines.Add("{teal:Garde brisée ce tour}");
		else if (u.Open)
			lines.Add("{teal:Carapace ouverte}");
		else if (d.AllySteps > 0 || d.AllyRange > 0 || Keywords.In(d.Text ?? "").Count > 0)
			lines.Add(d.Text!);
		return lines.Where(l => l != "").ToList();
	}
}
