using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Core.Tests;

/// <summary>
/// A simulated player for tuning tableaux: each step it moves and casts whatever removes the most enemy HP (looking
/// one cast ahead after a leap or a charge), then ends its turn on the cell where the enemies hurt it least.
/// Not a good player: a floor that a human should beat.
/// </summary>
static class FightBot
{
	public sealed record Result(FightStatus Status, int Turns, int HpLost, long BestCast);

	/// <param name="script">Receives the bot's play as steps of the game's <c>--play</c> option, to watch it on screen.</param>
	public static Result Play(Fight fight, int maxTurns = 20, List<string>? script = null)
	{
		var startHp = fight.Hp;
		long best = 0;
		while (fight.Status == FightStatus.Playing && fight.Turn <= maxTurns)
		{
			while (BestOption(fight, lookahead: true) is { Score: > 0 } option)
			{
				if (option.Move is { } cell)
				{
					fight.Move(cell);
					script?.Add($"cell:{cell.X},{cell.Y};idle");
				}
				script?.Add($"key:{option.Slot + 1};cell:{option.Target.X},{option.Target.Y};idle");
				var events = fight.Cast(option.Slot, option.Target);
				best = Math.Max(best, events.OfType<Hit>().LastOrDefault()?.CastTotal ?? 0);
				if (fight.Status != FightStatus.Playing)
					break;
			}
			if (fight.Status != FightStatus.Playing)
				break;
			if (SafestCell(fight) is { } safe)
			{
				fight.Move(safe);
				script?.Add($"cell:{safe.X},{safe.Y};idle");
			}
			fight.EndTurn();
			script?.Add("keyname:Space;idle");
		}
		return new Result(fight.Status, fight.Turn, startHp - fight.Hp, best);
	}

	sealed record Option(Cell? Move, int Slot, Cell Target, double Score);

	static Option? BestOption(Fight fight, bool lookahead)
	{
		Option? best = null;
		var cells = fight.ReachableCells().Keys.Select(c => (Cell?)c).Prepend(null);
		foreach (var move in cells)
		{
			var moved = fight.Clone();
			if (move is { } cell)
				moved.Move(cell);
			for (var slot = 0; slot < moved.Bar.Count; slot++)
			{
				foreach (var target in moved.CastTargets(slot))
				{
					var after = moved.Clone();
					after.Cast(slot, target);
					var score = Value(fight, after);
					if (lookahead && score <= 0 && after.Status == FightStatus.Playing)
						score = 0.9 * (BestOption(after, lookahead: false)?.Score ?? 0);
					if (best is null || score > best.Score)
						best = new Option(move, slot, target, score);
				}
			}
		}
		return best;
	}

	static double Value(Fight before, Fight after) =>
		after.Status == FightStatus.Won ? 1e12
		: after.Status == FightStatus.Lost ? -1e12
		: before.TotalHp - after.TotalHp + 50.0 * (before.Units.Count - after.Units.Count) - 20.0 * (before.Hp - after.Hp);

	static Cell? SafestCell(Fight fight)
	{
		Cell? best = null;
		var bestLoss = Loss(fight, null);
		foreach (var cell in fight.ReachableCells().Keys)
		{
			var loss = Loss(fight, cell);
			if (loss < bestLoss)
				(best, bestLoss) = (cell, loss);
		}
		return best;
	}

	static int Loss(Fight fight, Cell? move)
	{
		var trial = fight.Clone();
		if (move is { } cell)
			trial.Move(cell);
		var hp = trial.Hp;
		trial.EndTurn();
		return hp - trial.Hp;
	}
}
