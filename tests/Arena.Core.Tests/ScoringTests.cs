using Arena.Core.Grid;
using Arena.Core.Rounds;
using static Arena.Core.Tests.TestRounds;

namespace Arena.Core.Tests;

public class ScoringTests
{
	[Fact]
	public void A_hit_from_the_front_scores_its_base()
	{
		// The dummy at (3,2) faces down, toward the hero at (3,3).
		var round = Make(new Cell(3, 3), [Dummy(3, 2, Direction.Down)], ["strike"]);

		var hit = Assert.Single(round.CastAt("strike", 3, 2).Hits());

		Assert.Equal((6, 1, 6), (hit.Base, hit.Mult, hit.Score));
		Assert.Equal(6, round.Score);
		Assert.Equal(4, round.ActionPoints);
	}

	[Fact]
	public void A_hit_from_behind_adds_one_to_mult()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2, Direction.Up)], ["strike"]);

		var hit = Assert.Single(round.CastAt("strike", 3, 2).Hits());

		Assert.Equal(2, hit.Mult);
		Assert.Contains(new MultBonus(Bonus.Behind, 1), hit.Bonuses);
	}

	[Fact]
	public void A_second_hit_on_the_same_target_in_a_turn_chains()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["strike", "strike"]);
		round.CastAt("strike", 3, 2);

		var hit = Assert.Single(round.CastAt("strike", 3, 2).Hits());

		Assert.Equal(2, hit.Mult);
		Assert.Contains(new MultBonus(Bonus.Chain, 1), hit.Bonuses);
		Assert.Equal(18, round.Score);
	}

	[Fact]
	public void The_chain_resets_at_the_next_turn()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["strike", "strike"]);
		round.CastAt("strike", 3, 2);
		round.EndTurn();

		var hit = Assert.Single(round.CastAt("strike", 3, 2).Hits());

		Assert.Equal(1, hit.Mult);
	}

	[Fact]
	public void A_line_through_two_targets_adds_the_aligned_bonus_to_each()
	{
		var round = Make(new Cell(3, 6), [Dummy(3, 5), Dummy(3, 3)], ["pierce"]);

		var hits = round.CastAt("pierce", 3, 4).Hits();

		Assert.Equal(2, hits.Count);
		Assert.All(hits, h => Assert.Equal((5, 2), (h.Base, h.Mult)));
		Assert.Equal(20, round.Score);
	}

	[Fact]
	public void A_line_stops_at_an_obstacle()
	{
		var round = Make(new Cell(3, 6), [Dummy(3, 5), Dummy(3, 3)], ["pierce"], obstacles: [new Cell(3, 4)]);

		Assert.DoesNotContain(new Cell(3, 3), round.CastCells(round.Card("pierce")));
		var hit = Assert.Single(round.CastAt("pierce", 3, 5).Hits());
		Assert.Equal(1, hit.Mult);
	}

	[Fact]
	public void A_push_into_a_wall_becomes_an_impact_hit_for_each_cell_not_travelled()
	{
		// The dummy at (3,1) is pushed up by 2 but the wall stops it after 1 cell.
		var round = Make(new Cell(3, 2), [Dummy(3, 1)], ["shove"]);

		var events = round.CastAt("shove", 3, 1);

		var hits = events.Hits();
		Assert.Equal(HitKind.Spell, hits[0].Kind);
		Assert.Equal((HitKind.Impact, 4, 1), (hits[1].Kind, hits[1].Base, hits[1].Mult));
		Assert.Equal(new Cell(3, 0), round.Targets[0].Cell);
		Assert.Equal(2 + 4, round.Score);
	}

	[Fact]
	public void A_push_into_another_target_hits_both()
	{
		var round = Make(new Cell(3, 4), [Dummy(3, 3), Dummy(3, 2)], ["shove"]);

		var impacts = round.CastAt("shove", 3, 3).Hits().Where(h => h.Kind == HitKind.Impact).ToList();

		Assert.Equal(2, impacts.Count);
		Assert.All(impacts, h => Assert.Equal(8, h.Score));
		Assert.Equal(new Cell(3, 3), round.Targets[0].Cell);
	}

	[Fact]
	public void A_free_push_scores_no_impact()
	{
		var round = Make(new Cell(3, 6), [Dummy(3, 5)], ["shove"]);

		var hits = round.CastAt("shove", 3, 5).Hits();

		Assert.Single(hits);
		Assert.Equal(new Cell(3, 3), round.Targets[0].Cell);
	}

	[Fact]
	public void Turning_a_target_away_sets_up_a_hit_from_behind()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2, Direction.Down)], ["feint", "strike"]);

		Assert.Empty(round.CastAt("feint", 3, 2).Hits());
		Assert.Equal(Direction.Up, round.Targets[0].Facing);

		var hit = Assert.Single(round.CastAt("strike", 3, 2).Hits());
		Assert.Equal(2, hit.Mult);
	}

	[Fact]
	public void A_charge_runs_to_the_target_and_strikes_it()
	{
		var round = Make(new Cell(0, 6), [Dummy(0, 2)], ["rush"]);

		var events = round.CastAt("rush", 0, 3);

		Assert.Equal(new Cell(0, 3), round.Hero);
		Assert.Single(events.Hits());
	}

	[Fact]
	public void A_leap_jumps_over_a_target()
	{
		var round = Make(new Cell(3, 4), [Dummy(3, 3, Direction.Down)], ["leap", "strike"]);

		round.CastAt("leap", 3, 2);
		var hit = Assert.Single(round.CastAt("strike", 3, 3).Hits());

		Assert.Equal(new Cell(3, 2), round.Hero);
		Assert.Equal(2, hit.Mult); // now behind it
	}

	[Fact]
	public void A_melee_spell_needs_a_target_and_enough_ap()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["strike", "strike", "strike", "strike"]);

		Assert.Equal([new Cell(3, 2)], round.CastCells(round.Card("strike")));
		round.CastAt("strike", 3, 2);
		round.CastAt("strike", 3, 2);
		round.CastAt("strike", 3, 2);

		Assert.Empty(round.CastCells(round.Card("strike")));
		Assert.Throws<InvalidOperationException>(() => round.CastAt("strike", 3, 2));
	}

	[Fact]
	public void A_target_brought_to_zero_is_defeated_and_replaced_at_the_end_of_the_turn()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["strike"], hp: 5);

		var events = round.CastAt("strike", 3, 2);

		Assert.Contains(events, e => e is TargetDefeated);
		Assert.Empty(round.Targets);
		var spawned = round.EndTurn().OfType<TargetSpawned>().Single();
		var cell = round.Targets.Single().Cell;
		Assert.Equal(spawned.Cell, cell);
		Assert.True(cell.X is 0 or 6 || cell.Y is 0 or 6);
	}

	[Fact]
	public void Overkill_still_scores()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["strike"], hp: 1);

		round.CastAt("strike", 3, 2);

		Assert.Equal(6, round.Score);
	}
}
