using Arena.Core.Grid;
using Arena.Core.Rounds;
using static Arena.Core.Tests.TestRounds;

namespace Arena.Core.Tests;

public class RoundFlowTests
{
	[Fact]
	public void Moving_costs_movement_points_and_avoids_occupied_cells()
	{
		var round = Make(new Cell(3, 6), [Dummy(3, 5)], ["strike"], obstacles: [new Cell(2, 6)]);

		var reachable = round.ReachableCells();

		Assert.DoesNotContain(new Cell(3, 5), reachable.Keys);
		Assert.DoesNotContain(new Cell(2, 6), reachable.Keys);
		Assert.Equal(3, reachable[new Cell(4, 4)]);
		Assert.DoesNotContain(new Cell(3, 4), reachable.Keys); // 5 steps around the dummy and the obstacle

		round.Move(new Cell(4, 5));
		Assert.Equal(1, round.MovementPoints);
	}

	[Fact]
	public void The_round_is_won_as_soon_as_the_score_reaches_the_threshold()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["strike"], threshold: 6);

		var events = round.CastAt("strike", 3, 2);

		Assert.Equal(RoundStatus.Won, round.Status);
		Assert.Contains(new RoundEnded(RoundStatus.Won, LossReason.None), events);
		Assert.Empty(round.CastCells(0));
	}

	[Fact]
	public void The_round_is_lost_after_the_last_turn_under_the_threshold()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["strike"]);

		round.EndTurn();
		round.EndTurn();
		Assert.Equal(3, round.Turn);
		round.EndTurn();

		Assert.Equal((RoundStatus.Lost, LossReason.Threshold), (round.Status, round.Loss));
	}

	[Fact]
	public void Each_turn_resets_ap_and_mp_and_refills_the_hand()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["strike", "strike", "shove", "pierce", "rush", "feint", "leap"]);
		Assert.Equal(5, round.Hand.Count);
		Assert.Equal(2, round.DeckCount);
		round.CastAt("strike", 3, 2);
		round.Move(new Cell(2, 3));

		round.EndTurn();

		Assert.Equal((6, 3, 5, 1), (round.ActionPoints, round.MovementPoints, round.Hand.Count, round.DeckCount));
	}

	[Fact]
	public void A_dummy_turns_to_face_the_hero_at_the_end_of_the_turn()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 1, Direction.Up)], ["strike"]);

		Assert.Equal(Intention.Turn, round.IntentionOf(round.Targets[0]));
		round.EndTurn();

		Assert.Equal(Direction.Down, round.Targets[0].Facing);
	}

	[Fact]
	public void A_brute_steps_toward_the_hero_then_strikes_when_adjacent()
	{
		var round = Make(new Cell(3, 6), [Brute(3, 3)], ["strike"]);

		Assert.Equal(Intention.Step, round.IntentionOf(round.Targets[0]));
		round.EndTurn();
		Assert.Equal(new Cell(3, 4), round.Targets[0].Cell);
		round.EndTurn();
		Assert.Equal(new Cell(3, 5), round.Targets[0].Cell);

		Assert.Equal(Intention.Strike, round.IntentionOf(round.Targets[0]));
		var struck = round.EndTurn().OfType<HeroStruck>().Single();
		Assert.Equal(2, struck.HeartsLeft);
	}

	[Fact]
	public void The_round_is_lost_when_the_hearts_run_out()
	{
		var round = Make(new Cell(3, 6), [Brute(2, 6), Brute(4, 6), Brute(3, 5)], ["strike"]);

		round.EndTurn();

		Assert.Equal((RoundStatus.Lost, LossReason.Hearts), (round.Status, round.Loss));
	}

	[Fact]
	public void The_same_seed_and_inputs_give_the_same_round()
	{
		var content = TestRounds.Content();
		var a = Round.Start(content, seed: 7);
		var b = Round.Start(content, seed: 7);

		Assert.Equal(a.Targets.Select(t => (t.Cell, t.Facing)), b.Targets.Select(t => (t.Cell, t.Facing)));
		Assert.Equal(a.Hand.Select(c => c.Id), b.Hand.Select(c => c.Id));
		Assert.Equal(a.EndTurn(), b.EndTurn());
	}

	[Fact]
	public void A_preview_leaves_the_round_untouched()
	{
		var round = Make(new Cell(3, 3), [Dummy(3, 2)], ["shove"]);

		var preview = round.Preview(round.Card("shove"), new Cell(3, 2));

		Assert.NotEmpty(preview.Hits());
		Assert.Equal((0, 6, 1), (round.Score, round.ActionPoints, round.Hand.Count));
		Assert.Equal(new Cell(3, 2), round.Targets[0].Cell);
	}
}
