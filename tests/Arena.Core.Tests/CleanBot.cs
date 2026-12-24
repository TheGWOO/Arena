using Arena.Core.Fights;

namespace Arena.Core.Tests;

/// <summary>
/// A planner that looks for a clean win: finishing with at least the starting HP. Each turn it searches sequences of
/// (walk, cast) with a beam, keeps only the plans that end the turn on a cell no enemy can hurt, then carries the best
/// plans to the next turn. If it finds one, a good player can win the fight cleanly; the script replays it on screen.
/// </summary>
static class CleanBot
{
	public sealed record Result(bool Clean, int Turns, IReadOnlyList<string> Script);

	sealed record Plan(Fight Fight, List<string> Script, int StartHp);

	public static Result Solve(Fight start, int maxTurns = 8, int beam = 24, int width = 40, int depth = 5)
	{
		var frontier = new List<Plan> { new(start.Clone(), [], start.Hp) };
		for (var turn = 1; turn <= maxTurns && frontier.Count > 0; turn++)
		{
			var next = new Dictionary<string, Plan>();
			foreach (var plan in frontier)
			{
				foreach (var done in Turn(plan, width, depth))
				{
					if (done.Fight.Status == FightStatus.Won && done.Fight.Hp >= plan.StartHp)
						return new Result(true, done.Fight.Turn - start.Turn + 1, done.Script);
					if (done.Fight.Status == FightStatus.Playing && done.Fight.Hp >= plan.StartHp)
						next.TryAdd(BotMoves.Key(done.Fight), done);
				}
			}
			frontier = next.Values.OrderBy(p => Score(p.Fight)).Take(beam).ToList();
		}
		return new Result(false, maxTurns, []);
	}

	/// <summary>Every way this turn can end cleanly, from the beam of casting sequences.</summary>
	static IEnumerable<Plan> Turn(Plan plan, int width, int depth)
	{
		var layer = new List<Plan> { plan };
		var ends = new List<Plan>();
		for (var d = 0; d <= depth && layer.Count > 0; d++)
		{
			var children = new Dictionary<string, Plan>();
			foreach (var p in layer)
			{
				if (p.Fight.Status != FightStatus.Playing)
				{
					ends.Add(p);
					continue;
				}
				ends.AddRange(Close(p));
				if (d == depth)
					continue;
				foreach (var child in Casts(p))
					children.TryAdd(BotMoves.Key(child.Fight), child);
			}
			layer = children.Values.OrderBy(p => Score(BotMoves.ProjectDelayed(p.Fight))).Take(width).ToList();
		}
		return ends;
	}

	/// <summary>Walk to a cell no enemy can hurt, and end the turn there.</summary>
	static IEnumerable<Plan> Close(Plan p)
	{
		var f = p.Fight;
		foreach (var cell in f.ReachableCells().Keys.Prepend(f.Hero))
		{
			if (f.Danger(cell) > 0)
				continue;
			var after = f.Clone();
			var script = new List<string>(p.Script);
			if (cell != f.Hero)
			{
				after.Move(cell);
				script.Add($"cell:{cell.X},{cell.Y};idle");
			}
			after.EndTurn();
			script.Add("keyname:Space;idle");
			yield return p with { Fight = after, Script = script };
		}
	}

	/// <summary>Every legal cast from where the hero stands, or after a walk.</summary>
	static IEnumerable<Plan> Casts(Plan p) =>
		BotMoves.Casts(p.Fight).Select(cast => p with { Fight = cast.After, Script = [.. p.Script, .. BotMoves.Script(cast)] });

	static double Score(Fight f) =>
		f.Enemies.Sum(u => (double)u.Hp) + 30 * f.Enemies.Count() - 0.5 * f.TurnMult - 0.1 * f.ActionPoints + 5 * (f.MaxHp - f.Hp);

}
