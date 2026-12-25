using Arena.Core.Fights;
using Arena.Core.Runs;
using static Arena.Core.Tests.TestRuns;

namespace Arena.Core.Tests;

public class LabEditTests
{
	[Fact]
	public void The_current_turn_budget_changes_once_and_does_not_leak_through_undo()
	{
		var run = Run.Start(Shipped, 1);
		var f = run.Fight;
		f.Move(f.ReachableCells().Keys.First());
		var version = f.Version;

		Assert.True(run.TryEdit(new("mp", Index: 0)));
		Assert.True(run.TryEdit(new("ap", Index: 0)));
		Assert.True(run.TryEdit(new("hp", Index: 1)));
		Assert.True(f.Version > version);
		Assert.Empty(f.ReachableCells());
		Assert.False(f.CanUndo);
		Assert.Equal(1, f.Hp);
		Assert.False(f.CanCast(0));

		Assert.True(run.TryEdit(new("retry")));
		Assert.Equal((run.Hp, run.Loadout.ActionPoints, run.Loadout.MovementPoints),
			(run.Fight.Hp, run.Fight.ActionPoints, run.Fight.MovementPoints));
	}

	[Fact]
	public void Protection_blocks_damage_in_previews_and_in_play_but_does_not_pay_costs()
	{
		var run = Run.Start(Shipped, 1);
		Assert.True(run.TryEdit(new("add", "saignee")));
		Assert.True(run.TryEdit(new("invincible", Index: 1)));
		Assert.Empty(run.Fight.Threats());
		run.Fight.Cast(run.Bar.Count - 1, run.Fight.Hero);
		Assert.Equal(run.Hp - Shipped.Spells["saignee"].Amount, run.Fight.Hp);
		Assert.True(run.TryEdit(new("retry")));
		var f = run.Fight;
		Assert.True(run.TryEdit(new("hp", Index: 1)));
		for (var i = 0; i < 5; i++)
			f.EndTurn();
		Assert.Equal(1, f.Hp);
		Assert.True(run.TryEdit(new("invincible", Index: 0)));
		Assert.Equal(1, f.Danger(f.Hero));
		f.EndTurn();
		Assert.Equal(FightStatus.Lost, f.Status);
		Assert.False(run.TryEdit(new("win")));
	}

	[Fact]
	public void An_invalid_favourite_cannot_partly_replace_the_kit_or_reset_the_room()
	{
		var run = Run.Start(Shipped, 1);
		Assert.True(run.TryEdit(new("kit", "bombe,fievre")));
		Assert.Equal(Shipped.Heroes[0].ActionPoints + 1, run.Fight.ActionPoints);
		var fight = run.Fight;
		var overflow = string.Join(',', Shipped.Spells.Keys.Take(Shipped.Rules.MaxSpells + 1));
		Assert.False(run.TryEdit(new("kit", "javelot,missing")));
		Assert.False(run.TryEdit(new("kit", "javelot,javelot")));
		Assert.False(run.TryEdit(new("kit", overflow)));
		Assert.False(run.TryEdit(new("remove", "bombe")));
		Assert.False(run.TryEdit(new("add", "fievre")));
		Assert.False(run.TryEdit(new("hp", Index: fight.MaxHp + 1)));
		Assert.False(run.TryEdit(new("ap", Index: -1)));
		Assert.False(run.TryEdit(new("mp", Index: int.MaxValue)));
		Assert.False(run.TryEdit(new("unknown")));
		Assert.Same(fight, run.Fight);
		Assert.Equal("bombe,fievre", run.LabKit);
		Assert.True(run.TryEdit(new("remove", "fievre")));
		Assert.Empty(run.Fight.Loadout.Relics);
	}

	[Fact]
	public void Forced_cards_go_through_normal_choices_prices_and_reservations()
	{
		var run = Run.Start(Shipped, 1);
		Assert.True(run.TryEdit(new("win")));
		Assert.False(run.TryEdit(new("win")));
		Assert.False(run.TryEdit(new("add", "fievre")));
		Assert.True(run.TryEdit(new("offer", "fievre")));
		Assert.Equal(0, run.Offers[0].Price);
		run.Choose(0);
		Assert.Equal("fievre", Assert.Single(run.Relics).Id);
		Assert.True(run.TryEdit(new("offer", "elan")));
		Assert.Equal(Shipped.Shop.PriceOf(false, Shipped.Relics["elan"].Rarity), run.Cards[0]!.Price);
		run.ToggleReservation(0);
		Assert.False(run.TryEdit(new("offer", "quilles")));
		Assert.False(run.TryEdit(new("offer", "elan", 1)));
		Assert.Equal("elan", run.Reserved!.Id);
		var price = run.Cards[0]!.Price;
		Assert.True(run.TryEdit(new("gold", Index: price - 1)));
		Assert.False(run.CanBuy(0));
		Assert.True(run.TryEdit(new("gold", Index: price)));
		run.Buy(0);
		Assert.Equal(0, run.Gold);
		Assert.Null(run.Reserved);
		Assert.Equal(["fievre", "elan"], run.Relics.Select(r => r.Id));
	}

	[Fact]
	public void The_lab_previews_the_new_seed_without_consuming_the_current_draws()
	{
		var run = Run.Start(Shipped, 1);
		var doors = run.LabDoors(23);
		for (var i = 0; i < doors.Count; i++)
			for (var j = 0; j < doors[i].Count; j++)
				Assert.Equal(doors[i][j].Id, Run.Start(Shipped, 23, i, door: j).Fight.Tableau.Id);
		run.Win();
		var control = Run.Start(Shipped, 1);
		control.Win();
		Assert.Equal(control.Offers, run.Offers);
	}
}
