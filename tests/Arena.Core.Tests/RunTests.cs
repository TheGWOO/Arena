using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>The run (docs/design/mechanics.md §6–7): fights in order, HP carried, a pick after each.</summary>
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

	[Fact]
	public void Winning_a_fight_offers_three_distinct_rewards_of_its_kind_not_already_held()
	{
		var run = WonFirstFight(1);

		Assert.Equal(RunStatus.Reward, run.Status);
		Assert.Equal(3, run.Offers.Select(o => o.Id).Distinct().Count());
		Assert.All(run.Offers, o => Assert.NotNull(o.Spell));
		Assert.All(run.Offers, o => Assert.DoesNotContain(o.Spell!, run.Bar));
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
	public void Offers_come_from_different_zones()
	{
		var run = WonFirstFight(2);

		var zones = run.Offers.Select(o => o.Zones[0]).ToList();

		Assert.True(zones.Distinct().Count() >= 2);
	}

	[Fact]
	public void The_same_seed_and_choices_give_the_same_offers()
	{
		Assert.Equal(WonFirstFight(5).Offers.Select(o => o.Id), WonFirstFight(5).Offers.Select(o => o.Id));
	}

	[Fact]
	public void Choosing_adds_the_offer_and_starts_the_next_fight_with_the_hp_carried()
	{
		var run = WonFirstFight(3);
		var hp = run.Hp;
		var offer = run.Offers[0];

		run.Choose(0);

		Assert.Equal((1, RunStatus.Path), (run.FightIndex, run.Status));
		run.ChooseDoor(0);
		Assert.Equal(RunStatus.Fighting, run.Status);
		Assert.Contains(run.Fight.Bar, s => s.Id == offer.Id);
		Assert.Equal(hp, run.Fight.Hp);
	}

	[Fact]
	public void The_next_fight_is_picked_among_the_doors_and_its_tableau_sets_the_reward()
	{
		var run = WonFirstFight(6);
		Assert.Equal("spell", run.RewardKind);
		run.Rest();

		Assert.Equal(["f2", "f2b"], run.Doors.Select(d => d.Id));
		run.ChooseDoor(1);

		Assert.Equal("f2b", run.Fight.Tableau.Id);
		FightBot.Play(run.Fight);
		run.FinishFight();
		Assert.Equal("upgrade", run.RewardKind);
	}

	[Fact]
	public void An_upgrade_improves_the_spell_in_its_slot()
	{
		var run = WonFirstFight(7);
		run.Rest();
		run.ChooseDoor(1);
		FightBot.Play(run.Fight);
		run.FinishFight();
		var upgrade = run.Offers[0].Upgrade!;
		var before = run.Bar[upgrade.Slot];

		run.Choose(0);

		Assert.Equal(Run.Upgraded(before, upgrade), run.Bar[upgrade.Slot]);
		Assert.NotEqual(before, run.Bar[upgrade.Slot]);
		Assert.Equal(2, run.Bar.Count);
	}

	[Fact]
	public void Rerolling_costs_hp_and_draws_new_offers_of_the_same_kind()
	{
		var run = WonFirstFight(8);
		var hp = run.Hp;

		run.Reroll();

		Assert.Equal(hp - Shipped.Rules.RerollHp, run.Hp);
		Assert.Equal(3, run.Offers.Count);
		Assert.All(run.Offers, o => Assert.NotNull(o.Spell));
	}

	[Fact]
	public void Resting_heals_instead()
	{
		var run = WonFirstFight(4);
		var hp = run.Hp;

		run.Rest();

		Assert.Equal(Math.Min(run.MaxHp, hp + Shipped.Rules.RestHeal), run.Hp);
		Assert.Equal(2, run.Bar.Count);
	}
}
