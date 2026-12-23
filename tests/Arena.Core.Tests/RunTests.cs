using Arena.Core.Content;
using Arena.Core.Runs;
using static Arena.Core.Tests.TestRuns;

namespace Arena.Core.Tests;

/// <summary>The run (docs/design/climb.md): fights in order, HP carried, a free pick, then the shop.</summary>
public class RunTests
{
	static Run WonFirstFight(ulong seed)
	{
		var run = Run.Start(Shipped, seed);
		run.Win();
		return run;
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[InlineData(2)]
	public void The_clean_bonus_uses_the_balance_before_healing(int payments)
	{
		var run = Run.Start(Shipped, 1);
		var spells = new[] { "saignee", "rage" }.Take(payments).ToArray();
		var start = run.Hp;
		var slot = run.Bar.Count;
		foreach (var spell in spells)
			Assert.True(run.Grant(spell));
		for (var i = 0; i < payments; i++)
			run.Fight.Cast(slot + i, run.Fight.Hero);
		var wounded = run.Fight.Hp;
		Assert.Equal(start - spells.Sum(id => Shipped.Spells[id].Amount), wounded);

		run.Win();

		var gold = Shipped.Shop.GoldPerFight + (payments == 0 ? Shipped.Shop.GoldClean : 0);
		Assert.Equal(payments == 0, run.LastClean);
		Assert.Equal((gold, Shipped.Shop.GoldStart + gold), (run.LastGold, run.Gold));
		run.Skip();
		run.Leave();
		run.ChooseDoor(0);
		Assert.Equal(Math.Min(start, wounded + Shipped.Rules.HealAfterFight), run.Fight.Hp);
	}

	[Theory]
	[InlineData(false, false)]
	[InlineData(false, true)]
	[InlineData(true, false)]
	[InlineData(true, true)]
	public void Victory_tokens_account_for_the_entire_payment(bool boss, bool clean)
	{
		var shop = Shipped.Shop with { GoldPerFight = 4, GoldBoss = 9, GoldClean = 2 };
		var run = Run.Start(WithShop(shop), 1, startAt: boss ? Run.StageStart(Shipped, 1) - 1 : 0);
		if (!clean)
		{
			Assert.True(run.Grant("saignee"));
			run.Fight.Cast(run.Bar.Count - 1, run.Fight.Hero);
		}
		var before = run.Gold;
		run.Win();

		Assert.Equal(boss ? 9 : 4, run.LastPayout.Win);
		Assert.Equal(clean ? 2 : 0, run.LastPayout.Bonus);
		Assert.Equal(run.Gold - before, run.LastPayout.Win + run.LastPayout.Bonus);
	}

	[Fact]
	public void Skipping_the_reward_costs_nothing_and_opens_the_shop()
	{
		var run = WonFirstFight(2);
		var (hp, gold, bar) = (run.Hp, run.Gold, run.Bar.Count);

		run.Skip();

		Assert.Equal((RunStatus.Shop, hp, gold, bar), (run.Status, run.Hp, run.Gold, run.Bar.Count));
		Assert.Equal(Shipped.Shop.Cards, run.Cards.Count);
	}

	[Fact]
	public void Granting_adds_a_spell_or_a_relic_and_restarts_the_fight_with_it()
	{
		var run = Run.Start(Shipped, 1);

		Assert.True(run.Grant("bombe"));
		Assert.True(run.Grant("fievre"));
		Assert.False(run.Grant("bombe"));
		Assert.False(run.Grant("nothing"));

		Assert.Contains(run.Fight.Bar, s => s.Id == "bombe");
		Assert.Equal(Shipped.Heroes[0].ActionPoints + 1, run.Fight.ActionPoints);
		Assert.Equal(run.MaxHp, run.Fight.Hp);
	}

	[Fact]
	public void Choosing_adds_the_offer_then_the_shop_then_the_doors()
	{
		var run = WonFirstFight(3);
		var offer = run.Offers[0];

		run.Choose(0);
		Assert.Equal(RunStatus.Shop, run.Status);
		run.Leave();

		Assert.Equal((1, RunStatus.Doors), (run.FightIndex, run.Status));
		run.ChooseDoor(0);
		Assert.Equal(RunStatus.Fighting, run.Status);
		Assert.Contains(run.Fight.Bar, s => s.Id == offer.Id);
	}

	[Fact]
	public void A_spell_taken_with_a_full_bar_replaces_the_one_named()
	{
		var run = WonFirstFight(3);
		foreach (var id in new[] { "estoc", "poussee", "grappin" })
			run.Grant(id);
		Assert.Equal(Shipped.Rules.MaxSpells, run.Bar.Count);
		var offer = run.Offers.First(o => run.Bar.All(s => s.Id != o.Id));
		var index = run.Offers.ToList().IndexOf(offer);

		Assert.True(run.NeedsReplace(offer));
		Assert.Throws<InvalidOperationException>(() => run.Choose(index));
		run.Choose(index, replace: 1);

		Assert.Equal(offer.Id, run.Bar[1].Id);
		Assert.Equal(Shipped.Rules.MaxSpells, run.Bar.Count);
	}

	[Theory]
	[InlineData(CardPrice)]
	[InlineData(2 * CardPrice)]
	public void Buying_spends_gold_and_delivers_the_spell_only_once(int gold)
	{
		var run = Visit(gold);
		var card = Assert.IsType<Offer>(run.Cards[0]);
		Assert.Equal(CardPrice, card.Price);
		var bar = run.Bar.Append(card.Spell!).ToArray();
		Assert.True(run.CanBuy(0));

		run.Buy(0);

		Assert.Null(run.Cards[0]);
		Assert.False(run.CanBuy(0));
		Assert.Throws<InvalidOperationException>(() => run.Buy(0));
		Assert.Equal(gold - CardPrice, run.Gold);
		Assert.Equal(bar, run.Bar);
	}

	[Fact]
	public void One_gold_short_keeps_the_card_on_the_counter()
	{
		var run = Visit(CardPrice - 1);
		var card = Assert.IsType<Offer>(run.Cards[0]);
		Assert.Equal(CardPrice, card.Price);
		var bar = run.Bar.ToArray();

		Assert.False(run.CanBuy(0));
		Assert.Throws<InvalidOperationException>(() => run.Buy(0));

		Assert.Same(card, run.Cards[0]);
		Assert.Equal(CardPrice - 1, run.Gold);
		Assert.Equal(bar, run.Bar);
	}

	[Fact]
	public void Each_reroll_of_a_visit_costs_more()
	{
		var run = Visit(2 * Shipped.Shop.RerollPrice + Shipped.Shop.RerollStep);
		var (gold, first) = (run.Gold, run.RerollCost);

		run.Reroll();
		var second = run.RerollCost;
		run.Reroll();

		Assert.Equal(first + Shipped.Shop.RerollStep, second);
		Assert.Equal(gold - first - second, run.Gold);
	}

	// Set the purse independently of combat, and use a single forge pact to inflict a known wound.
	const int CardPrice = 7, PackPrice = 5, RestPrice = 4, Heal = 10;

	static Run Visit(int gold, int wound = 0, PactDef? pact = null)
	{
		var shop = Shipped.Shop with
		{
			GoldStart = gold, GoldPerFight = 0, GoldClean = 0, RestPrice = RestPrice, RestHeal = Heal,
			SpellPrice = CardPrice, Rarity = Shipped.Shop.Rarity with { UncommonPrice = 0, RarePrice = 0 },
			Packs = [new PackDef("test", "Test", PackPrice, PackKind.Spell, "choc", 2)],
			Pacts = [pact ?? new PactDef("test", "Test", wound, 0, 0, 0, Reward.None)],
		};
		var run = Run.Start(WithShop(shop), 7, startAt: wound > 0 || pact is not null ? 1 : 0);
		run.Win();
		run.Skip();
		Assert.Equal(RunStatus.Shop, run.Status);
		if (wound > 0)
		{
			Assert.True(run.CanTakePact);
			run.TakePact();
		}
		Assert.Equal((gold, wound), (run.Gold, run.MaxHp - run.Hp));
		return run;
	}

	[Theory]
	[InlineData(PackPrice)]
	[InlineData(PackPrice + 2)]
	public void Opening_a_pack_charges_its_price_even_if_the_pick_is_skipped(int gold)
	{
		var run = Visit(gold);
		var pack = Assert.IsType<PackDef>(run.Pack);
		Assert.Equal(PackPrice, pack.Price);
		Assert.Empty(run.Offers);
		Assert.True(run.CanOpenPack);

		run.OpenPack();

		Assert.Equal((RunStatus.Pack, gold - PackPrice), (run.Status, run.Gold));
		Assert.Null(run.Pack);
		Assert.Equal(pack, run.OpenedPack);
		Assert.Equal(2, run.Offers.Count);
		Assert.All(run.Offers, o => Assert.Contains("choc", o.Zones));
		run.Skip();
		Assert.Equal((RunStatus.Shop, gold - PackPrice), (run.Status, run.Gold));
		Assert.Null(run.Pack);
		Assert.Null(run.OpenedPack);
		Assert.Empty(run.Offers);
	}

	[Fact]
	public void One_gold_short_leaves_the_pack_sealed()
	{
		var run = Visit(PackPrice - 1);
		var pack = Assert.IsType<PackDef>(run.Pack);
		Assert.Equal(PackPrice, pack.Price);
		Assert.False(run.CanOpenPack);

		Assert.Throws<InvalidOperationException>(run.OpenPack);

		Assert.Equal((RunStatus.Shop, PackPrice - 1), (run.Status, run.Gold));
		Assert.Equal(pack, run.Pack);
		Assert.Null(run.OpenedPack);
		Assert.Empty(run.Offers);
	}

	[Fact]
	public void An_upgrade_pact_cannot_charge_for_an_empty_draw()
	{
		var shop = Shipped.Shop with
		{
			Pacts = [new PactDef("test", "Test", 0, 6, 0, 0, Reward.Upgrade)],
			Upgrades = Shipped.Shop.Upgrades with { Offers = 0 },
		};
		var run = Run.Start(WithShop(shop), 1, startAt: 1);
		run.Win();
		Assert.Equal(RunStatus.Shop, run.Status);
		var before = (run.MaxHp, run.Hp, run.Pact);
		Assert.NotNull(run.Pact);
		Assert.False(run.CanTakePact);
		Assert.Throws<InvalidOperationException>(run.TakePact);
		Assert.Equal(before, (run.MaxHp, run.Hp, run.Pact));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Only_the_first_purchase_or_pact_can_claim_the_last_upgrade(bool pactFirst)
	{
		var shop = Shipped.Shop with
		{
			Pacts = [new PactDef("test", "Test", 0, 6, 0, 0, Reward.Upgrade)],
			Upgrades = Shipped.Shop.Upgrades with { BaseMin = 0, BasePercent = 0 },
		};
		var hero = Shipped.Heroes[0] with { Bar = ["entaille"] };
		var run = Run.Start(WithShop(shop), 1, startAt: 1, hero: hero);
		run.Win();
		run.Skip();
		Assert.Equal(UpgradeKind.Cost, Assert.Single(run.Cards)!.Upgrade!.Kind);
		Assert.True(run.CanBuy(0));
		Assert.True(run.CanTakePact);
		if (pactFirst)
			run.TakePact();
		else
		{
			run.Buy(0);
			var hp = run.MaxHp;
			Assert.False(run.CanTakePact);
			Assert.Throws<InvalidOperationException>(run.TakePact);
			Assert.Equal(hp, run.MaxHp);
		}

		Assert.Equal(1, run.Bar[0].Cost);
		Assert.Null(Assert.Single(run.Cards));
		Assert.False(run.CanReroll);
		var gold = run.Gold;
		Assert.Throws<InvalidOperationException>(() => run.Buy(0));
		Assert.Equal(gold, run.Gold);
	}

	[Fact]
	public void A_pact_cannot_reprice_a_base_bonus_already_offered()
	{
		var shop = Shipped.Shop with
		{
			Pacts = [new PactDef("test", "Test", 0, 6, 0, 0, Reward.Upgrade)],
			Upgrades = Shipped.Shop.Upgrades with { BaseMin = 0, BasePercent = 50 },
		};
		var run = Run.Start(WithShop(shop), 1, startAt: 1, hero: Shipped.Heroes[0] with { Bar = ["estoc"] });
		run.Win();
		run.Skip();
		var initial = run.Bar[0].Base;
		var quoted = Assert.Single(run.Cards)!.Upgrade!;
		Assert.Equal(initial / 2, quoted.Amount);
		run.TakePact();
		Assert.Equal(initial + quoted.Amount, run.Bar[0].Base);
		Assert.Equal(quoted, run.Cards[0]!.Upgrade);
		run.Buy(0);
		Assert.Equal(initial + 2 * quoted.Amount, run.Bar[0].Base);
	}

	[Fact]
	public void A_forge_card_keeps_its_price_and_bonus_but_follows_the_spell_after_a_pact()
	{
		// Show all the upgrades so the pact necessarily changes a spell on the counter.
		var shop = Shipped.Shop with
		{
			Pacts = [new PactDef("test", "Test", 0, 6, 0, 0, Reward.Upgrade)],
			GoldStart = 100, Cards = 3, Upgrades = Shipped.Shop.Upgrades with { Offers = 3, MaxUses = 3 },
		};
		var run = Run.Start(WithShop(shop), 2, startAt: 1, hero: Shipped.Heroes[0] with { Bar = ["bourrade"] });
		run.Win();
		run.Skip();
		var cards = run.Cards.ToArray();
		Assert.Equal(3, cards.Length);
		run.TakePact();
		for (var index = 0; index < cards.Length; index++)
		{
			var card = Assert.IsType<Offer>(run.Cards[index]);
			Assert.Equal(cards[index]! with { Spell = run.Bar[0] }, card);
			var preview = run.LoadoutWith(card);
			var balance = run.Gold;
			run.Buy(index);
			Assert.Equal(preview.Bar, run.Bar);
			Assert.Equal(balance - card.Price, run.Gold);
		}
	}

	[Theory]
	[InlineData(Reward.Relic)]
	[InlineData(Reward.Upgrade)]
	public void A_pact_can_spend_all_but_one_hp_for_one_item(Reward gain)
	{
		var pact = new PactDef("test", "Test", Shipped.Heroes[0].Hp - 1, 0, 0, 0, gain);
		var run = Visit(0, pact: pact);
		var before = run.Bar.ToArray();
		Assert.True(run.CanTakePact);

		run.TakePact();

		Assert.Equal(1, run.Hp);
		Assert.Equal((Shipped.Heroes[0].Hp, 0), (run.MaxHp, run.Gold));
		Assert.Equal(before.Length, run.Bar.Count);
		Assert.Equal(gain == Reward.Relic ? 1 : 0, run.Relics.Count);
		Assert.Equal(gain == Reward.Upgrade ? 1 : 0, before.Zip(run.Bar).Count(p => p.First != p.Second));
		Assert.Null(run.Pact);
		Assert.False(run.CanTakePact);
		Assert.Throws<InvalidOperationException>(run.TakePact);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void A_pact_cannot_take_the_last_hp_or_cross_the_max_hp_floor(bool lethal)
	{
		var hp = Shipped.Heroes[0].Hp;
		var pact = new PactDef("test", "Test", lethal ? hp : 0, lethal ? 0 : hp - Shipped.Shop.PactMaxHpFloor + 1, 0, 5, Reward.None);
		var run = Visit(1, pact: pact);

		Assert.False(run.CanTakePact);
		Assert.Throws<InvalidOperationException>(run.TakePact);
		Assert.Equal(pact, run.Pact);
		Assert.Equal((hp, hp, 1), (run.Hp, run.MaxHp, run.Gold));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void A_pact_at_the_max_hp_floor_can_be_taken_or_left(bool take)
	{
		var hp = Shipped.Heroes[0].Hp;
		var floor = Shipped.Shop.PactMaxHpFloor;
		var run = Visit(1, pact: new PactDef("test", "Test", 0, hp - floor, 0, 5, Reward.None));
		Assert.True(run.CanTakePact);
		if (take)
			run.TakePact();
		run.Leave();

		Assert.Null(run.Pact);
		Assert.Equal(take ? (floor, floor, 6) : (hp, hp, 1), (run.Fight.Hp, run.Fight.MaxHp, run.Gold));
	}

	[Theory]
	[InlineData(Heal - 1)]
	[InlineData(Heal + 1)]
	public void Resting_with_exact_change_heals_up_to_max_hp(int wound)
	{
		var run = Visit(RestPrice, wound);
		Assert.True(run.CanRest);
		var hp = run.Hp;

		run.Rest();

		Assert.Equal(Math.Min(run.MaxHp, hp + Heal), run.Hp);
		Assert.Equal(0, run.Gold);
		Assert.True(run.Rested);
	}

	[Theory]
	[InlineData(RestPrice - 1, Heal)]
	[InlineData(RestPrice, 0)]
	public void Rest_requires_both_a_wound_and_enough_gold(int gold, int wound)
	{
		var run = Visit(gold, wound);
		Assert.False(run.Rested);
		AssertRestRefused(run);
	}

	[Fact]
	public void A_second_rest_is_refused_even_when_still_wounded_and_able_to_pay()
	{
		var run = Visit(2 * RestPrice, 2 * Heal);
		Assert.True(run.CanRest);
		run.Rest();

		Assert.Equal((RestPrice, Heal), (run.Gold, run.MaxHp - run.Hp));
		Assert.Equal(RunStatus.Shop, run.Status);
		Assert.True(run.Rested);
		AssertRestRefused(run);
	}

	static void AssertRestRefused(Run run)
	{
		var before = (run.Status, run.Gold, run.Hp, run.Rested);
		Assert.False(run.CanRest);
		Assert.Throws<InvalidOperationException>(run.Rest);
		Assert.Equal(before, (run.Status, run.Gold, run.Hp, run.Rested));
	}

	[Fact]
	public void The_forge_applies_the_announced_change_to_its_slot_alone()
	{
		// Offer the entire upgrade pool so coverage does not depend on a lucky draw.
		UpgradeKind[] kinds = [UpgradeKind.Base, UpgradeKind.Cost, UpgradeKind.Uses, UpgradeKind.Range, UpgradeKind.Amount];
		var rules = Shipped.Shop.Upgrades with { Offers = kinds.Length * Shipped.Heroes[0].Bar.Count };
		var content = WithShop(Shipped.Shop with { Upgrades = rules });
		foreach (var kind in kinds)
		{
			var run = Run.Start(content, 1, startAt: 1);
			run.Win();
			Assert.Equal(Reward.Upgrade, run.RewardKind);
			var index = run.Offers.ToList().FindIndex(o => o.Upgrade?.Kind == kind);
			Assert.True(index >= 0, $"Missing {kind} upgrade.");
			var upgrade = run.Offers[index].Upgrade!;
			var expected = run.Bar.ToArray();
			var spell = expected[upgrade.Slot];
			var amount = upgrade.Kind == UpgradeKind.Base ? Math.Max(rules.BaseMin, spell.Base * rules.BasePercent / 100) : 1;
			Assert.Equal(amount, upgrade.Amount);
			expected[upgrade.Slot] = upgrade.Kind switch
			{
				UpgradeKind.Base => spell with { Base = spell.Base + amount },
				UpgradeKind.Cost => spell with { Cost = spell.Cost - 1 },
				UpgradeKind.Uses => spell with { Uses = spell.Uses + 1 },
				UpgradeKind.Range => spell with { RangeMax = spell.RangeMax + 1 },
				UpgradeKind.Amount => spell with { Amount = spell.Amount + 1 },
				_ => throw new InvalidOperationException("Unexpected engraving at the forge."),
			};

			run.Choose(index);
			Assert.Equal(expected, run.Bar);
		}
	}

	[Fact]
	public void An_offer_echoes_the_spells_that_share_an_archetype()
	{
		var run = Run.Start(Shipped, 1);

		var echo = run.Echo(new Offer(null, Shipped.Relics["dague"]));

		// Entaille and Bourrade are Ombre, Javelot is not.
		Assert.Equal([0, 1], echo.Slots);
	}

	[Fact]
	public void A_choice_previews_the_build_with_the_offer_and_changes_nothing()
	{
		var run = Run.Start(Shipped, 1);

		var before = (run.Loadout.ActionPoints, run.MaxHp);
		var relic = TestFights.Relic(TestFights.StatTrade(Stat.ActionPoints, 2), TestFights.StatTrade(Stat.MaxHp, -7));

		var after = run.LoadoutWith(new Offer(null, relic));

		Assert.Equal((before.ActionPoints + 2, before.MaxHp - 7), (after.ActionPoints, after.MaxHp));
		Assert.Equal(before, (run.Loadout.ActionPoints, run.MaxHp));
		Assert.Empty(run.Relics);
	}
}
