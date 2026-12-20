using Arena.Core.Grid;
using Arena.Core.Rounds;

namespace Arena.Core.Tests;

/// <summary>
/// A simple player for calibrating thresholds: each step it takes the move-then-cast with the best score gain, looking
/// one cast further ahead so set-ups (Volte, Bond) count. A lower bound on a thoughtful player, not an opponent.
/// </summary>
static class GreedyBot
{
	public static Round Play(Round round)
	{
		while (round.Status == RoundStatus.Playing)
		{
			while (Best(round) is { } step)
			{
				if (step.Move is { } to)
					round.Move(to);
				round.Cast(step.Card, step.Cell);
				if (round.Status != RoundStatus.Playing)
					return round;
			}
			round.EndTurn();
		}
		return round;
	}

	sealed record Step(Cell? Move, int Card, Cell Cell, int Gain);

	static Step? Best(Round round)
	{
		Step? best = null;
		foreach (var (move, after) in Positions(round))
		{
			for (var card = 0; card < after.Hand.Count; card++)
			{
				foreach (var cell in after.CastCells(card))
				{
					var next = after.Clone();
					next.Cast(card, cell);
					var gain = next.Score - round.Score + BestCastGain(next) / 2;
					if (gain > 0 && (best is null || gain > best.Gain))
						best = new Step(move, card, cell, gain);
				}
			}
		}
		return best;
	}

	static IEnumerable<(Cell? Move, Round After)> Positions(Round round)
	{
		yield return (null, round);
		foreach (var cell in round.ReachableCells().Keys)
		{
			var moved = round.Clone();
			moved.Move(cell);
			yield return (cell, moved);
		}
	}

	static int BestCastGain(Round round)
	{
		if (round.Status != RoundStatus.Playing)
			return 0;
		var best = 0;
		for (var card = 0; card < round.Hand.Count; card++)
		{
			foreach (var cell in round.CastCells(card))
				best = Math.Max(best, round.Preview(card, cell).OfType<Hit>().Sum(h => h.Score));
		}
		return best;
	}
}
