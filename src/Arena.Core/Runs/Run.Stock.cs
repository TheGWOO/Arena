using Arena.Core.Content;

namespace Arena.Core.Runs;

// The loot, counter and sealed pack share one visit's stock (docs/design/pool.md §11).
public sealed partial class Run
{
	readonly Dictionary<(string Id, UpgradeKind? Kind), int> seen = [];
	int batch;
	readonly Dictionary<(bool Spell, string Id), int> visits = [];

	void Remember(IEnumerable<Offer> shown)
	{
		batch++;
		foreach (var offer in shown)
		{
			seen[(offer.Id, offer.Upgrade?.Kind)] = batch;
			if (offer.Upgrade is null)
				visits[(offer.IsSpell, offer.Id)] = FightIndex + 1;
		}
	}

	int LastSeen(Offer offer) => seen.GetValueOrDefault((offer.Id, offer.Upgrade?.Kind));

	// A lock can still pay off as free loot. A closed pack never entered the history.
	int LastVisit(Offer offer) => IsReserved(offer) ? 0 : visits.GetValueOrDefault((offer.IsSpell, offer.Id));

	List<Offer> LeastRecent(List<Offer> choices)
	{
		var oldest = choices.Min(LastVisit);
		return choices.Where(o => LastVisit(o) == oldest).ToList();
	}

	// Keep the first card for the build. When there is a tie in freshness on a later
	// spell counter, look for a move missing from the bar, loot and earlier deals here.
	List<Offer> NewActions(List<Offer> choices, List<Offer> picks)
	{
		if (FightIndex == 0 || Status != RunStatus.Shop || Phase != Phase.Spells)
			return choices;
		var known = bar.Concat(picks.Select(o => o.Spell!))
			.Concat(seen.Keys.Where(k => content.Spells.ContainsKey(k.Id)).Select(k => content.Spells[k.Id]))
			.Select(ShopRules.ActionOf).ToHashSet();
		var fresh = choices.Where(o => !known.Contains(ShopRules.ActionOf(o.Spell!))).ToList();
		return fresh.Count > 0 ? fresh : choices;
	}

	IEnumerable<Offer> ForSale(IEnumerable<Offer> pool) =>
		pool.Where(o => !IsReserved(o) && (pack is null || pack.Contents.All(p => p.Id != o.Id)));

	// Check new draws only. Visible pieces, locks and sealed packs keep their identity.
	bool CanTrigger(RelicEffect effect)
	{
		// A +0 that first grows *after* winning cannot help with the final stage.
		if (effect is { Grow.On: GrowOn.Boss, Amount: 0 } && !Victory && route.Place(FightIndex + 1).Stage >= StageCount - 1)
			return false;
		if (effect.Kind == EffectKind.ImpactBlast)
			return CanBlastObstacles();
		if (effect.Kind is EffectKind.BlastPush or EffectKind.BlastSafe || effect.Tags.HasFlag(HitTag.Explosion)
			|| On(TriggerEvent.Exploded))
			return CanExplode();
		if (effect.Kind is EffectKind.PushTurns or EffectKind.CollisionFigure or EffectKind.ImpactMark || effect.Tags.HasFlag(HitTag.Collision)
			|| effect is { Kind: EffectKind.Stat, Stat: Stat.Push } || On(TriggerEvent.Collided))
			return bar.Any(s => s.Effect is SpellEffect.Push or SpellEffect.Pull)
				|| HasEffect(EffectKind.RangedPush) && CanRecoil()
				|| HasEffect(EffectKind.BlastPush) && CanExplode();
		if (effect.Kind == EffectKind.Runes)
			return bar.Any(s => s.IsArea);
		if (On(TriggerEvent.Rune) || effect.Tags.HasFlag(HitTag.Rune))
			return bar.Any(s => s.IsArea) && HasEffect(EffectKind.Runes);
		if (On(TriggerEvent.Teleported))
			return bar.Any(s => s.Effect is SpellEffect.Teleport or SpellEffect.Swap or SpellEffect.Rewind);
		if (effect.Tags.HasFlag(HitTag.Delayed))
			return bar.Any(s => s.Delay);
		if (effect.Tags.HasFlag(HitTag.Slowed))
			return bar.Any(s => s.Status == SpellStatus.Slowed);
		if (effect.Tags.HasFlag(HitTag.Melee))
			return bar.Any(s => s.IsMelee && s.Base > 0);
		if (effect.Tags.HasFlag(HitTag.Far))
			return bar.Any(s => s.Base > 0 && HasSource(Needs(s)) && FurthestHit(s) >= content.Rules.FarDistance);
		if (effect.Tags.HasFlag(HitTag.Ranged))
			return bar.Any(s => !s.IsMelee && s.Base > 0 && HasSource(Needs(s)));
		if (effect.Kind == EffectKind.RangedPush)
			return CanRecoil();
		if (effect is { Kind: EffectKind.Stat, Stat: Stat.Range })
			return bar.Any(s => s.RangeBoostable && HasSource(Needs(s)));
		return true;

		bool On(TriggerEvent trigger) => effect.Kind == EffectKind.On && effect.Event == trigger
			|| effect.Grow is { On: GrowOn.Event } growth && growth.Event == trigger;
	}

	// Target range and strike distance differ on diagonals and at the edge of an area.
	int FurthestHit(SpellDef spell)
	{
		var reach = spell.EffectiveRange(Loadout.RangeBonus);
		var edge = spell.Area switch { Area.Cross => 1, Area.Circle => 2, _ => 0 };
		return reach * (spell.Pattern == Pattern.Diagonal ? 2 : 1) + edge;
	}

	bool HasEffect(EffectKind kind) => relics.Any(r => r.Effects.Any(e => e.Kind == kind));

	bool CanRecoil() => bar.Any(s => s.TakesRecoil && HasSource(Needs(s)));

	bool CanExplode() => NextDoors.Any(HasBlastSource) || HasEffect(EffectKind.ImpactBlast) && CanBlastObstacles()
		|| HasEffect(EffectKind.PreyBlast) && HasSource(Requirement.Prey);

	bool HasBlastSource(TableauDef door) =>
		bar.Any(s => s.Effect == SpellEffect.PlaceBomb || s is { Effect: SpellEffect.Burst, Aim: Aim.Empty })
		|| bar.Any(s => s is { Effect: SpellEffect.Burst, Aim: Aim.Rock }) && HasRock(door)
		|| door.Layout.Any(row => row.Any(glyph => content.EnemyByGlyph(glyph)?.Has(Quirk.Explodes) == true));

	bool HasRock(TableauDef door) => door.Layout.Any(row => row.Contains(GameContent.Rock))
		|| bar.Any(s => s.Effect == SpellEffect.PlaceRock)
		|| relics.Any(r => r.Effects.Any(e => e is { Kind: EffectKind.On, Do: TriggerAction.PlaceRock }));

	/// <summary>Only draw an impact blast if the hero can push into an obstacle on every immediate route.</summary>
	bool CanBlastObstacles()
	{
		var push = bar.Any(s => s.Effect == SpellEffect.Push)
			|| HasEffect(EffectKind.RangedPush) && CanRecoil();
		if (!push && !HasEffect(EffectKind.BlastPush))
			return false;

		return NextDoors is { Count: > 0 } doors && doors.All(door =>
			(HasRock(door) || door.Layout.Any(row => row.Contains(GameContent.Crate))) && (push || HasBlastSource(door)));
	}

	/// <summary>At a later stage opener, trade at most one repeated action for a missing one (shop-hold.md).</summary>
	void OfferAlternative(List<Offer> spells)
	{
		var held = bar.Select(ShopRules.ActionOf).ToHashSet();
		var actions = spells.Select(o => ShopRules.ActionOf(o.Spell!)).ToList();
		// The first pick belongs to the build. Never remove the only copy of a new action.
		var slots = Enumerable.Range(0, spells.Count).Skip(1)
			.Where(i => held.Contains(actions[i]) || actions.Count(a => a == actions[i]) > 1).ToList();
		if (slots.Count == 0)
			return;

		var options = SpellPool().OrderBy(o => o.Id, StringComparer.Ordinal)
			.Where(o => slots.Any(i => spells[i].Rarity == o.Rarity))
			.Where(o => !held.Contains(ShopRules.ActionOf(o.Spell!)) && !actions.Contains(ShopRules.ActionOf(o.Spell!))).ToList();
		if (options.Count == 0)
			return;

		var pick = Weighted(LeastRecent(options));
		var matching = slots.Where(i => spells[i].Rarity == pick.Rarity).ToList();
		spells[matching[random.NextBelow(matching.Count)]] = pick;
	}

	// All-zone relics require all zones unlocked, but should not make every card a match.
	IEnumerable<string> RelicZones() => relics.Where(r => r.Zones.Count != content.Archetypes.Count).SelectMany(r => r.Zones);

	HashSet<string> HeldZones() => bar.SelectMany(s => s.Zones).Concat(RelicZones()).ToHashSet();

	// When replacing something, lean on the player's choices rather than the starting kit.
	HashSet<string> LeadingZones()
	{
		var counts = bar.Where(s => !Hero.Bar.Contains(s.Id)).SelectMany(s => s.Zones)
			.Concat(RelicZones()).CountBy(zone => zone).ToList();
		var most = counts.Select(p => p.Value).DefaultIfEmpty().Max();
		return counts.Where(p => p.Value == most).Select(p => p.Key).ToHashSet();
	}

	Offer LegendaryOffer()
	{
		var pool = RelicOffers(LegendaryOnly).OrderBy(o => o.Id, StringComparer.Ordinal).ToList();
		// Just before the last stage a ×1 that grows on beating a boss would pay only in endless.
		if (bossLoots == StageCount - 1)
		{
			var immediate = pool.Where(o => o.Relic!.Effects.Any(e => e.Grow?.On != GrowOn.Boss)).ToList();
			if (immediate.Count > 0)
				pool = immediate;
		}
		return Weighted(pool);
	}

	sealed record StockedPack(PackDef Definition, IReadOnlyList<Offer> Contents);

	/// <summary>Whether the shop can sell this pack in the current phase: of its kind (an archetype's pack takes the phase's), never at the forge, and of an open zone.</summary>
	bool PackFits(PackDef pack) => Phase switch
	{
		Phase.Spells => pack.Kind != PackKind.Relic && (pack.Zone == "" || IsOpen([pack.Zone])),
		Phase.Relics => pack.Kind != PackKind.Spell && (pack.Zone == "" || IsOpen([pack.Zone])),
		_ => false,
	};

	/// <summary>Set aside a full, distinct pack. Rerolls change only the counter, never what is in the pack.</summary>
	StockedPack? StockPack()
	{
		if (Phase == Phase.Forge)
			return null;

		var packs = content.Shop.Packs.Where(PackFits)
			.Select(p => (Pack: p, Pool: PackOffers(p)))
			.Where(p => p.Pool.Count >= p.Pack.Size).ToList();
		if (packs.Count == 0)
			return null;

		var held = HeldZones();
		bool Preferred(PackDef pack)
		{
			if (FightIndex == 0)
				return pack.Zone == "" && !pack.Rare;
			if (RewardKind == Reward.Rare && !Fight.Tableau.Boss)
				return pack.Rare;
			return held.Contains(pack.Zone);
		}
		var preferred = packs.Where(p => Preferred(p.Pack)).ToList();
		var from = preferred.Count > 0 ? preferred : packs;
		var (definition, pool) = from[random.NextBelow(from.Count)];
		var kind = Phase == Phase.Spells ? PackKind.Spell : PackKind.Relic;
		return new StockedPack(definition with { Kind = kind }, ZoneOffers(pool, definition.Size));
	}

	List<Offer> PackOffers(PackDef pack)
	{
		var pool = Phase == Phase.Spells ? SpellPool(pack.Zone) : RelicOffers(pack.Rare ? RareOnly : Plain, pack.Zone);
		return pool.Where(o => LastSeen(o) == 0).Select(Free).ToList();
	}
}
