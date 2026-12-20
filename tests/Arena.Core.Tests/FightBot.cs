using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Core.Tests;

/// <summary>
/// A simulated player for tuning fights. Each turn it plans: a beam over sequences of (walk, cast), each scored by the
/// enemy HP it removes and the kills, minus what ending the turn would cost (walking to the safest reachable cell).
/// It sees combos within a turn (a push that turns a back, then strikes in the turn's Mult) but not across turns. Not
/// a great player: a floor that a human should beat.
/// </summary>
static class FightBot
{
	public sealed record Result(FightStatus Status, int Turns, int HpLost, long BestCast);

	/// <summary>A plan for the turn: the fight after it, the steps to replay on the real fight, and the script.</summary>
	sealed record Plan(Fight Fight, List<Func<Fight, IReadOnlyList<FightEvent>>> Steps, List<string> Script, double Value);

	/// <param name="script">Receives the bot's play as steps of the game's <c>--play</c> option, to watch it on screen.</param>
	/// <param name="log">Receives every event of the real fight, for statistics.</param>
	public static Result Play(Fight fight, int maxTurns = 15, List<string>? script = null, int width = 14, int depth = 5,
		List<FightEvent>? log = null)
	{
		var startHp = fight.Hp;
		while (fight.Status == FightStatus.Playing && fight.Turn <= maxTurns)
		{
			var plan = BestTurn(fight, width, depth);
			script?.AddRange(plan.Script);
			foreach (var step in plan.Steps)
			{
				var events = step(fight);
				log?.AddRange(events);
			}
		}
		return new Result(fight.Status, fight.Turn, startHp - fight.Hp, fight.BestTurn);
	}

	static Plan BestTurn(Fight start, int width, int depth)
	{
		var layer = new List<Plan> { new(start.Clone(), [], [], 0) };
		Plan? best = null;
		for (var d = 0; d <= depth && layer.Count > 0; d++)
		{
			var children = new Dictionary<string, Plan>();
			foreach (var p in layer)
			{
				var end = Close(start, p);
				if (best is null || end.Value > best.Value)
					best = end;
				if (d == depth || p.Fight.Status != FightStatus.Playing)
					continue;
				foreach (var child in Casts(start, p))
					children.TryAdd(Key(child.Fight), child);
			}
			layer = children.Values.OrderByDescending(p => p.Value).Take(width).ToList();
		}
		return best!;
	}

	/// <summary>Ends the turn on the reachable cell where the enemies hurt least (ties: nearest an enemy).</summary>
	static Plan Close(Fight start, Plan p)
	{
		var f = p.Fight;
		if (f.Status != FightStatus.Playing)
			return p;
		Cell? best = null;
		var bestKey = (f.Danger(f.Hero), Nearest(f, f.Hero));
		foreach (var cell in f.ReachableCells().Keys)
		{
			var key = (f.Danger(cell), Nearest(f, cell));
			if (key.CompareTo(bestKey) < 0)
				(best, bestKey) = (cell, key);
		}
		var after = f.Clone();
		var script = new List<string>(p.Script);
		var steps = new List<Func<Fight, IReadOnlyList<FightEvent>>>(p.Steps);
		if (best is { } c)
		{
			after.Move(c);
			steps.Add(x => x.Move(c));
			script.Add($"cell:{c.X},{c.Y};idle");
		}
		after.EndTurn();
		steps.Add(x => x.EndTurn());
		script.Add("keyname:Space;idle");
		return new Plan(after, steps, script, Value(start, after));
	}

	static IEnumerable<Plan> Casts(Fight start, Plan p)
	{
		var f = p.Fight;
		foreach (var move in f.ReachableCells().Keys.Select(c => (Cell?)c).Prepend(null))
		{
			var moved = f.Clone();
			if (move is { } m)
				moved.Move(m);
			for (var slot = 0; slot < moved.Bar.Count; slot++)
			{
				foreach (var target in moved.CastTargets(slot))
				{
					var after = moved.Clone();
					var events = after.Cast(slot, target);
					if (!events.Any(e => e is Hit or UnitMoved or UnitTurned or Placed or HeroMoved or Gained))
						continue;
					var script = new List<string>(p.Script);
					var steps = new List<Func<Fight, IReadOnlyList<FightEvent>>>(p.Steps);
					if (move is { } c)
					{
						script.Add($"cell:{c.X},{c.Y};idle");
						steps.Add(x => x.Move(c));
					}
					var (s, t) = (slot, target);
					steps.Add(x => x.Cast(s, t));
					script.Add($"key:{slot + 1};cell:{target.X},{target.Y};idle");
					// A setup (a turn, a placed bomb, a higher Mult) is worth a little before it pays.
					var value = Value(start, after) + 2.0 * (after.TurnMult - 1) + 0.5 * after.ActionPoints;
					yield return new Plan(after, steps, script, value);
				}
			}
		}
	}

	static long EnemyHp(Fight f) => f.Enemies.Sum(u => u.Hp);

	static double Value(Fight before, Fight after) =>
		after.Status == FightStatus.Won ? 1e12 - 15.0 * (before.Hp - after.Hp)
		: after.Status == FightStatus.Lost ? -1e12
		: EnemyHp(before) - EnemyHp(after) + 40.0 * (before.Enemies.Count() - after.Enemies.Count()) - 15.0 * (before.Hp - after.Hp);

	static int Nearest(Fight fight, Cell c) => fight.Enemies.Select(u => u.Cell.Manhattan(c)).DefaultIfEmpty(0).Min();

	static string Key(Fight f) =>
		$"{f.Hero}|{f.ActionPoints}|{f.MovementPoints}|{f.Hp}|{f.TurnMult}|{string.Join(";", f.Units.Select(u => $"{u.Id}{u.Cell}{u.Hp}{u.Facing}"))}|{f.Rocks.Count}|{f.Runes.Count}";
}
