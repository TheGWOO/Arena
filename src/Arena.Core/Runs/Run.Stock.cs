using Arena.Core.Content;

namespace Arena.Core.Runs;

// The loot, counter and sealed pack share one visit's stock (docs/design/pool.md §11).
public sealed partial class Run
{
	readonly Dictionary<(string Id, UpgradeKind? Kind), int> seen = [];
	int batch;
	List<Offer> packContents = [];
	HashSet<string> lastSpellVisit = [];

	void Remember(IEnumerable<Offer> shown)
	{
		batch++;
		foreach (var offer in shown)
			seen[(offer.Id, offer.Upgrade?.Kind)] = batch;
	}

	int LastSeen(Offer offer) => seen.GetValueOrDefault((offer.Id, offer.Upgrade?.Kind));

	IEnumerable<Offer> ForSale(IEnumerable<Offer> pool) =>
		pool.Where(o => !IsReserved(o) && packContents.All(p => p.Id != o.Id));

	/// <summary>Only draw an impact blast if the hero can push into an obstacle on every immediate route.</summary>
	bool CanBlastObstacles()
	{
		var effects = relics.SelectMany(r => r.Effects).ToList();
		var push = bar.Any(s => s.Effect == SpellEffect.Push)
			|| effects.Any(e => e.Kind == EffectKind.RangedPush) && bar.Any(s => s.TakesRecoil && HasSource(Needs(s)));
		if (!push && !effects.Any(e => e.Kind == EffectKind.BlastPush))
			return false;

		var laysRock = bar.Any(s => s.Effect == SpellEffect.PlaceRock)
			|| effects.Any(e => e is { Kind: EffectKind.On, Do: TriggerAction.PlaceRock });
		var bomb = bar.Any(s => s.Effect == SpellEffect.PlaceBomb || s is { Effect: SpellEffect.Burst, Aim: Aim.Empty });
		var burst = bar.Any(s => s is { Effect: SpellEffect.Burst, Aim: Aim.Rock });
		return NextDoors is { Count: > 0 } doors && doors.All(CanUseOn);

		bool CanUseOn(TableauDef door)
		{
			var rock = laysRock || door.Layout.Any(row => row.Contains(GameContent.Rock));
			if (!rock && !door.Layout.Any(row => row.Contains(GameContent.Crate)))
				return false;
			return push || bomb || rock && burst
				|| door.Layout.Any(row => row.Any(glyph => content.EnemyByGlyph(glyph)?.Has(Quirk.Explodes) == true));
		}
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

		var fresh = options.Where(o => !lastSpellVisit.Contains(o.Id)).ToList();
		var pick = Weighted(fresh.Count > 0 ? fresh : options);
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

	/// <summary>Set aside a full, distinct pack. Rerolls change only the counter, never what is in the pack.</summary>
	void StockPack()
	{
		Pack = null;
		if (Phase == Phase.Forge)
			return;

		var packs = content.Shop.Packs.Where(PackFits)
			.Select(p => (Pack: p, Pool: PackOffers(p)))
			.Where(p => p.Pool.Count >= p.Pack.Size).ToList();
		if (packs.Count == 0)
			return;

		var held = HeldZones();
		bool Preferred(PackDef pack)
		{
			if (FightIndex == 0)
				return pack.Zone == "" && !pack.Rare;
			if (RewardKind == Reward.Rare && !tableau.Boss)
				return pack.Rare;
			return held.Contains(pack.Zone);
		}
		var preferred = packs.Where(p => Preferred(p.Pack)).ToList();
		var from = preferred.Count > 0 ? preferred : packs;
		var (pack, pool) = from[random.NextBelow(from.Count)];
		Pack = pack with { Kind = Phase == Phase.Spells ? PackKind.Spell : PackKind.Relic };
		packContents = ZoneOffers(pool, pack.Size);
	}

	List<Offer> PackOffers(PackDef pack)
	{
		var pool = Phase == Phase.Spells ? SpellPool(pack.Zone) : RelicOffers(pack.Rare ? RareOnly : Plain, pack.Zone);
		return pool.Where(o => LastSeen(o) == 0).Select(Free).ToList();
	}
}
