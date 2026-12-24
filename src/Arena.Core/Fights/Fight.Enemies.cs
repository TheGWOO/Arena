using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

// The enemies: their steps and damage this turn, their reach, and where they go in the enemy phase.
public sealed partial class Fight
{
	/// <summary>The strongest living ally leading this unit. Recheck after each casualty, even mid-phase.</summary>
	public Unit? LeaderOf(Unit enemy)
	{
		if (enemy.Slowed || enemy.Def.Steps == 0)
			return null;
		Unit? leader = null;
		foreach (var other in units)
			if (other != enemy && other.Def.AllySteps > (leader?.Def.AllySteps ?? 0))
				leader = other;
		return leader;
	}

	/// <summary>Fury and leadership extend a walk. Neither frees a slowed enemy.</summary>
	public int StepsOf(Unit enemy) => enemy.Slowed || enemy.Def.Steps == 0
		? 0 : enemy.Def.Steps + Fury + (LeaderOf(enemy)?.Def.AllySteps ?? 0);

	/// <summary>Strongest living ally with sight of the hero. Ranged attacks still need their own clear line.</summary>
	public Unit? SpotterOf(Unit shooter) => SpotterOf(shooter, shooter.Cell, Hero);

	Unit? SpotterOf(Unit shooter, Cell from, Cell target)
	{
		if (shooter.Def.Attack != Attack.Ranged)
			return null;
		Unit? best = null;
		foreach (var ally in units)
			if (ally != shooter && ally.Def.AllyRange > (best?.Def.AllyRange ?? 0)
				&& ClearSight(ally.Cell, target, shooter, from))
				best = ally;
		return best;
	}

	int MaxRange(Unit enemy, Cell from, Cell target) =>
		enemy.Def.RangeMax + (SpotterOf(enemy, from, target)?.Def.AllyRange ?? 0);

	/// <summary>The damage an enemy deals this turn, with the stage's scale and the fury.</summary>
	public int DamageOf(Unit enemy) => (int)((long)enemy.Damage * (100 + Rules.FuryDamage * Fury) / 100);

	/// <summary>The cells from which this enemy alone could strike the hero next phase: its reach, shown on hover.</summary>
	public IReadOnlySet<Cell> Reach(Unit enemy)
	{
		var reach = new HashSet<Cell>();
		if (enemy.Def.Attack == Attack.None)
			return reach;
		// A charger charges from where it stands; the others walk, then strike.
		var from = enemy.Def.Attack == Attack.Charge
			? [enemy.Cell]
			: PathsWithin(enemy, StepsOf(enemy), heroBlocks: false).Keys.ToList();
		for (var y = 0; y < Size; y++)
		{
			for (var x = 0; x < Size; x++)
			{
				var c = new Cell(x, y);
				if (rocks.Contains(c) || UnitAt(c) is { } u && u != enemy)
					continue;
				if (from.Any(f => f != c && StrikesFrom(enemy, f, c)))
					reach.Add(c);
			}
		}
		return reach;
	}

	/// <summary>Whether an enemy standing on one cell can strike a target cell (a charger: start its charge there).</summary>
	bool StrikesFrom(Unit enemy, Cell from, Cell target) => enemy.Def.Attack switch
	{
		Attack.Melee => from.IsAdjacent(target),
		Attack.Ranged => from.Manhattan(target) is var d && d >= enemy.Def.RangeMin
			&& (d <= enemy.Def.RangeMax || d <= MaxRange(enemy, from, target))
			&& ClearSight(from, target, enemy, null),
		Attack.Charge => ChargePath(enemy, from, target) is not null,
		_ => false,
	};

	/// <summary>Whether the enemy's blow lands on the target from this cell: a charger's only next to it.</summary>
	bool LandsFrom(Unit enemy, Cell from, Cell target) =>
		enemy.Def.Attack == Attack.Charge ? from.IsAdjacent(target) : StrikesFrom(enemy, from, target);

	/// <summary>
	/// A charge's cells, from (not including) a start to next to the target in a straight line, or null if not aligned or
	/// a rock, crate, unit or the hero stands between. Holes don't stop it: the charger falls in.
	/// </summary>
	List<Cell>? ChargePath(Unit enemy, Cell from, Cell target)
	{
		if (from == target || from.LineTo(target) is not { } d)
			return null;
		var path = new List<Cell>();
		for (var c = from + d.Offset(); c != target; c += d.Offset())
		{
			if (rocks.Contains(c) || c == Hero || UnitAt(c) is { } u && u != enemy)
				return null;
			path.Add(c);
		}
		return path;
	}

	/// <summary>Whether the unit may walk on this cell: not a rock, nor a hole unless it flies.</summary>
	bool Walks(Unit unit, Cell c) => InBounds(c) && !rocks.Contains(c) && (!holes.Contains(c) || unit.Def.Has(Quirk.Flies));

	/// <summary>
	/// Where the enemy goes this phase: the nearest cell from which it can strike the hero; else the cell that brings it
	/// closest by the path around rocks and objects (see <see cref="Distances"/>), then the nearest.
	/// </summary>
	(IReadOnlyList<Cell> Path, bool Strikes) PlanTurn(Unit enemy)
	{
		if (enemy.Def.Attack == Attack.Charge && ChargePath(enemy, enemy.Cell, Hero) is { } charge)
			return (enemy.Slowed ? [] : charge, true);
		var paths = PathsWithin(enemy, StepsOf(enemy), heroBlocks: true);
		var striking = paths.Where(p => StrikesFrom(enemy, p.Key, Hero)).OrderBy(p => p.Value.Count).FirstOrDefault();
		if (striking.Value is not null)
			// A charger only walks into line this phase; it charges the next.
			return (striking.Value, enemy.Def.Attack != Attack.Charge);
		var distances = Distances(enemy);
		var best = paths
			.OrderBy(p => distances.TryGetValue(p.Key, out var d) ? d : 1000 + Approach(enemy, p.Key))
			.ThenBy(p => p.Value.Count).First();
		return (best.Value, false);
	}

	/// <summary>
	/// For each cell, how many steps the enemy needs from there to a cell where it could strike the hero, walking around
	/// rocks, holes and objects; other enemies count as passable, since they move too.
	/// </summary>
	Dictionary<Cell, int> Distances(Unit enemy)
	{
		var distances = new Dictionary<Cell, int>();
		var frontier = new Queue<Cell>();
		for (var y = 0; y < Size; y++)
		{
			for (var x = 0; x < Size; x++)
			{
				var c = new Cell(x, y);
				if (Walkable(c) && StrikesFrom(enemy, c, Hero))
				{
					distances[c] = 0;
					frontier.Enqueue(c);
				}
			}
		}
		while (frontier.Count > 0)
		{
			var cell = frontier.Dequeue();
			foreach (var d in Directions.All)
			{
				var next = cell + d.Offset();
				if (!distances.ContainsKey(next) && Walkable(next))
				{
					distances[next] = distances[cell] + 1;
					frontier.Enqueue(next);
				}
			}
		}
		return distances;

		bool Walkable(Cell c) => Walks(enemy, c) && c != Hero && UnitAt(c) is not { IsObject: true };
	}

	int Approach(Unit enemy, Cell c)
	{
		var d = c.Manhattan(Hero);
		if (enemy.Def.Attack != Attack.Ranged)
			return d;
		var max = MaxRange(enemy, c, Hero);
		return d > max ? d - max : d < enemy.Def.RangeMin ? enemy.Def.RangeMin - d : 0;
	}

	/// <summary>Every cell the unit can walk to within a number of steps, with the cells of the first shortest path to it.</summary>
	Dictionary<Cell, IReadOnlyList<Cell>> PathsWithin(Unit u, int steps, bool heroBlocks)
	{
		var paths = new Dictionary<Cell, IReadOnlyList<Cell>> { [u.Cell] = [] };
		var frontier = new Queue<Cell>();
		frontier.Enqueue(u.Cell);
		while (frontier.Count > 0)
		{
			var cell = frontier.Dequeue();
			if (paths[cell].Count == steps)
				continue;
			foreach (var d in Directions.All)
			{
				var next = cell + d.Offset();
				if (paths.ContainsKey(next) || !Walks(u, next) || heroBlocks && next == Hero)
					continue;
				if (UnitAt(next) is { } other && other != u)
					continue;
				paths[next] = [.. paths[cell], next];
				frontier.Enqueue(next);
			}
		}
		return paths;
	}
}
