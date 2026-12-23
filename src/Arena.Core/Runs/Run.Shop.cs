using Arena.Core.Content;

namespace Arena.Core.Runs;

public sealed partial class Run
{
	List<Offer?> cards = [];
	StockedPack? pack;
	int rerolls;

	/// <summary>The cards for sale; a sold one is null.</summary>
	public IReadOnlyList<Offer?> Cards => cards;

	/// <summary>The pack for sale this visit, until bought.</summary>
	public PackDef? Pack => Status == RunStatus.Shop ? pack?.Definition : null;

	/// <summary>The pack being opened, while <see cref="Status"/> is <see cref="RunStatus.Pack"/>.</summary>
	public PackDef? OpenedPack => Status == RunStatus.Pack ? pack?.Definition : null;

	/// <summary>The pact offered this visit, until taken.</summary>
	public PactDef? Pact { get; private set; }

	public bool Rested { get; private set; }

	public bool FreeReroll { get; private set; }

	/// <summary>Only paid rerolls raise the price during a visit.</summary>
	public int RerollCost => FreeReroll ? 0 : content.Shop.RerollPrice + rerolls * content.Shop.RerollStep;

	void OpenShop()
	{
		Status = RunStatus.Shop;
		rerolls = 0;
		Rested = false;
		Engraving = DrawEngraving(Fight.Tableau, FightIndex);
		returned = Reserved;
		DealCards();
		var shop = content.Shop;
		pack = StockPack();
		Pact = Phase == Phase.Forge && shop.Pacts.Count > 0 ? shop.Pacts[random.NextBelow(shop.Pacts.Count)] : null;
	}

	/// <summary>Buys a card of the shop (naming what it replaces if full).</summary>
	public void Buy(int index, int replace = -1)
	{
		if (!CanBuy(index))
			throw new InvalidOperationException("Not for sale, or too dear.");
		var card = cards[index]!;
		var vacated = VacatedCards(card, replace);
		var losesEngraving = VacatesEngraving(card, replace);
		Take(card, replace);
		if (losesEngraving)
			Engraving = null;
		foreach (var stale in vacated)
			cards[stale] = null;
		Gold -= card.Price;
		cards[index] = null;
	}

	public bool CanBuy(int index) =>
		Status == RunStatus.Shop && index >= 0 && index < cards.Count && cards[index] is { } card && card.Price <= Gold;

	public bool CanOpenPack => Pack is { } forSale && forSale.Price <= Gold;

	/// <summary>Buys the pack and opens it: pick one of its offers, or none.</summary>
	public void OpenPack()
	{
		if (!CanOpenPack)
			throw new InvalidOperationException("No pack, or too dear.");
		Gold -= Pack!.Price;
		Status = RunStatus.Pack;
	}

	IEnumerable<RelicDef> PactRelics() => RelicPool(Plain).Where(r => cards.All(c => c?.Relic != r));

	/// <summary>Check both the cost and the promised gain without consuming a draw.</summary>
	public bool CanTakePact => Status == RunStatus.Shop && Pact is { } p && Hp > p.Hp
		&& MaxHp - p.MaxHp >= ShopRules.PactMaxHpFloor && (p.Gain switch
		{
			Reward.None => true,
			Reward.Relic => relics.Count < content.Rules.MaxRelics && PactRelics().Any(),
			Reward.Upgrade => ShopRules.Upgrades.Offers > 0 && UpgradePool().Count > 0,
			_ => false,
		});

	/// <summary>Takes the pact: pays its cost, gets its gain.</summary>
	public void TakePact()
	{
		if (!CanTakePact)
			throw new InvalidOperationException("No pact to take.");
		var pact = Pact!;
		Pact = null;
		Hp -= pact.Hp;
		MaxHpLost += pact.MaxHp;
		enemyHpNext += pact.EnemyHp;
		Gold += pact.Gold;
		if (pact.Gain == Reward.Relic)
		{
			var pool = PactRelics().ToList();
			relics.Add(pool[random.NextBelow(pool.Count)]);
		}
		else if (pact.Gain == Reward.Upgrade)
			Take(UpgradeOffers().First(), -1);
		Hp = Math.Min(Hp, MaxHp);
	}

	public bool CanRest => Status == RunStatus.Shop && !Rested && Hp < MaxHp && Gold >= content.Shop.RestPrice;

	/// <summary>Pays gold to heal, once a visit.</summary>
	public void Rest()
	{
		if (!CanRest)
			throw new InvalidOperationException("No rest now.");
		Gold -= content.Shop.RestPrice;
		Hp = Math.Min(MaxHp, Hp + content.Shop.RestHeal);
		Rested = true;
	}

	public bool CanReroll => Status == RunStatus.Shop && Gold >= RerollCost && FreshSlots > 0 && HasStock();

	// Being able to pay for a reroll must not mean paying for the same shelf in a different order.
	bool HasStock() => Phase switch
	{
		Phase.Spells => ForSale(SpellPool()).Any(o => !cards.Contains(o)),
		Phase.Relics => ForSale(RelicOffers(Plain)).Any(o => !cards.Contains(o)),
		_ => ShopRules.Upgrades.Offers > 0 && UpgradePool().Any(u => cards.All(c => c?.Upgrade != u)),
	};

	/// <summary>Pays gold for new cards; each reroll of the visit costs more.</summary>
	public void Reroll()
	{
		if (!CanReroll)
			throw new InvalidOperationException("No reroll now.");
		Gold -= RerollCost;
		if (FreeReroll)
			FreeReroll = false;
		else
			rerolls++;
		DealCards();
	}

	/// <summary>Leaves the shop: the doors to the next fight, or the next fight.</summary>
	public void Leave()
	{
		if (Status != RunStatus.Shop)
			throw new InvalidOperationException("Not in the shop.");
		if (Reserved is { } held && IsLastChance(held))
			Reserved = null;
		returned = null;
		cards = [];
		pack = null;
		Pact = null;
		FreeReroll = false;
		Engraving = null;
		FightIndex++;
		var doors = route.DoorsAt(FightIndex);
		if (doors.Count == 1)
			StartFight(doors[0]);
		else
			Status = RunStatus.Doors;
	}

	/// <summary>
	/// Fresh cards follow the visit's kind. A reservation occupies one place even across phases.
	/// </summary>
	void DealCards()
	{
		var count = FreshSlots;
		var picks = new List<Offer>();
		switch (Phase)
		{
			case Phase.Spells:
				picks.AddRange(ZoneOffers(ForSale(SpellPool()), count));
				break;
			case Phase.Relics:
				if (count > 0 && random.NextBelow(content.Shop.Rarity.RareOdds) == 0)
					picks.AddRange(ZoneOffers(ForSale(RelicOffers(RareOnly)).Where(o => LastSeen(o) == 0), 1));
				picks.AddRange(ZoneOffers(ForSale(RelicOffers(Plain)), count - picks.Count, picks));
				break;
			default:
				picks.AddRange(UpgradeOffers().Take(count).Select(o => o with { Price = content.Shop.UpgradePrice }));
				break;
		}
		if (Reserved is { } held)
		{
			var slot = cards.IndexOf(held);
			picks.Insert(slot < 0 ? picks.Count : Math.Min(slot, picks.Count), held);
		}
		cards = [.. picks];
		Remember(picks);
	}
}
