using Arena.Core.Content;
using Arena.Core.Fights;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class SimulationEventTests
{
	static TableauDef Board(string row) => new("sample", [".......", ".......", ".......", row, ".......", ".......", "......."]);

	[Fact]
	public void A_lethal_chain_scores_the_enemy_hit_but_keeps_both_overkills()
	{
		var fight = Make(Board(".HKW..."), Scale.One);
		var samples = new SignificanceSamples();
		var observe = samples.Observe(fight, 0, "chain");
		observe(fight.CastAt(StrikeSlot, 2, 3));

		Assert.Equal((50L, 40L, 2), Assert.Single(samples.Casts));
		Assert.Equal([(1L, true), (10L, false)], samples.Hits.Select(h => (h.HpBefore, h.Object)));
		var turn = Assert.Single(samples.Turns);
		Assert.True(turn.WithoutTurnEnded);
		Assert.Equal((40L, 2L, 1), (turn.Total, turn.Mult, turn.Figures));
	}

	[Fact]
	public void A_delayed_kill_starts_a_second_scoring_turn_without_another_cast()
	{
		var content = TestFights.Content();
		var delayed = Burst with { Id = "glas", Delay = true };
		var fight = Fight.Start(content, Board(".HW.W.."), new Loadout(content.Heroes[0], [Strike, delayed], [], 60));
		var samples = new SignificanceSamples();
		var observe = samples.Observe(fight, 0, "delay");
		observe(fight.CastAt(0, 2, 3));
		observe(fight.CastAt(1, 4, 3));
		observe(fight.EndTurn());

		Assert.Equal([(10L, 10L, 1), (0L, 0L, 0)], samples.Casts);
		Assert.Equal([(10L, false), (10L, true)], samples.Turns.Select(t => (t.Total, t.WithoutTurnEnded)));
		Assert.Equal("delay,0,2,0,10,1,0,1,Spell,glas", samples.Csv[^1]);
	}

	[Fact]
	public void A_fuse_kill_is_already_in_TurnEnded()
	{
		var fight = Make(Board(".H.W..."), Scale.One);
		var samples = new SignificanceSamples();
		var observe = samples.Observe(fight, 0, "fuse");
		observe(fight.CastAt(BombSlot, 2, 3));
		observe(fight.EndTurn());

		Assert.Equal(FightStatus.Won, fight.Status);
		Assert.Equal((0L, 0L, 0), Assert.Single(samples.Casts));
		Assert.False(Assert.Single(samples.Turns).WithoutTurnEnded);
	}

	[Theory]
	[InlineData(".HKM...", false)]
	[InlineData(".HMM...", true)]
	public void A_later_throw_never_turns_a_barrel_bounce_into_a_second_enemy(string row, bool expected)
	{
		var content = TestFights.Content();
		var hero = content.Heroes[0] with { Trait = Relic(Rule(EffectKind.Ricochet, 0)) };
		var shot = Throw with { LineOfSight = false, Uses = 2 };
		var mark = shot with { Base = 0, Status = SpellStatus.Prey };
		var fight = Fight.Start(content, Board(row), new Loadout(hero, [mark, shot], [], 60));
		var enemies = fight.Enemies.Select(u => u.Id).ToHashSet();
		var log = fight.CastAt(0, 3, 3).ToList();
		log.AddRange(fight.CastAt(1, 3, 3));
		Assert.False(Assert.Single(log.OfType<Ricochet>()).Missed);
		log.AddRange(fight.CastAt(1, 3, 3));
		Assert.Equal(expected, SilenceSim.HitSecondEnemy(log, enemies));
	}
}
