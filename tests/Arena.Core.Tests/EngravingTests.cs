using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using static Arena.Core.Tests.TestFights;
using static Arena.Core.Tests.TestRuns;

namespace Arena.Core.Tests;

public class EngravingTests
{
	static Run BeforeFork(ulong seed = 1, HeroDef? hero = null, int stage = 1)
	{
		var run = Run.Start(Shipped, seed, Run.StageStart(Shipped, stage), hero);
		run.Win();
		run.Skip();
		return run;
	}

	static void HardShop(Run run)
	{
		run.Leave();
		run.ChooseDoor(1);
		run.Win();
		run.Skip();
	}

	[Theory]
	[InlineData(0, 1)]
	[InlineData(1, 2)]
	public void The_door_promises_the_actual_upgrade_without_changing_the_draw(int hero, int stage)
	{
		var run = BeforeFork(7, Shipped.Heroes[hero], stage);
		var control = BeforeFork(7, Shipped.Heroes[hero], stage);
		Assert.Null(run.EngravingFor(run.NextDoors[0]));
		var offer = Assert.IsType<Offer>(run.EngravingFor(run.NextDoors[1]));
		Assert.Equal(9, offer.Price);
		run.Leave();
		Assert.Equal(offer, run.EngravingFor(run.Doors[1]));
		run.ChooseDoor(1);
		run.RetryFight();
		run.Win();
		Assert.Contains(run.Offers, o => o.Rarity == Rarity.Rare);
		run.Skip();
		HardShop(control);
		Assert.Equal(offer, run.Engraving);
		Assert.Equal(control.Cards, run.Cards);
		Assert.Equal(control.Pack, run.Pack);
		run.ToggleReservation(0);
		run.Reroll();
		Assert.Equal(offer, run.Engraving);
		Assert.True(run.CanEngrave);
		var gold = run.Gold;
		var after = run.LoadoutWith(offer);
		run.Engrave();
		Assert.Equal(gold - offer.Price, run.Gold);
		Assert.Equal(after.Bar, run.Bar);
		Assert.NotNull(run.Reserved);
		Assert.Null(run.Engraving);
		Assert.True(run.Hero.CanUseSignature(run.Bar, Shipped.Rules));
		Assert.Throws<InvalidOperationException>(run.Engrave);
		run.Leave();
		Assert.Equal(after.Bar, run.Fight.Bar);
	}

	[Fact]
	public void The_service_is_consumed_even_with_money_for_another_engraving()
	{
		var content = WithShop(Shipped.Shop with { GoldStart = 2 * Shipped.Shop.Engraving!.Price });
		var run = Run.Start(content, 1, Run.StageStart(content, 1) + 1, door: 1);
		run.Win();
		run.Skip();
		var price = Assert.IsType<Offer>(run.Engraving).Price;
		run.Engrave();
		var gold = run.Gold;
		Assert.True(gold >= price);
		Assert.Null(run.Engraving);
		Assert.False(run.CanEngrave);
		Assert.Throws<InvalidOperationException>(run.Engrave);
		Assert.Equal(gold, run.Gold);
	}

	[Fact]
	public void An_empty_pool_and_the_first_fork_keep_the_ordinary_shop()
	{
		var hero = Shipped.Heroes[0] with { Bar = ["javelot", "echange", "moulinet"] };
		foreach (var run in new[] { BeforeFork(stage: 0), BeforeFork(hero: hero) })
		{
			Assert.Null(run.EngravingFor(run.NextDoors[1]));
			HardShop(run);
			Assert.Null(run.Engraving);
			Assert.NotEmpty(run.Cards);
			Assert.False(run.CanEngrave);
		}
	}

	[Fact]
	public void Buying_the_pack_first_keeps_the_engraving_but_spends_the_budget()
	{
		var run = BeforeFork();
		HardShop(run);
		var offer = run.Engraving;
		Assert.True(run.CanEngrave);
		run.OpenPack();
		Assert.False(run.CanEngrave);
		run.Skip();
		Assert.Same(offer, run.Engraving);
		Assert.False(run.CanEngrave);
		Assert.Throws<InvalidOperationException>(run.Engrave);
		run.Leave();
		Assert.Null(run.Engraving);
	}

	[Fact]
	public void Only_confirming_the_exchange_removes_a_service_for_the_outgoing_spell()
	{
		var hero = Shipped.Heroes[0] with { Bar = ["entaille", "javelot", "feinte", "poussee", "harpon", "saignee"] };
		var run = BeforeFork(hero: hero);
		run.ToggleReservation(0);
		var reserved = run.Reserved!;
		HardShop(run);
		var slot = run.Engraving!.Upgrade!.Slot;
		Assert.True(run.VacatesEngraving(reserved, slot));
		Assert.False(run.VacatesEngraving(reserved, (slot + 1) % run.Bar.Count));
		Assert.Throws<InvalidOperationException>(() => run.Buy(2));
		Assert.NotNull(run.Engraving);
		run.Buy(2, slot);
		Assert.Null(run.Engraving);
		Assert.Equal(reserved.Id, run.Bar[slot].Id);
		Assert.Throws<InvalidOperationException>(run.Engrave);
	}

	// Force one candidate only and play the result against durable targets.
	static Fight Scene(string spell, string row, int hero = 0, string above = ".......")
	{
		var run = BeforeFork(hero: Shipped.Heroes[hero] with { Bar = [spell, "javelot"] });
		HardShop(run);
		run.Engrave();
		var board = new TableauDef("test", [".......", ".......", above, row, ".......", ".......", "......."]);
		return Fight.Start(TestFights.Content(), board, run.Loadout);
	}

	[Fact]
	public void An_empty_aim_can_push_and_turn_a_victim_on_the_far_side_of_the_cross()
	{
		var fight = Scene("bourrade", ".H.M...");
		var aim = new Cell(2, 3);
		Assert.True(fight.CanCastAt(0, aim));
		Assert.Single(fight.Preview(0, aim).Hits);
		fight.Cast(0, aim);
		Assert.Equal(Direction.Right, fight.At(4, 3).Facing);
	}

	[Fact]
	public void A_crossing_marks_after_damage_and_the_next_hit_can_spend_it()
	{
		var fight = Scene("entaille", ".HM....");
		var cast = fight.CastAt(0, 3, 3);
		Assert.False(Assert.Single(cast.Hits()).Prey);
		Assert.True(Assert.Single(cast.OfType<HeroMoved>()).Crossing);
		Assert.True(Assert.Single(fight.CastAt(0, 2, 3).Hits()).Prey);
	}

	[Fact]
	public void A_turned_harpoon_prey_still_sets_up_the_bounce()
	{
		var fight = Scene("harpon", "H...M..", hero: 1, above: "..M....");
		fight.CastAt(0, 4, 3);
		Assert.True(fight.At(2, 3).Prey);
		Assert.Equal(Direction.Right, fight.At(2, 3).Facing);
		Assert.Single(fight.CastAt(1, 2, 3).OfType<Ricochet>());
	}

	[Theory]
	[InlineData("flair")]
	[InlineData("feinte")]
	public void The_new_push_keeps_the_old_setup(string spell)
	{
		var fight = Scene(spell, ".H.M...");
		fight.CastAt(0, 3, 3);
		var moved = fight.At(4, 3);
		Assert.Equal(spell == "flair", moved.Prey);
		Assert.Equal(spell == "feinte" ? Direction.Right : Direction.Left, moved.Facing);
	}
}
