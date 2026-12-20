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

		Assert.Equal((1, RunStatus.Fighting), (run.FightIndex, run.Status));
		Assert.Contains(offer.Spell!, run.Fight.Bar);
		Assert.Equal(hp, run.Fight.Hp);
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
