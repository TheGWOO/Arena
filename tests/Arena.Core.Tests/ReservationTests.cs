using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

public class ReservationTests
{
	static readonly GameContent Content = GameContent.Load(DirectorySource.FindRepositoryContent());

	static Run Shop(ulong seed = 1, int step = 0, int door = 0, params string[] kit)
	{
		var run = Run.Start(Content, seed, step, door: door);
		foreach (var id in kit)
			Assert.True(run.Grant(id));
		run.Win();
		run.Skip();
		return run;
	}

	[Fact]
	public void A_door_uses_its_own_payout_when_pricing_a_reservation()
	{
		var shop = Content.Shop with { GoldPerFight = 3, GoldBoss = 6 };
		var run = Run.Start(TestRuns.WithShop(shop), 1);
		var offer = new Offer(run.Bar[0], null, Price: run.Gold + 5);
		var normal = run.NextDoors[0];
		Assert.Equal(2, run.ShortfallAfterWin(offer));
		Assert.Equal(2, run.ShortfallAfterWin(offer, normal));
		Assert.Equal(0, run.ShortfallAfterWin(offer, normal with { Boss = true }));
	}

	[Fact]
	public void The_lock_is_free_and_reversible_even_when_the_card_is_too_dear()
	{
		var budget = 2 * Content.Shop.RerollPrice + Content.Shop.RerollStep;
		var content = TestRuns.WithShop(Content.Shop with { GoldStart = budget, GoldPerFight = 0, GoldClean = 0 });
		Run Visit()
		{
			var visit = Run.Start(content, 1);
			visit.Win();
			visit.Skip();
			return visit;
		}
		var run = Visit();
		var control = Visit();
		Assert.False(run.CanToggleReservation(-1));
		Assert.Throws<InvalidOperationException>(() => run.ToggleReservation(run.Cards.Count));
		run.ToggleReservation(0);
		run.ToggleReservation(1);
		Assert.Same(run.Cards[1], run.Reserved);
		Assert.Equal(Content.Shop.Cards - 1, run.FreshSlots);
		run.ToggleReservation(1);
		Assert.Null(run.Reserved);
		Assert.Equal(Content.Shop.Cards, run.FreshSlots);
		Assert.Equal(control.Gold, run.Gold);
		Assert.Equal(control.Cards, run.Cards);
		run.Reroll();
		control.Reroll();
		Assert.Equal(control.Cards, run.Cards);
		run.Reroll();
		Assert.False(run.CanBuy(0));
		run.ToggleReservation(0);
		Assert.Same(run.Cards[0], run.Reserved);
		Assert.Equal(0, run.Gold);
	}

	[Theory]
	[InlineData(0, Phase.Forge)]
	[InlineData(1, Phase.Relics)]
	public void The_card_survives_rerolls_a_pack_doors_and_retry_then_expires(int door, Phase phase)
	{
		var run = Shop();
		var held = run.Cards[1]!;
		run.ToggleReservation(1);
		run.Reroll();
		Assert.Same(held, run.Cards[1]);
		run.OpenPack();
		Assert.False(run.CanToggleReservation(1));
		Assert.DoesNotContain(run.Offers, run.IsReserved);
		run.Choose(0);
		Assert.Equal(Content.Shop.GoldPerFight, run.NextGold);
		run.Leave();
		Assert.Equal(Content.Shop.GoldPerFight, run.NextGold);
		Assert.False(run.CanToggleReservation(1));
		run.ChooseDoor(door);
		run.RetryFight();
		run.Win();
		Assert.Equal(phase, run.Phase);
		Assert.Same(held, run.Reserved);
		Assert.DoesNotContain(run.Offers, o => o.IsSpell);
		run.Skip();
		Assert.Equal(Content.Shop.GoldBoss, run.NextGold);
		Assert.Equal(Content.Shop.RerollPrice, run.RerollCost);
		Assert.Equal(Content.Shop.Cards, run.Cards.Count);
		Assert.Same(held, run.Cards[^1]);
		Assert.True(run.IsLastChance(held));
		Assert.Equal(door == 1, run.CanToggleReservation(0));
		Assert.All(run.Cards.SkipLast(1), o => Assert.True(door == 0 ? o?.Upgrade is not null : o?.IsRelic));
		run.Reroll();
		Assert.Same(held, run.Cards[^1]);
		run.Leave();
		Assert.Null(run.Reserved);
	}

	[Fact]
	public void Moving_the_lock_on_a_return_visit_only_carries_the_new_card()
	{
		var run = Shop();
		run.ToggleReservation(0);
		run.Leave();
		run.ChooseDoor(1);
		run.Win();
		run.Skip();
		var replacement = run.Cards[0]!;
		run.ToggleReservation(0);
		Assert.False(run.CanToggleReservation(run.Cards.Count - 1));
		Assert.True(run.CanBuy(run.Cards.Count - 1));
		run.Leave();
		run.Win();
		run.Skip();
		Assert.Same(replacement, run.Reserved);
		Assert.Same(replacement, run.Cards[^1]);
		Assert.Single(run.Cards.OfType<Offer>(), run.IsReserved);
		run.ToggleReservation(run.Cards.Count - 1);
		Assert.False(run.CanToggleReservation(run.Cards.Count - 1));
		run.Reroll();
		Assert.Equal(Content.Shop.Cards, run.FreshSlots);
		Assert.Null(run.Reserved);
	}

	[Fact]
	public void A_released_return_drawn_again_cannot_be_carried_twice()
	{
		// With only Choc open the four ordinary relics cycle quickly.
		var run = Run.Start(Content, 1, startAt: 1, open: new HashSet<string> { "choc" }, door: 1);
		run.Win();
		run.Skip();
		run.ToggleReservation(0);
		var kept = run.Reserved!;
		run.Leave();
		run.Win();
		run.Skip();
		run.ToggleReservation(run.Cards.Count - 1);
		while (run.CanReroll)
		{
			run.Reroll();
			var again = run.Cards.ToList().IndexOf(kept);
			if (again < 0)
				continue;
			Assert.True(run.IsLastChance(run.Cards[again]!));
			Assert.False(run.CanToggleReservation(again));
			return;
		}
		Assert.Fail("The small Choc stock never cycled.");
	}

	[Fact]
	public void Taking_the_free_match_restores_a_full_ordinary_shop_and_passing_keeps_the_return()
	{
		static Run Loot(ulong seed)
		{
			var run = Shop(seed, step: 1, door: 1);
			run.ToggleReservation(0);
			run.Leave();
			run.Win();
			return run;
		}

		var take = Enumerable.Range(1, 150).Select(i => Loot((ulong)i)).First(r => r.Offers.Any(r.IsReserved));
		var pass = Loot(take.Seed);
		var offer = Assert.Single(take.Offers, take.IsReserved);
		Assert.Equal(0, offer.Price);
		take.Choose(take.Offers.ToList().IndexOf(offer));
		Assert.Null(take.Reserved);
		Assert.Equal(3, take.Cards.Count);
		Assert.DoesNotContain(take.Cards, o => o?.Id == offer.Id);
		pass.Skip();
		Assert.Equal(take.Gold, pass.Gold);
		Assert.True(pass.IsReserved(pass.Cards[^1]!));
		Assert.Single(pass.Cards.OfType<Offer>(), pass.IsReserved);
	}

	[Fact]
	public void A_spell_swap_removes_its_old_forge_offers_only_on_confirmation()
	{
		var run = Shop(1, 0, 0, "grappin", "feinte", "bombe");
		run.ToggleReservation(0);
		run.Leave();
		run.ChooseDoor(0);
		run.Win();
		run.Skip();
		var gold = run.Gold;
		var held = run.Reserved!;
		var old = run.Cards[0]!.Upgrade!.Slot;
		Assert.Equal([0], run.VacatedCards(held, old));
		Assert.Equal(held.Id, run.LoadoutWith(held, old).Bar[old].Id);
		Assert.Throws<InvalidOperationException>(() => run.Buy(2));
		Assert.Equal(gold, run.Gold);
		Assert.Same(held, run.Reserved);
		Assert.NotNull(run.Cards[0]);
		run.Buy(2, old);
		Assert.Equal(held.Id, run.Bar[old].Id);
		Assert.Null(run.Reserved);
		Assert.Null(run.Cards[2]);
		Assert.Null(run.Cards[0]);
		Assert.NotNull(run.Cards[1]);
		Assert.Equal(gold - held.Price, run.Gold);
		Assert.False(run.CanBuy(0));
		run.Reroll();
		Assert.All(run.Cards, o => Assert.Equal(o!.Id, run.Bar[o.Upgrade!.Slot].Id));
	}

	[Fact]
	public void A_full_rack_keeps_its_lock_and_gold_until_the_sale_succeeds()
	{
		var run = Shop(3, 1, 1, "elan", "dague", "voile", "quilles", "crescendo");
		run.ToggleReservation(1);
		run.Leave();
		run.Win();
		run.Skip();
		var held = run.Reserved!;
		var gold = run.Gold;
		Assert.Throws<InvalidOperationException>(() => run.Buy(2, 5));
		Assert.Equal(gold, run.Gold);
		Assert.Same(held, run.Reserved);
		run.Buy(2, 3);
		Assert.Equal(gold - held.Price, run.Gold);
		Assert.Equal(held.Relic, run.Relics[3]);
		Assert.Null(run.Reserved);
		Assert.False(run.CanToggleReservation(2));
	}

	[Fact]
	public void A_return_waits_for_endless_and_does_not_replace_the_boss_loot()
	{
		var run = Shop(step: Content.Run.Steps.Count - 2, door: 1);
		Assert.True(run.FinalShopAhead);
		run.ToggleReservation(1);
		var held = run.Reserved;
		run.Leave();
		run.Win();
		Assert.Same(held, run.Reserved);
		Assert.Equal(RunStatus.Won, run.Status);
		run.Continue();
		Assert.Single(run.Offers, o => o.Rarity == Rarity.Legendary);
		Assert.Single(run.Offers, o => o.Rarity == Rarity.Rare);
		run.Skip();
		Assert.Same(held, run.Cards[^1]);
		Assert.False(run.FinalShopAhead);
	}

	[Fact]
	public void Defeat_clears_the_reservation()
	{
		var run = Shop();
		run.ToggleReservation(0);
		run.Leave();
		run.ChooseDoor(0);
		for (var i = 0; i < 20 && run.Fight.Status == FightStatus.Playing; i++)
			run.Fight.EndTurn();
		run.FinishFight();
		Assert.Equal(RunStatus.Lost, run.Status);
		Assert.Null(run.Reserved);
	}

	[Fact]
	public void A_short_shelf_never_pads_or_rerolls_when_everything_eligible_is_already_there()
	{
		var open = new HashSet<string> { "choc" };
		var run = Run.Start(Content, 1, open: open);
		run.Win();
		run.Skip();
		var only = Assert.Single(run.Cards);
		Assert.True(only!.IsSpell);
		Assert.Contains("choc", only.Zones);
		var gold = run.Gold;
		Assert.Null(run.Pack);
		Assert.False(run.CanReroll);
		run.ToggleReservation(0);
		Assert.Throws<InvalidOperationException>(run.Reroll);
		Assert.Equal(gold, run.Gold);
	}
}
