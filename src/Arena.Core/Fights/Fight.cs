using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>
/// One fight (tableau): the hero moves and casts from a fixed bar until no enemy is left, while the enemies act on
/// their shown intents (docs/design/fight.md). Deterministic. Every action returns the events it caused, in order; an
/// illegal action throws, so the game checks first.
/// </summary>
public sealed class Fight
{
	readonly Rules rules;
	readonly List<Unit> units;
	readonly HashSet<Cell> rocks;
	readonly HashSet<int> usedSlots;
	readonly Stack<(Cell Hero, int Mp)> moves;
	bool geometryOnly;

	Fight(Rules rules, HeroDef hero, IReadOnlyList<SpellDef> bar, TableauDef tableau)
	{
		this.rules = rules;
		HeroDef = hero;
		Bar = bar;
		Tableau = tableau;
		units = [];
		rocks = [];
		usedSlots = [];
		moves = [];
	}

	Fight(Fight other)
	{
		rules = other.rules;
		HeroDef = other.HeroDef;
		Bar = other.Bar;
		Tableau = other.Tableau;
		units = other.units.Select(u => u.Clone()).ToList();
		rocks = [.. other.rocks];
		usedSlots = [.. other.usedSlots];
		moves = new Stack<(Cell, int)>(other.moves.Reverse());
		Hero = other.Hero;
		Hp = other.Hp;
		ActionPoints = other.ActionPoints;
		MovementPoints = other.MovementPoints;
		Turn = other.Turn;
		Status = other.Status;
		StartTotalHp = other.StartTotalHp;
	}

	public HeroDef HeroDef { get; }
	public IReadOnlyList<SpellDef> Bar { get; }
	public TableauDef Tableau { get; }
	public Rules Rules => rules;
	public int Size => rules.GridSize;
	public Cell Hero { get; private set; }
	public int Hp { get; private set; }
	public int MaxHp => HeroDef.Hp;
	public int ActionPoints { get; private set; }
	public int MovementPoints { get; private set; }
	public int Turn { get; private set; }
	public FightStatus Status { get; private set; }
	public IReadOnlyList<Unit> Units => units;
	public IReadOnlyCollection<Cell> Rocks => rocks;

	/// <summary>The tableau's bar: the sum of its enemies' HP, at the start and now.</summary>
	public long StartTotalHp { get; private set; }

	public long TotalHp => units.Sum(u => u.Hp);

	public static Fight Start(GameContent content, TableauDef tableau, HeroDef? hero = null, int? heroHp = null)
	{
		hero ??= content.Heroes[0];
		var fight = new Fight(content.Rules, hero, hero.Bar.Select(id => content.Spells[id]).ToList(), tableau);
		var nextId = 0;
		var order = 0;
		for (var y = 0; y < tableau.Layout.Count; y++)
		{
			for (var x = 0; x < tableau.Layout[y].Length; x++)
			{
				var cell = new Cell(x, y);
				var glyph = tableau.Layout[y][x];
				if (glyph == GameContent.Rock)
					fight.rocks.Add(cell);
				else if (glyph == GameContent.HeroGlyph)
					fight.Hero = cell;
				else if (content.EnemyByGlyph(glyph) is { } def)
					fight.units.Add(new Unit(++nextId, def, cell, Direction.Down, def.Behaviour == Behaviour.Inert ? 0 : ++order));
			}
		}
		fight.Hp = heroHp ?? hero.Hp;
		fight.StartTotalHp = fight.TotalHp;
		fight.Turn = 1;
		fight.StartTurn();
		fight.PlanAll([]);
		return fight;
	}

	/// <summary>An independent copy, for previews and bots: acting on it leaves this fight untouched.</summary>
	public Fight Clone() => new(this);

	// ---- Queries ----

	public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Size && c.Y < Size;

	public Unit? UnitAt(Cell c) => units.FirstOrDefault(u => u.Cell == c);

	public Unit? UnitById(int id) => units.FirstOrDefault(u => u.Id == id);

	public bool IsRock(Cell c) => rocks.Contains(c);

	public bool IsFree(Cell c) => InBounds(c) && !rocks.Contains(c) && c != Hero && UnitAt(c) is null;

	/// <summary>Whether the hero stands in the unit's back half-plane.</summary>
	public bool IsBehind(Unit u) => Dot(u) < 0;

	/// <summary>Whether the hero stands in the unit's front half-plane.</summary>
	public bool IsInFront(Unit u) => Dot(u) > 0;

	int Dot(Unit u)
	{
		var v = Hero - u.Cell;
		var f = u.Facing.Offset();
		return v.X * f.X + v.Y * f.Y;
	}

	public bool IsUsed(int slot) => usedSlots.Contains(slot);

	public bool CanUndo => Status == FightStatus.Playing && moves.Count > 0;

	/// <summary>The cells the hero can walk to with the MP left, with each one's cost in MP.</summary>
	public IReadOnlyDictionary<Cell, int> ReachableCells()
	{
		var costs = new Dictionary<Cell, int>();
		if (Status != FightStatus.Playing)
			return costs;
		var frontier = new Queue<Cell>();
		frontier.Enqueue(Hero);
		var seen = new Dictionary<Cell, int> { [Hero] = 0 };
		while (frontier.Count > 0)
		{
			var cell = frontier.Dequeue();
			var cost = seen[cell];
			if (cost == MovementPoints)
				continue;
			foreach (var d in Directions.All)
			{
				var next = cell + d.Offset();
				if (seen.ContainsKey(next) || !IsFree(next))
					continue;
				seen[next] = cost + 1;
				costs[next] = cost + 1;
				frontier.Enqueue(next);
			}
		}
		return costs;
	}

	public bool CanCast(int slot) =>
		Status == FightStatus.Playing && slot >= 0 && slot < Bar.Count && !usedSlots.Contains(slot)
		&& Bar[slot].Cost <= ActionPoints;

	/// <summary>The cells the player may aim the spell in this slot at (empty if it cannot be cast).</summary>
	public IReadOnlyList<Cell> CastTargets(int slot)
	{
		if (!CanCast(slot))
			return [];
		var spell = Bar[slot];
		var cells = new List<Cell>();
		foreach (var d in Directions.All)
		{
			switch (spell.Pattern)
			{
				case SpellPattern.Melee:
					if (UnitAt(Hero + d.Offset()) is not null)
						cells.Add(Hero + d.Offset());
					break;
				case SpellPattern.Line:
					var line = LineCells(Hero, d, spell.Range);
					if (line.Any(c => UnitAt(c) is not null))
						cells.AddRange(line);
					break;
				case SpellPattern.Charge:
					for (var k = 1; k <= spell.Range + 1; k++)
					{
						var c = Hero + d.Offset() * k;
						if (!InBounds(c) || rocks.Contains(c))
							break;
						if (UnitAt(c) is not null)
						{
							cells.Add(c);
							break;
						}
					}
					break;
				case SpellPattern.Leap:
					var landing = Hero + d.Offset() * spell.Range;
					if (IsFree(landing))
						cells.Add(landing);
					break;
			}
		}
		return cells;
	}

	/// <summary>Cells in a line from (not including) a start, up to a range, stopped by the edge or a rock.</summary>
	public IReadOnlyList<Cell> LineCells(Cell from, Direction d, int range)
	{
		var cells = new List<Cell>();
		for (var k = 1; k <= range; k++)
		{
			var c = from + d.Offset() * k;
			if (!InBounds(c) || rocks.Contains(c))
				break;
			cells.Add(c);
		}
		return cells;
	}

	/// <summary>Where an enemy's intent takes it from where it stands now, and the cells it will strike.</summary>
	public (IReadOnlyList<Cell> Path, IReadOnlyList<Cell> Strike) IntentCells(Unit u)
	{
		if (u.Intent is not { } intent)
			return ([], []);
		var path = new List<Cell>();
		var cell = u.Cell;
		foreach (var d in intent.Steps)
		{
			var next = cell + d.Offset();
			if (!IsFreeFor(u, next))
				break;
			cell = next;
			path.Add(cell);
		}
		return (path, StrikeCells(u, cell, intent.Strike));
	}

	/// <summary>A dry run of a cast: what it would touch, without the damage or the kills.</summary>
	public CastPreview Preview(int slot, Cell target)
	{
		var dry = Clone();
		dry.geometryOnly = true;
		return CastPreview.From(Bar[slot], dry.Cast(slot, target));
	}

	// ---- Actions ----

	public IReadOnlyList<FightEvent> Move(Cell to)
	{
		if (!ReachableCells().TryGetValue(to, out var cost))
			throw new InvalidOperationException($"The hero cannot reach {to}.");
		moves.Push((Hero, MovementPoints));
		var from = Hero;
		Hero = to;
		MovementPoints -= cost;
		return [new HeroMoved(from, to)];
	}

	/// <summary>Takes back the last move; moves are free to undo until a spell is cast or the turn ends.</summary>
	public IReadOnlyList<FightEvent> Undo()
	{
		if (!CanUndo)
			throw new InvalidOperationException("Nothing to undo.");
		var (cell, mp) = moves.Pop();
		var from = Hero;
		Hero = cell;
		MovementPoints = mp;
		return [new HeroMoved(from, cell)];
	}

	public IReadOnlyList<FightEvent> Cast(int slot, Cell target)
	{
		if (!CastTargets(slot).Contains(target))
			throw new InvalidOperationException($"Slot {slot} cannot be cast at {target}.");
		var spell = Bar[slot];
		var direction = Hero.LineTo(target)!.Value;
		var action = new Action(this, chain: rules.ChainMult);
		action.Events.Add(new SpellCast(slot, spell, target, direction));

		ActionPoints -= spell.Cost;
		usedSlots.Add(slot);
		moves.Clear();

		var struck = new List<Unit>();
		switch (spell.Pattern)
		{
			case SpellPattern.Melee:
				struck.Add(UnitAt(target)!);
				break;
			case SpellPattern.Line:
				struck.AddRange(LineCells(Hero, direction, spell.Range).Select(UnitAt).OfType<Unit>());
				break;
			case SpellPattern.Charge:
				var start = Hero;
				while (Hero + direction.Offset() != target)
					Hero += direction.Offset();
				if (Hero != start)
					action.Events.Add(new HeroMoved(start, Hero));
				struck.Add(UnitAt(target)!);
				break;
			case SpellPattern.Leap:
				action.Events.Add(new HeroMoved(Hero, target, Leap: true));
				Hero = target;
				break;
		}

		foreach (var unit in struck)
		{
			if (!units.Contains(unit))
				continue;
			if (spell.Base > 0)
				SpellHit(action, unit, spell.Base);
			if (spell.Push > 0 && units.Contains(unit))
				Push(action, unit, direction, spell.Push);
			Explode(action);
		}

		CheckEnd(action.Events);
		return action.Events;
	}

	public IReadOnlyList<FightEvent> EndTurn()
	{
		if (Status != FightStatus.Playing)
			throw new InvalidOperationException("The fight is over.");
		moves.Clear();
		var events = new List<FightEvent> { new EnemyPhaseStarted() };
		var crossfired = new HashSet<int>();

		foreach (var enemy in units.Where(u => u.Order > 0).OrderBy(u => u.Order).ToList())
		{
			if (!units.Contains(enemy) || enemy.Intent is not { } intent)
				continue;
			foreach (var d in intent.Steps)
			{
				var next = enemy.Cell + d.Offset();
				if (!IsFree(next))
					break;
				events.Add(new UnitMoved(enemy.Id, enemy.Cell, next, Pushed: false));
				enemy.Cell = next;
			}
			var cells = StrikeCells(enemy, enemy.Cell, intent.Strike);
			events.Add(new EnemyStruck(enemy.Id, cells, intent.Damage));
			var action = new Action(this, chain: false) { Events = events };
			foreach (var cell in cells)
			{
				if (cell == Hero)
					HurtHero(events, intent.Damage);
				else if (UnitAt(cell) is { } victim && victim != enemy && crossfired.Add(victim.Id))
					Deal(action, victim, HitKind.Crossfire, Crossfire(victim), 1, [], blocked: false);
			}
			Explode(action);
			if (CheckEnd(events))
				return events;
		}

		Turn++;
		StartTurn();
		PlanAll(events);
		events.Add(new TurnStarted(Turn));
		return events;
	}

	// ---- The cast's rules ----

	/// <summary>The running state of one action: the chain's Mult, the total, the kegs waiting to explode.</summary>
	sealed class Action(Fight fight, bool chain)
	{
		public Fight Fight { get; } = fight;
		public bool Chain { get; } = chain;
		public long Mult { get; set; } = 1;
		public long Total { get; set; }
		public List<FightEvent> Events { get; init; } = [];
		public Queue<Unit> Explosions { get; } = new();

		/// <summary>The Mult a hit forming these figures uses; with the chain, the figures also stay for later hits.</summary>
		public long MultFor(int figures, int figureMult)
		{
			if (!Chain)
				return 1 + (long)figures * figureMult;
			Mult += (long)figures * figureMult;
			return Mult;
		}
	}

	void SpellHit(Action action, Unit unit, long @base)
	{
		var figures = IsBehind(unit) ? new[] { Figure.Dos } : [];
		var blocked = unit.Def.Has(Quirk.FrontGuard) && IsInFront(unit);
		var mult = action.MultFor(figures.Length, rules.FigureMult);
		Deal(action, unit, HitKind.Spell, @base, mult, figures, blocked);
	}

	/// <summary>Pushes a unit; the cells it could not travel become an impact on it and on the unit it hits.</summary>
	void Push(Action action, Unit unit, Direction direction, int distance)
	{
		var from = unit.Cell;
		var cell = from;
		var moved = 0;
		while (moved < distance && IsFree(cell + direction.Offset()))
		{
			cell += direction.Offset();
			moved++;
		}
		if (moved > 0)
		{
			unit.Cell = cell;
			action.Events.Add(new UnitMoved(unit.Id, from, cell, Pushed: true));
		}
		var lost = distance - moved;
		if (lost == 0)
			return;
		var against = cell + direction.Offset();
		var other = UnitAt(against);
		action.Events.Add(new Impact(unit.Id, cell, against, other?.Id, lost));
		var mult = action.MultFor(1, rules.FigureMult);
		var @base = (long)lost * rules.ImpactBasePerCell;
		Deal(action, unit, HitKind.Impact, @base, mult, [Figure.Mur], blocked: false);
		if (other is not null && units.Contains(other))
			Deal(action, other, HitKind.Impact, @base, mult, [], blocked: false);
	}

	/// <summary>Every keg that died explodes, in order; an explosion that kills a keg queues it too.</summary>
	void Explode(Action action)
	{
		while (action.Explosions.TryDequeue(out var keg))
		{
			action.Events.Add(new Exploded(keg.Id, keg.Cell));
			var mult = action.Chain ? action.Mult : 1;
			foreach (var cell in Neighbours8(keg.Cell))
			{
				if (cell == Hero)
					HurtHero(action.Events, rules.ExplosionHeroDamage);
				else if (UnitAt(cell) is { } unit)
					Deal(action, unit, HitKind.Explosion, rules.ExplosionBase, mult, [], blocked: false);
			}
		}
	}

	void Deal(Action action, Unit unit, HitKind kind, long @base, long mult, IReadOnlyList<Figure> figures, bool blocked)
	{
		var damage = blocked ? 0 : @base * mult;
		if (!geometryOnly)
			unit.Hp = Math.Max(0, unit.Hp - damage);
		action.Total += damage;
		action.Events.Add(new Hit(unit.Id, unit.Cell, kind, @base, mult, damage, figures, blocked, unit.Hp, action.Total));
		if (unit.Hp > 0)
			return;
		units.Remove(unit);
		action.Events.Add(new UnitDefeated(unit.Id, unit.Cell));
		if (unit.Def.Has(Quirk.Explodes))
			action.Explosions.Enqueue(unit);
	}

	long Crossfire(Unit victim) => Math.Max(1, (victim.MaxHp * rules.CrossfirePercent + 99) / 100);

	void HurtHero(List<FightEvent> events, int amount)
	{
		if (geometryOnly || amount <= 0)
			return;
		Hp = Math.Max(0, Hp - amount);
		events.Add(new HeroHurt(amount, Hp));
	}

	bool CheckEnd(List<FightEvent> events)
	{
		if (Status != FightStatus.Playing || geometryOnly)
			return Status != FightStatus.Playing;
		if (Hp <= 0)
			Status = FightStatus.Lost;
		else if (units.Count == 0)
			Status = FightStatus.Won;
		else
			return false;
		events.Add(new FightEnded(Status));
		return true;
	}

	// ---- Enemies ----

	IReadOnlyList<Cell> StrikeCells(Unit u, Cell from, Direction d) => u.Def.Behaviour switch
	{
		Behaviour.Lancer => LineCells(from, d, Size),
		Behaviour.Brute when InBounds(from + d.Offset()) => [from + d.Offset()],
		_ => [],
	};

	bool IsFreeFor(Unit u, Cell c) => InBounds(c) && !rocks.Contains(c) && c != Hero && (UnitAt(c) is not { } other || other == u);

	void PlanAll(List<FightEvent> events)
	{
		foreach (var unit in units)
		{
			var facing = unit.Facing;
			if (unit.Def.Behaviour == Behaviour.Inert)
			{
				if (unit.Def.Has(Quirk.FacesHero) && unit.Cell.Toward(Hero) is { } d)
					facing = d;
			}
			else
			{
				unit.Intent = Plan(unit);
				facing = unit.Intent.Strike;
			}
			if (facing == unit.Facing)
				continue;
			unit.Facing = facing;
			events.Add(new UnitTurned(unit.Id, facing));
		}
	}

	/// <summary>
	/// The enemy picks the cell within its steps that best sets up a strike on the hero (adjacent for a brute,
	/// aligned with a clear line for a lancer); else it closes in. Ties go to the cell nearest the hero, then the
	/// fewest steps.
	/// </summary>
	Intent Plan(Unit u)
	{
		var paths = PathsWithin(u, u.Def.Steps);
		var best = paths
			.OrderBy(p => Sets(u, p.Key) ? 0 : 1)
			.ThenBy(p => Closeness(u, p.Key))
			.ThenBy(p => p.Key.Manhattan(Hero))
			.ThenBy(p => p.Value.Count)
			.First();
		var end = best.Key;
		var strike = (u.Def.Behaviour == Behaviour.Lancer ? end.LineTo(Hero) : null) ?? end.Toward(Hero) ?? u.Facing;
		return new Intent(best.Value, strike, u.Def.Damage);
	}

	/// <summary>How far a cell is from setting up a strike: the gap to the hero (a brute), to their row or column (a lancer).</summary>
	int Closeness(Unit u, Cell c)
	{
		if (u.Def.Behaviour != Behaviour.Lancer)
			return c.Manhattan(Hero);
		var gap = Math.Min(Math.Abs(c.X - Hero.X), Math.Abs(c.Y - Hero.Y));
		return gap == 0 ? 2 : gap; // aligned but blocked by a rock: worse than a cell beside the line
	}

	bool Sets(Unit u, Cell c) => u.Def.Behaviour switch
	{
		Behaviour.Brute => c.IsAdjacent(Hero),
		Behaviour.Lancer => c.LineTo(Hero) is { } d && LineCells(c, d, Size).Contains(Hero),
		_ => false,
	};

	/// <summary>Every cell the unit can reach within a number of steps, with the first shortest path to it.</summary>
	Dictionary<Cell, IReadOnlyList<Direction>> PathsWithin(Unit u, int steps)
	{
		var paths = new Dictionary<Cell, IReadOnlyList<Direction>> { [u.Cell] = [] };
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
				if (paths.ContainsKey(next) || !IsFreeFor(u, next))
					continue;
				paths[next] = [.. paths[cell], d];
				frontier.Enqueue(next);
			}
		}
		return paths;
	}

	void StartTurn()
	{
		ActionPoints = HeroDef.ActionPoints;
		MovementPoints = HeroDef.MovementPoints;
		usedSlots.Clear();
	}

	IEnumerable<Cell> Neighbours8(Cell c)
	{
		for (var dy = -1; dy <= 1; dy++)
		{
			for (var dx = -1; dx <= 1; dx++)
			{
				if ((dx, dy) != (0, 0) && InBounds(new Cell(c.X + dx, c.Y + dy)))
					yield return new Cell(c.X + dx, c.Y + dy);
			}
		}
	}
}
