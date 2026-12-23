using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>The run (docs/design/mechanics.md §7): fights in order, HP carried, a free pick, then the shop.</summary>
public class RunTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	static Run WonFirstFight(ulong seed)
	{
		var run = Run.Start(Shipped, seed);
		FightBot.Play(run.Fight);
		Assert.Equal(FightStatus.Won, run.Fight.Status);
		run.FinishFight();
		return run;
	}

	static Run InShop(ulong seed)
	{
		var run = WonFirstFight(seed);
		run.Skip();
		Assert.Equal(RunStatus.Shop, run.Status);
		return run;
	}

	[Fact]
	public void Winning_a_fight_offers_three_distinct_rewards_of_its_kind_not_already_held()
	{
		var run = WonFirstFight(1);

		Assert.Equal(RunStatus.Reward, run.Status);
		Assert.Equal(3, run.Offers.Select(o => o.Id).Distinct().Count());
		Assert.All(run.Offers, o => Assert.True(o.IsSpell));
		Assert.All(run.Offers, o => Assert.DoesNotContain(o.Spell!, run.Bar));
		Assert.All(run.Offers, o => Assert.Equal(0, o.Price));
	}

	[Fact]
	public void Winning_pays_gold_with_a_bonus_for_a_clean_fight()
	{
		var run = WonFirstFight(1);

		var shop = Shipped.Shop;
		Assert.Equal(shop.GoldPerFight + (run.LastClean ? shop.GoldClean : 0), run.LastGold);
		Assert.Equal(shop.GoldStart + run.LastGold, run.Gold);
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
	public void The_same_seed_and_choices_give_the_same_offers()
	{
		Assert.Equal(WonFirstFight(5).Offers.Select(o => o.Id), WonFirstFight(5).Offers.Select(o => o.Id));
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

	[Fact]
	public void Buying_spends_gold_and_empties_the_card()
	{
		var run = InShop(4);
		var index = Enumerable.Range(0, run.Cards.Count).First(run.CanBuy);
		var (gold, price) = (run.Gold, run.Cards[index]!.Price);

		run.Buy(index);

		Assert.Equal(gold - price, run.Gold);
		Assert.Null(run.Cards[index]);
	}

	[Fact]
	public void Each_reroll_of_a_visit_costs_more()
	{
		var run = InShop(6);
		var (gold, first) = (run.Gold, run.RerollCost);

		run.Reroll();
		var second = run.RerollCost;
		run.Reroll();

		Assert.Equal(first + Shipped.Shop.RerollStep, second);
		Assert.Equal(gold - first - second, run.Gold);
	}

	// Set the purse independently of combat, and use a single forge pact to inflict a known wound.
	const int PackPrice = 5, RestPrice = 4, Heal = 10;

	static Run Visit(int gold, int wound = 0)
	{
		var shop = Shipped.Shop with
		{
			GoldStart = gold, GoldPerFight = 0, GoldClean = 0, RestPrice = RestPrice, RestHeal = Heal,
			Packs = [new PackDef("test", "Test", PackPrice, PackKind.Spell, "choc", 2)],
			Pacts = [new PactDef("test", "Test", wound, 0, 0, 0, Reward.None)],
		};
		var content = new GameContent
		{
			Rules = Shipped.Rules, Spells = Shipped.Spells, Enemies = Shipped.Enemies, Heroes = Shipped.Heroes,
			Relics = Shipped.Relics, Shop = shop, Archetypes = Shipped.Archetypes,
			Tableaux = Shipped.Tableaux, Run = Shipped.Run,
		};
		var run = Run.Start(content, 7, startAt: wound > 0 ? 1 : 0);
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
		Assert.True(run.CanOpenPack);

		run.OpenPack();

		Assert.Equal((RunStatus.Pack, gold - PackPrice), (run.Status, run.Gold));
		Assert.Equal(pack, run.OpenedPack);
		Assert.Equal(2, run.Offers.Count);
		Assert.All(run.Offers, o => Assert.Contains("choc", o.Zones));
		run.Skip();
		Assert.Equal((RunStatus.Shop, gold - PackPrice), (run.Status, run.Gold));
		Assert.Null(run.Pack);
		Assert.Null(run.OpenedPack);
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
	public void A_pact_pays_its_cost_for_its_gain_and_can_be_left()
	{
		for (ulong seed = 1; seed < 30; seed++)
		{
			// The pact is the forge's (docs/design/pool.md, « Exposure »).
			var run = ExposureTests.WonInto(Phase.Forge, seed);
			if (run is null)
				continue;
			run.Skip();
			if (run.Pact is not { } pact || !run.CanTakePact)
				continue;
			var (hp, max, gold) = (run.Hp, run.MaxHp, run.Gold);

			run.TakePact();

			Assert.Equal(Math.Min(hp - pact.Hp, max - pact.MaxHp), run.Hp);
			Assert.Equal(max - pact.MaxHp, run.MaxHp);
			Assert.Equal(gold + pact.Gold, run.Gold);
			Assert.Null(run.Pact);
			return;
		}
		Assert.Fail("no pact offered in 30 seeds");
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

	[Fact]
	public void One_gold_short_leaves_the_wound_and_purse_untouched()
	{
		var run = Visit(RestPrice - 1, Heal);
		Assert.False(run.Rested);
		AssertRestRefused(run);
	}

	[Fact]
	public void Resting_at_full_health_keeps_the_gold()
	{
		var run = Visit(RestPrice);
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
	public void An_upgrade_improves_the_spell_in_its_slot()
	{
		var first = Shipped.Tableau(Shipped.Run.Steps[0][0]) with { Reward = Reward.Upgrade };
		var content = new GameContent
		{
			Rules = Shipped.Rules, Spells = Shipped.Spells, Enemies = Shipped.Enemies, Heroes = Shipped.Heroes,
			Relics = Shipped.Relics, Shop = Shipped.Shop, Archetypes = Shipped.Archetypes,
			Tableaux = [first, .. Shipped.Tableaux.Where(t => t.Id != first.Id)], Run = Shipped.Run,
		};
		var run = Run.Start(content, 7);
		FightBot.Play(run.Fight);
		run.FinishFight();
		Assert.Equal(Reward.Upgrade, run.RewardKind);
		var upgrade = run.Offers[0].Upgrade!;
		var before = run.Bar[upgrade.Slot];

		run.Choose(0);

		Assert.Equal(Run.Upgraded(before, upgrade), run.Bar[upgrade.Slot]);
		Assert.NotEqual(before, run.Bar[upgrade.Slot]);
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

		var after = run.LoadoutWith(new Offer(null, Shipped.Relics["fievre"]));

		Assert.Equal((7, 50), (after.ActionPoints, after.MaxHp));
		Assert.Equal((6, 60), (run.Loadout.ActionPoints, run.MaxHp));
		Assert.Empty(run.Relics);
	}
}
