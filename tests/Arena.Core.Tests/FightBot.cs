using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Core.Tests;

/// <summary>
/// A simulated player for tuning fights. Each turn it searches sequences of (walk, cast) with a beam.
/// It scores damage, kills, marks and HP lost through the next turn's opening, including delayed strikes.
/// </summary>
static class FightBot
{
	public sealed record Result(FightStatus Status, int Turns, int HpLost, long BestTurn)
	{
		// At the limit the next turn has started, but the bot has played none of it.
		public int TurnsPlayed => Status == FightStatus.Playing ? Turns - 1 : Turns;
	}

	/// <summary>A plan for the turn: the fight after it, the steps to replay on the real fight, and the script.</summary>
	sealed record Plan(Fight Fight, List<Func<Fight, IReadOnlyList<FightEvent>>> Steps, List<string> Script, double Value);

	readonly record struct Search(double HpWeight, bool ReverseTies, bool Legacy);

	/// <param name="script">Receives the bot's play as steps of the game's <c>--play</c> option, to watch it on screen.</param>
	/// <param name="log">Receives every event of the real fight, for statistics.</param>
	/// <param name="onAction">One batch per move, cast or end of turn, including any resulting chain.</param>
	/// <param name="hpWeight">Cost per HP lost, including HP spent on spells.</param>
	/// <param name="reverseTies">Reverse the beam's stable order among equal scores.</param>
	/// <param name="legacy">Use the archived policy, including its event filter, merge key and scoring.</param>
	public static Result Play(Fight fight, int maxTurns = 15, List<string>? script = null, int width = 14, int depth = 5,
		List<FightEvent>? log = null, Action<IReadOnlyList<FightEvent>>? onAction = null,
		double hpWeight = 15, bool reverseTies = false, bool legacy = false)
	{
		var search = legacy ? new Search(15, false, true) : new Search(hpWeight, reverseTies, false);
		var startHp = fight.Hp;
		while (fight.Status == FightStatus.Playing && fight.Turn <= maxTurns)
		{
			var plan = BestTurn(fight, width, depth, search);
			script?.AddRange(plan.Script);
			foreach (var step in plan.Steps)
			{
				var events = step(fight);
				log?.AddRange(events);
				onAction?.Invoke(events);
			}
		}
		return new Result(fight.Status, fight.Turn, startHp - fight.Hp, fight.BestTurn);
	}

	static Plan BestTurn(Fight start, int width, int depth, Search search)
	{
		var layer = new List<Plan> { new(start.Clone(), [], [], 0) };
		Plan? best = null;
		for (var d = 0; d <= depth && layer.Count > 0; d++)
		{
			var children = new Dictionary<string, Plan>();
			foreach (var p in layer)
			{
				var end = Close(start, p, search);
				if (best is null || end.Value > best.Value)
					best = end;
				if (d == depth || p.Fight.Status != FightStatus.Playing)
					continue;
				foreach (var child in Casts(start, p, search))
					children.TryAdd(BotMoves.Key(child.Fight, search.Legacy), child);
			}
			var ranked = search.ReverseTies ? children.Values.Reverse() : children.Values;
			layer = ranked.OrderByDescending(p => p.Value).Take(width).ToList();
		}
		return best!;
	}

	/// <summary>Retreat to minimise injury. With a pending strike, the retreat also determines who it hits.</summary>
	static Plan Close(Fight start, Plan p, Search search)
	{
		var f = p.Fight;
		if (f.Status != FightStatus.Playing)
			return p;
		if (!search.Legacy && f.Delayed.Count > 0)
		{
			var ends = f.ReachableCells().Keys.Select(c => (Cell?)c).Prepend(null);
			return ends.Select(cell => Finish(start, p, cell, search)).MaxBy(end => end.Value)!;
		}
		Cell? best = null;
		var bestKey = (f.Danger(f.Hero), Nearest(f, f.Hero));
		foreach (var cell in f.ReachableCells().Keys)
		{
			var key = (f.Danger(cell), Nearest(f, cell));
			if (key.CompareTo(bestKey) < 0)
				(best, bestKey) = (cell, key);
		}
		return Finish(start, p, best, search);
	}

	static Plan Finish(Fight start, Plan p, Cell? best, Search search)
	{
		var after = p.Fight.Clone();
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
		return new Plan(after, steps, script, Value(start, after, search));
	}

	static IEnumerable<Plan> Casts(Fight start, Plan p, Search search)
	{
		foreach (var cast in BotMoves.Casts(p.Fight, search.Legacy))
		{
			var steps = new List<Func<Fight, IReadOnlyList<FightEvent>>>(p.Steps);
			if (cast.Move is { } c)
				steps.Add(x => x.Move(c));
			steps.Add(x => x.Cast(cast.Slot, cast.Target));
			var after = cast.After;
			yield return new Plan(after, steps, [.. p.Script, .. BotMoves.Script(cast)], Rank(start, after, search));
		}
	}

	static double Rank(Fight start, Fight after, Search search)
	{
		var projection = search.Legacy ? after : BotMoves.ProjectDelayed(after);
		var value = Value(start, projection, search);
		if (!search.Legacy && projection.Status != FightStatus.Playing)
			return value;
		value = value + 2.0 * (after.TurnMult - 1) + 0.5 * after.ActionPoints;
		if (search.Legacy)
			return value;
		// Give Rage a chance to pay off before pruning. Close always charges the full HP cost.
		for (var slot = 0; slot < after.Bar.Count; slot++)
			if (after.Bar[slot] is { Effect: SpellEffect.Rage } rage)
				value += search.HpWeight * rage.Amount * (after.UsesThisTurn(slot) - start.UsesThisTurn(slot));
		return value;
	}

	static long EnemyHp(Fight f) => f.Enemies.Sum(u => u.Hp);

	static double Value(Fight before, Fight after, Search search) =>
		after.Status == FightStatus.Won ? 1e12 - search.HpWeight * (before.Hp - after.Hp)
		: after.Status == FightStatus.Lost ? -1e12
		: EnemyHp(before) - EnemyHp(after) + 40.0 * (before.Enemies.Count() - after.Enemies.Count()) - search.HpWeight * (before.Hp - after.Hp)
			+ 40.0 * (Prey(after) - Prey(before));

	/// <summary>A living prey is worth a kill: its mark pays on the next hit, which the search may not reach.</summary>
	static int Prey(Fight fight) => fight.Enemies.Any(u => u.Prey) ? 1 : 0;

	static int Nearest(Fight fight, Cell c) => fight.Enemies.Select(u => u.Cell.Manhattan(c)).DefaultIfEmpty(0).Min();

}
