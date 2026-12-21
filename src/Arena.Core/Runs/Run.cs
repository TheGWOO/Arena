using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Random;

namespace Arena.Core.Runs;

public enum RunStatus
{
	/// <summary>A fight is on: play it through <see cref="Run.Fight"/>.</summary>
	Fighting,

	/// <summary>A fight was won: take one of <see cref="Run.Offers"/> for free, or skip.</summary>
	Reward,

	/// <summary>The shop: buy, open a pack, take the pact, rest, reroll, then leave.</summary>
	Shop,

	/// <summary>A pack is open: take one of <see cref="Run.Offers"/>, or none.</summary>
	Pack,

	/// <summary>Between two fights: pick the next one among <see cref="Run.Doors"/>.</summary>
	Path,

	Won,
	Lost,
}

/// <summary>How a spell can be improved.</summary>
public enum UpgradeKind
{
	/// <summary>+Base (a share of the spell's Base, <see cref="UpgradeRules"/>).</summary>
	Base,

	/// <summary>One AP cheaper (never below 1).</summary>
	Cost,

	/// <summary>Once more per turn.</summary>
	Uses,

	/// <summary>One cell further (ranged spells).</summary>
	Range,

	/// <summary>Pushes or pulls one cell further.</summary>
	Amount,
}

/// <summary>An improvement of the spell in one slot of the bar.</summary>
public sealed record SpellUpgrade(int Slot, UpgradeKind Kind, int Amount);

/// <summary>The bar's slots and the relics (by index) that share an archetype with an offer.</summary>
public sealed record BuildEcho(IReadOnlyList<int> Slots, IReadOnlyList<int> Relics);

/// <summary>One thing offered: a spell for the bar, a relic, or an upgrade of a spell held; free, or at a price in gold.</summary>
public sealed record Offer(SpellDef? Spell, RelicDef? Relic, SpellUpgrade? Upgrade = null, int Price = 0)
{
	public string Id => Spell?.Id ?? Relic!.Id;
	public string Name => Spell?.Name ?? Relic!.Name;
	public string Text => Spell?.Text ?? Relic!.Text;
	public IReadOnlyList<string> Zones => Spell?.Zones ?? Relic!.Zones;
	public bool IsSpell => Upgrade is null && Spell is not null;
	public bool IsRelic => Relic is not null;
}

/// <summary>
/// A run: the steps of <c>run.json</c> in order, each fight picked among its step's doors, HP carried over. After each
/// won fight: a free pick of the door's kind (or skip), then the shop (docs/design/mechanics.md §7). Deterministic from
/// its seed and the player's choices.
/// </summary>
public sealed class Run
{
	readonly GameContent content;
	readonly Pcg32 random;
	readonly List<SpellDef> bar;
	readonly List<RelicDef> relics;
	List<Offer> offers = [];
	List<Offer?> cards = [];
	TableauDef tableau = null!;
	int enemyHpNext;
	int rerolls;

	Run(GameContent content, ulong seed, HeroDef hero)
	{
		this.content = content;
		Seed = seed;
		Hero = hero;
		random = new Pcg32(seed, stream: 7);
		bar = hero.Bar.Select(id => content.Spells[id]).ToList();
		relics = [];
		Hp = hero.Hp;
		Gold = content.Shop.GoldStart;
	}

	public ulong Seed { get; }
	public HeroDef Hero { get; }
	public IReadOnlyList<SpellDef> Bar => bar;
	public IReadOnlyList<RelicDef> Relics => relics;
	public int Hp { get; private set; }
	public int Gold { get; private set; }

	/// <summary>Max HP given up to pacts.</summary>
	public int MaxHpLost { get; private set; }

	/// <summary>The best turn's total of the run, across its fights.</summary>
	public long BestTurn { get; private set; }

	/// <summary>The gold the last won fight gave, and whether it was won without losing HP.</summary>
	public int LastGold { get; private set; }
	public bool LastClean { get; private set; }

	/// <summary>The step of the run the current (or next) fight belongs to, from 0.</summary>
	public int FightIndex { get; private set; }

	public int FightCount => content.Run.Steps.Count;
	public RunStatus Status { get; private set; }
	public Fight Fight { get; private set; } = null!;
	public IReadOnlyList<Offer> Offers => offers;

	/// <summary>The fights the next step offers, while <see cref="Status"/> is <see cref="RunStatus.Path"/>.</summary>
	public IReadOnlyList<TableauDef> Doors =>
		Status == RunStatus.Path ? content.Run.Steps[FightIndex].Select(content.Tableau).ToList() : [];

	/// <summary>The kind of reward the current free offers are: the won tableau's (spell, relic or upgrade).</summary>
	public Reward RewardKind => tableau.Reward;

	// ---- The shop ----

	/// <summary>The cards for sale; a sold one is null.</summary>
	public IReadOnlyList<Offer?> Cards => cards;

	/// <summary>The pack for sale this visit, until bought.</summary>
	public PackDef? Pack { get; private set; }

	/// <summary>The pack being opened, while <see cref="Status"/> is <see cref="RunStatus.Pack"/>.</summary>
	public PackDef? OpenedPack { get; private set; }

	/// <summary>The pact offered this visit, until taken.</summary>
	public PactDef? Pact { get; private set; }

	public bool Rested { get; private set; }

	/// <summary>What the next reroll costs: it rises with each reroll of the visit.</summary>
	public int RerollCost => content.Shop.RerollPrice + rerolls * content.Shop.RerollStep;

	public ShopDef ShopRules => content.Shop;

	public Loadout Loadout => new(Hero, bar.ToList(), relics.ToList(), Hp, MaxHpLost);

	public int MaxHp => Loadout.MaxHp;

	/// <summary>Starts a run on its first step (or another, for playtests), on that step's first door.</summary>
	public static Run Start(GameContent content, ulong seed, int startAt = 0)
	{
		var run = new Run(content, seed, content.Heroes[0]) { FightIndex = startAt };
		run.StartFight(content.Tableau(content.Run.Steps[startAt][0]));
		return run;
	}

	void StartFight(TableauDef next)
	{
		tableau = next;
		Status = RunStatus.Fighting;
		var board = enemyHpNext == 0 ? tableau : tableau with { HpPercent = tableau.HpPercent * (100 + enemyHpNext) / 100 };
		Fight = Fight.Start(content, board, Loadout);
	}

	/// <summary>Restarts the current fight from its first turn, with the HP the run had when it began.</summary>
	public void RetryFight()
	{
		if (Status == RunStatus.Fighting)
			Fight = Fight.Start(content, Fight.Tableau, Loadout);
	}

	/// <summary>
	/// Gives the hero a spell or a relic of the content by its id, then restarts the current fight with it: a
	/// playtest shortcut (the game's <c>--kit</c> option), not a reward. Unknown or already held ids are ignored.
	/// </summary>
	public bool Grant(string id)
	{
		if (content.Spells.TryGetValue(id, out var spell) && bar.All(s => s.Id != id) && bar.Count < content.Rules.MaxSpells)
			bar.Add(spell);
		else if (content.Relics.TryGetValue(id, out var relic) && !relics.Contains(relic))
			relics.Add(relic);
		else
			return false;
		Hp = Math.Min(Math.Max(Hp, 1), MaxHp);
		if (Status == RunStatus.Fighting)
			RetryFight();
		return true;
	}

	/// <summary>Call once the fight is over: carries the HP, pays the gold, then offers the reward, or ends the run.</summary>
	public void FinishFight()
	{
		if (Status != RunStatus.Fighting || Fight.Status == FightStatus.Playing)
			throw new InvalidOperationException("The fight is not over.");
		BestTurn = Math.Max(BestTurn, Fight.BestTurn);
		if (Fight.Status == FightStatus.Lost)
		{
			Hp = 0;
			Status = RunStatus.Lost;
			return;
		}
		LastClean = Fight.Hp >= Hp;
		LastGold = content.Shop.GoldPerFight + (LastClean ? content.Shop.GoldClean : 0);
		Gold += LastGold;
		Hp = Math.Min(MaxHp, Fight.Hp + content.Rules.HealAfterFight);
		enemyHpNext = 0;
		if (FightIndex == FightCount - 1)
		{
			Status = RunStatus.Won;
			return;
		}
		Status = RunStatus.Reward;
		offers = MakeOffers();
		if (offers.Count == 0)
			OpenShop();
	}

	/// <summary>Whether taking this offer needs a spell or a relic given up: the bar or the relic slots are full.</summary>
	public bool NeedsReplace(Offer offer) =>
		offer.IsSpell && bar.Count >= content.Rules.MaxSpells || offer.IsRelic && relics.Count >= content.Rules.MaxRelics;

	/// <summary>
	/// Takes one of the free offers (after a fight, or from a pack). When the bar or the relic slots are full,
	/// <paramref name="replace"/> names the spell or relic it replaces.
	/// </summary>
	public void Choose(int index, int replace = -1)
	{
		if (Status is not (RunStatus.Reward or RunStatus.Pack) || index < 0 || index >= offers.Count)
			throw new InvalidOperationException("No such offer.");
		Take(offers[index], replace);
		AfterPick();
	}

	/// <summary>Takes nothing from the free offers or the open pack: no cost.</summary>
	public void Skip()
	{
		if (Status is not (RunStatus.Reward or RunStatus.Pack))
			throw new InvalidOperationException("Nothing to skip.");
		AfterPick();
	}

	void AfterPick()
	{
		offers = [];
		if (Status == RunStatus.Pack)
		{
			OpenedPack = null;
			Status = RunStatus.Shop;
		}
		else
			OpenShop();
	}

	/// <summary>
	/// The build as it would be with this offer taken (replacing <paramref name="replace"/> when full): what a choice
	/// previews, stats before → after (docs/design/mechanics.md §7, « The build during a choice »).
	/// </summary>
	public Loadout LoadoutWith(Offer offer, int replace = -1)
	{
		var newBar = bar.ToList();
		var newRelics = relics.ToList();
		if (offer.Upgrade is { } upgrade)
			newBar[upgrade.Slot] = Upgraded(newBar[upgrade.Slot], upgrade);
		else if (offer.Spell is { } spell)
			Preview(newBar, spell, replace, content.Rules.MaxSpells);
		else
			Preview(newRelics, offer.Relic!, replace, content.Rules.MaxRelics);
		var loadout = new Loadout(Hero, newBar, newRelics, Hp, MaxHpLost);
		return loadout with { Hp = Math.Min(Hp, loadout.MaxHp) };
	}

	static void Preview<T>(List<T> list, T item, int replace, int max)
	{
		if (list.Count < max)
			list.Add(item);
		else if (replace >= 0 && replace < list.Count)
			list[replace] = item;
	}

	/// <summary>
	/// What in the build shares an archetype with this offer: the bar's slots and the relics that light up in the
	/// archetype's colour when the offer is hovered. An upgrade echoes its own slot.
	/// </summary>
	public BuildEcho Echo(Offer offer)
	{
		var zones = offer.Zones;
		bool Shares(IReadOnlyList<string> other) => other.Any(zones.Contains);
		var slots = Enumerable.Range(0, bar.Count)
			.Where(i => offer.Upgrade?.Slot == i || offer.Upgrade is null && Shares(bar[i].Zones) && bar[i].Id != offer.Id)
			.ToList();
		var held = Enumerable.Range(0, relics.Count).Where(i => Shares(relics[i].Zones)).ToList();
		return new BuildEcho(slots, held);
	}

	void Take(Offer offer, int replace)
	{
		if (offer.Upgrade is { } upgrade)
			bar[upgrade.Slot] = Upgraded(bar[upgrade.Slot], upgrade);
		else if (offer.Spell is { } spell)
			Put(bar, spell, replace);
		else
			Put(relics, offer.Relic!, replace);
		Hp = Math.Min(Hp, MaxHp);
	}

	void Put<T>(List<T> list, T item, int replace)
	{
		var max = item is SpellDef ? content.Rules.MaxSpells : content.Rules.MaxRelics;
		if (list.Count < max)
			list.Add(item);
		else if (replace >= 0 && replace < list.Count)
			list[replace] = item;
		else
			throw new InvalidOperationException("Full: name what it replaces.");
	}

	// ---- The shop ----

	void OpenShop()
	{
		Status = RunStatus.Shop;
		rerolls = 0;
		Rested = false;
		cards = ShopCards();
		var shop = content.Shop;
		Pack = shop.Packs.Count > 0 ? shop.Packs[random.NextBelow(shop.Packs.Count)] : null;
		Pact = shop.Pacts.Count > 0 ? shop.Pacts[random.NextBelow(shop.Pacts.Count)] : null;
	}

	/// <summary>Buys a card of the shop (naming what it replaces if full).</summary>
	public void Buy(int index, int replace = -1)
	{
		if (!CanBuy(index))
			throw new InvalidOperationException("Not for sale, or too dear.");
		var card = cards[index]!;
		Take(card, replace);
		Gold -= card.Price;
		cards[index] = null;
	}

	public bool CanBuy(int index) =>
		Status == RunStatus.Shop && index >= 0 && index < cards.Count && cards[index] is { } card && card.Price <= Gold;

	public bool CanOpenPack => Status == RunStatus.Shop && Pack is { } pack && pack.Price <= Gold;

	/// <summary>Buys the pack and opens it: pick one of its offers, or none.</summary>
	public void OpenPack()
	{
		if (!CanOpenPack)
			throw new InvalidOperationException("No pack, or too dear.");
		var pack = Pack!;
		Gold -= pack.Price;
		Pack = null;
		OpenedPack = pack;
		offers = PackOffers(pack);
		Status = offers.Count > 0 ? RunStatus.Pack : RunStatus.Shop;
	}

	/// <summary>Whether the pact can be taken: it must leave the hero alive, with some max HP.</summary>
	public bool CanTakePact => Status == RunStatus.Shop && Pact is { } p && Hp > p.Hp && MaxHp - p.MaxHp >= content.Shop.PactMaxHpFloor
		&& (p.Gain != Reward.Relic || relics.Count < content.Rules.MaxRelics && RelicPool(rare: false).Any());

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
			var pool = RelicPool(rare: false).ToList();
			relics.Add(pool[random.NextBelow(pool.Count)]);
		}
		else if (pact.Gain == Reward.Upgrade && UpgradeOffers().FirstOrDefault() is { } upgrade)
			Take(upgrade, -1);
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

	public bool CanReroll => Status == RunStatus.Shop && Gold >= RerollCost;

	/// <summary>Pays gold for new cards; each reroll of the visit costs more.</summary>
	public void Reroll()
	{
		if (!CanReroll)
			throw new InvalidOperationException("No reroll now.");
		Gold -= RerollCost;
		rerolls++;
		cards = ShopCards();
	}

	/// <summary>Leaves the shop: the doors to the next fight, or the next fight.</summary>
	public void Leave()
	{
		if (Status != RunStatus.Shop)
			throw new InvalidOperationException("Not in the shop.");
		cards = [];
		Pack = null;
		Pact = null;
		FightIndex++;
		var doors = content.Run.Steps[FightIndex];
		if (doors.Count == 1)
			StartFight(content.Tableau(doors[0]));
		else
			Status = RunStatus.Path;
	}

	/// <summary>Picks the next fight among the step's doors.</summary>
	public void ChooseDoor(int index)
	{
		var doors = Doors;
		if (index < 0 || index >= doors.Count)
			throw new InvalidOperationException("No such door.");
		StartFight(doors[index]);
	}

	/// <summary>The spell with one upgrade applied.</summary>
	public static SpellDef Upgraded(SpellDef spell, SpellUpgrade upgrade) => upgrade.Kind switch
	{
		UpgradeKind.Base => spell with { Base = spell.Base + upgrade.Amount },
		UpgradeKind.Cost => spell with { Cost = Math.Max(1, spell.Cost - upgrade.Amount) },
		UpgradeKind.Uses => spell with { Uses = spell.Uses + upgrade.Amount },
		UpgradeKind.Range => spell with { RangeMax = spell.RangeMax + upgrade.Amount },
		_ => spell with { Amount = spell.Amount + upgrade.Amount },
	};

	// ---- What is offered ----

	IEnumerable<Offer> SpellPool(string zone = "") => content.Spells.Values
		.Where(s => bar.All(held => held.Id != s.Id) && (zone == "" || s.Zones.Contains(zone)))
		.Select(s => new Offer(s, null, Price: content.Shop.SpellPrice));

	IEnumerable<RelicDef> RelicPool(bool rare, string zone = "") => content.Relics.Values
		.Where(r => !relics.Contains(r) && r.Rare == rare && (zone == "" || r.Zones.Contains(zone)));

	IEnumerable<Offer> RelicOffers(bool rare, string zone = "") => RelicPool(rare, zone)
		.Select(r => new Offer(null, r, Price: r.Rare ? content.Shop.RarePrice : content.Shop.RelicPrice));

	/// <summary>The free loot after a win, of the kind the door promised.</summary>
	List<Offer> MakeOffers() => RewardKind switch
	{
		Reward.Upgrade => UpgradeOffers(),
		Reward.Spell => ZoneOffers(SpellPool().Select(o => o with { Price = 0 }), content.Shop.LootSize),
		Reward.Relic => ZoneOffers(RelicOffers(rare: false).Select(o => o with { Price = 0 }), content.Shop.LootSize),
		_ => [],
	};

	/// <summary>The shop's cards: a spell, a relic (sometimes a rare one), then either.</summary>
	List<Offer?> ShopCards()
	{
		var count = content.Shop.Cards;
		var picks = new List<Offer>();
		if (count > 0)
			picks.AddRange(ZoneOffers(SpellPool(), 1));
		if (count > 1)
		{
			var rare = random.NextBelow(content.Shop.RareOdds) == 0 && RelicPool(rare: true).Any();
			picks.AddRange(ZoneOffers(RelicOffers(rare), 1, picks));
		}
		if (count > 2)
			picks.AddRange(ZoneOffers(SpellPool().Concat(RelicOffers(rare: false)), count - 2, picks));
		return picks.Cast<Offer?>().ToList();
	}

	List<Offer> PackOffers(PackDef pack)
	{
		IEnumerable<Offer> pool = pack.Kind switch
		{
			PackKind.Spell => SpellPool(pack.Zone),
			PackKind.Relic => RelicOffers(pack.Rare, pack.Zone),
			_ => SpellPool(pack.Zone).Concat(RelicOffers(pack.Rare, pack.Zone)),
		};
		return ZoneOffers(pool.Select(o => o with { Price = 0 }), pack.Size);
	}

	/// <summary>
	/// Offers not already held: the first shares a zone with what the hero holds, the second comes from a zone the hero
	/// has none of, the rest are free (docs/design/mechanics.md §6). Missing kinds fall back to any.
	/// </summary>
	List<Offer> ZoneOffers(IEnumerable<Offer> candidates, int count, IReadOnlyList<Offer>? taken = null)
	{
		var pool = candidates.DistinctBy(o => o.Id).OrderBy(o => o.Id, StringComparer.Ordinal)
			.Where(o => taken is null || taken.All(t => t.Id != o.Id)).ToList();
		var held = bar.SelectMany(s => s.Zones).Concat(relics.SelectMany(r => r.Zones)).ToHashSet();
		// The starting kit spans zones: it only counts once a reward has been taken.
		if (bar.Count == Hero.Bar.Count && relics.Count == 0)
			held.Clear();

		var picks = new List<Offer>();
		void Pick(Func<Offer, bool> wanted)
		{
			var choices = pool.Where(o => !picks.Contains(o) && wanted(o)).ToList();
			if (choices.Count == 0)
				choices = pool.Where(o => !picks.Contains(o)).ToList();
			if (choices.Count > 0)
				picks.Add(choices[random.NextBelow(choices.Count)]);
		}
		for (var i = 0; i < count; i++)
		{
			if (i == 0)
				Pick(o => held.Count == 0 || o.Zones.Any(held.Contains));
			else if (i == 1)
				Pick(o => !o.Zones.Any(held.Contains) && o.Zones.All(z => picks.All(p => !p.Zones.Contains(z))));
			else
				Pick(_ => true);
		}
		return picks;
	}

	/// <summary>Upgrades of the spells held, on different spells while there are enough (<see cref="UpgradeRules"/>).</summary>
	List<Offer> UpgradeOffers()
	{
		var rules = content.Shop.Upgrades;
		var pool = new List<SpellUpgrade>();
		for (var slot = 0; slot < bar.Count; slot++)
		{
			var s = bar[slot];
			if (s.Base > 0)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Base, Math.Max(rules.BaseMin, s.Base * rules.BasePercent / 100)));
			if (s.Cost > 1)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Cost, 1));
			if (!s.Unlimited && s.Uses < rules.MaxUses)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Uses, 1));
			if (s.RangeBoostable && s.RangeMax < rules.MaxRange)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Range, 1));
			if (s.Effect is SpellEffect.Push or SpellEffect.Pull)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Amount, 1));
		}
		var picks = new List<SpellUpgrade>();
		while (picks.Count < rules.Offers && pool.Count > 0)
		{
			var fresh = pool.Where(u => picks.All(p => p.Slot != u.Slot)).ToList();
			var from = fresh.Count > 0 ? fresh : pool;
			var pick = from[random.NextBelow(from.Count)];
			picks.Add(pick);
			pool.Remove(pick);
		}
		return picks.Select(u => new Offer(bar[u.Slot], null, u)).ToList();
	}
}
