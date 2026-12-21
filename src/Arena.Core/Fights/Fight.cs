using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>
/// One fight: the hero moves and casts from the bar until no enemy is left, while the enemies move and strike wherever
/// the hero ends the turn (docs/design/mechanics.md). Deterministic. Every action returns the events it caused, in
/// order; an illegal action throws, so the game checks first.
/// </summary>
public sealed class Fight
{
	readonly GameContent content;
	readonly List<Unit> units;
	readonly HashSet<Cell> rocks;
	readonly HashSet<Cell> runes;
	readonly Dictionary<int, int> uses;
	readonly Stack<(Cell Hero, int Mp)> moves;
	readonly IReadOnlyList<SpellDef> bar;
	int nextId;
	bool geometryOnly;

	Fight(GameContent content, Loadout loadout, TableauDef tableau)
	{
		this.content = content;
		Loadout = loadout;
		Tableau = tableau;
		units = [];
		rocks = [];
		runes = [];
		uses = [];
		moves = [];
		bar = loadout.Bar.Select(s => s.RangeBoostable && loadout.RangeBonus != 0 ? s with { RangeMax = s.RangeMax + loadout.RangeBonus } : s).ToList();
	}

	Fight(Fight other)
	{
		content = other.content;
		Loadout = other.Loadout;
		Tableau = other.Tableau;
		units = other.units.Select(u => u.Clone()).ToList();
		rocks = [.. other.rocks];
		runes = [.. other.runes];
		uses = new Dictionary<int, int>(other.uses);
		moves = new Stack<(Cell, int)>(other.moves.Reverse());
		bar = other.bar;
		nextId = other.nextId;
		TurnMult = other.TurnMult;
		TurnTotal = other.TurnTotal;
		BestTurn = other.BestTurn;
		StartEnemyHp = other.StartEnemyHp;
		Hero = other.Hero;
		Hp = other.Hp;
		ActionPoints = other.ActionPoints;
		MovementPoints = other.MovementPoints;
		Turn = other.Turn;
		Status = other.Status;
		Version = other.Version;
	}

	public Loadout Loadout { get; }
	/// <summary>The spells as cast in this fight: the loadout's bar, with the relics' range folded in.</summary>
	public IReadOnlyList<SpellDef> Bar => bar;
	public TableauDef Tableau { get; }
	public Rules Rules => content.Rules;
	public int Size => content.Rules.GridSize;
	public Cell Hero { get; private set; }
	public int Hp { get; private set; }
	public int MaxHp => Loadout.MaxHp;
	public int ActionPoints { get; private set; }
	public int MovementPoints { get; private set; }
	public int Turn { get; private set; }
	public FightStatus Status { get; private set; }

	/// <summary>
	/// The turn's Mult: every hit of the hero's turn uses it, and each figure (a hit from behind, a collision, an
	/// explosion) raises it for all the later hits of the turn. Back to 1 when the next turn starts.
	/// </summary>
	public long TurnMult { get; private set; } = 1;

	/// <summary>The damage dealt so far this turn, by the hero's casts and their bombs.</summary>
	public long TurnTotal { get; private set; }

	/// <summary>The best turn's total in this fight.</summary>
	public long BestTurn { get; private set; }

	/// <summary>The enemies' HP when the fight began: what a turn's total is measured against (<see cref="Significance"/>).</summary>
	public long StartEnemyHp { get; private set; }

	/// <summary>How much a hit of the hero's turn deserves (docs/design/significance.md).</summary>
	public Tier TierOf(Hit hit) => Significance.OfHit(Rules, hit.Mult);

	/// <summary>How much a turn's total deserves, against this fight's enemy HP.</summary>
	public Tier TierOfTurn(long total) => Significance.OfTurn(Rules, total, StartEnemyHp);

	/// <summary>The turns a fight should take; past it, the enemies grow fiercer each turn (<see cref="Fury"/>).</summary>
	public int Par => Tableau.Par > 0 ? Tableau.Par : Rules.Par;

	/// <summary>How many turns past the par this one is: each adds a step and half the damage to every enemy.</summary>
	public int Fury => Math.Max(0, Turn - Par);

	/// <summary>The steps an enemy walks this turn, with the fury.</summary>
	public int StepsOf(Unit enemy) => enemy.Def.Steps + (enemy.Def.Steps > 0 ? Fury : 0);

	/// <summary>The damage an enemy deals this turn, with the fury.</summary>
	public int DamageOf(Unit enemy) => enemy.Def.Damage * (100 + Rules.FuryDamage * Fury) / 100;
	public IReadOnlyList<Unit> Units => units;
	public IEnumerable<Unit> Enemies => units.Where(u => !u.IsObject);
	public IReadOnlyCollection<Cell> Rocks => rocks;
	public IReadOnlyCollection<Cell> Runes => runes;

	/// <summary>Grows with every action, so the game can cache what it computes from the state.</summary>
	public int Version { get; private set; }

	public static Fight Start(GameContent content, TableauDef tableau, Loadout? loadout = null)
	{
		loadout ??= Loadout.Fresh(content);
		var fight = new Fight(content, loadout, tableau);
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
				{
					var hp = def.IsObject ? def.Hp : Math.Max(1, def.Hp * tableau.HpPercent / 100);
					fight.units.Add(new Unit(++fight.nextId, def, cell, Direction.Down, def.IsObject ? 0 : ++order, hp));
				}
			}
		}
		fight.StartEnemyHp = fight.Enemies.Sum(u => u.Hp);
		fight.Hp = Math.Clamp(loadout.Hp, 1, loadout.MaxHp);
		fight.Turn = 1;
		fight.StartTurn();
		foreach (var unit in fight.Enemies)
			unit.Facing = unit.Cell.Toward(fight.Hero) ?? Direction.Down;
		return fight;
	}

	/// <summary>An independent copy, for previews and bots: acting on it leaves this fight untouched.</summary>
	public Fight Clone() => new(this);

	// ---- Queries ----

	public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Size && c.Y < Size;

	public Unit? UnitAt(Cell c) => units.FirstOrDefault(u => u.Cell == c);

	public Unit? UnitById(int id) => units.FirstOrDefault(u => u.Id == id);

	public bool IsRock(Cell c) => rocks.Contains(c);

	public bool IsRune(Cell c) => runes.Contains(c);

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

	/// <summary>How many times the spell in this slot has been cast this turn.</summary>
	public int UsesThisTurn(int slot) => uses.GetValueOrDefault(slot);

	public bool CanUndo => Status == FightStatus.Playing && moves.Count > 0;

	/// <summary>
	/// Whether nothing blocks the line between two cells' centres: rocks, enemies and the hero block it; objects (barrels,
	/// bombs) and the two ends do not (<paramref name="ignore"/> is a unit that does not count, such as an enemy looking
	/// from another cell).
	/// </summary>
	public bool HasLineOfSight(Cell from, Cell to, Unit? ignore = null)
	{
		var steps = 8 * Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
		for (var i = 1; i < steps; i++)
		{
			var x = from.X + (to.X - from.X) * (double)i / steps;
			var y = from.Y + (to.Y - from.Y) * (double)i / steps;
			var c = new Cell((int)Math.Floor(x + 0.5), (int)Math.Floor(y + 0.5));
			if (c == from || c == to)
				continue;
			if (rocks.Contains(c) || c == Hero)
				return false;
			if (UnitAt(c) is { IsObject: false } u && u != ignore)
				return false;
		}
		return true;
	}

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

	public bool CanCast(int slot)
	{
		if (Status != FightStatus.Playing || slot < 0 || slot >= Bar.Count)
			return false;
		var spell = Bar[slot];
		if (spell.Cost > ActionPoints || !spell.Unlimited && UsesThisTurn(slot) >= spell.Uses)
			return false;
		return spell.Effect != SpellEffect.Bleed || Hp > spell.Amount;
	}

	/// <summary>The cells the player may aim the spell in this slot at (empty if it cannot be cast).</summary>
	public IReadOnlyList<Cell> CastTargets(int slot)
	{
		if (!CanCast(slot))
			return [];
		var spell = Bar[slot];
		return RangeCells(slot).Where(r => r.Sight && Aimable(spell, r.Cell)).Select(r => r.Cell).ToList();
	}

	/// <summary>Whether the spell in this slot can be aimed at this cell: one of <see cref="CastTargets"/>, checked alone.</summary>
	public bool CanCastAt(int slot, Cell target)
	{
		if (!CanCast(slot))
			return false;
		var spell = Bar[slot];
		if (spell.OnSelf)
			return target == Hero && Aimable(spell, target);
		return InBounds(target) && target != Hero && !rocks.Contains(target) && InPattern(spell, target)
			&& (!spell.LineOfSight || HasLineOfSight(Hero, target)) && Aimable(spell, target);
	}

	bool Aimable(SpellDef spell, Cell c) => spell.Aim switch
	{
		Aim.Unit => UnitAt(c) is not null,
		Aim.Empty => IsFree(c),
		_ => !rocks.Contains(c),
	};

	/// <summary>
	/// The spell's range from where the hero stands: every cell its range and pattern allow (rocks aside), and whether
	/// its line of sight reaches it (always, for a spell that needs none). What hovering a spell shows.
	/// </summary>
	public IReadOnlyList<(Cell Cell, bool Sight)> RangeCells(int slot)
	{
		var spell = Bar[slot];
		if (spell.OnSelf)
			return [(Hero, true)];
		var cells = new List<(Cell, bool)>();
		for (var y = 0; y < Size; y++)
		{
			for (var x = 0; x < Size; x++)
			{
				var c = new Cell(x, y);
				if (c == Hero || rocks.Contains(c) || !InPattern(spell, c))
					continue;
				cells.Add((c, !spell.LineOfSight || HasLineOfSight(Hero, c)));
			}
		}
		return cells;
	}

	bool InPattern(SpellDef spell, Cell c)
	{
		var (dx, dy) = (Math.Abs(c.X - Hero.X), Math.Abs(c.Y - Hero.Y));
		var (aligned, d) = spell.Pattern switch
		{
			Pattern.Line => (dx == 0 || dy == 0, dx + dy),
			Pattern.Diagonal => (dx == dy, dx),
			_ => (true, dx + dy),
		};
		return aligned && d >= spell.RangeMin && d <= spell.RangeMax;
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

	/// <summary>The cells a spell aimed at a target covers: what the player sees highlighted, and what it hits.</summary>
	public IReadOnlyList<Cell> AreaOf(int slot, Cell target)
	{
		var spell = Bar[slot];
		IEnumerable<Cell> cells = spell.Area switch
		{
			Area.Line when Hero.LineTo(target) is { } d => LineCells(Hero, d, spell.RangeMax),
			Area.Cross => Directions.All.Select(d => target + d.Offset()).Prepend(target),
			Area.Circle => Around(target).Prepend(target),
			_ => [target],
		};
		return cells.Where(c => InBounds(c) && !rocks.Contains(c) && (c != Hero || !spell.IsArea)).Distinct().ToList();
	}

	/// <summary>A dry run of a cast: what it would touch, without the damage or the kills.</summary>
	public CastPreview Preview(int slot, Cell target)
	{
		var dry = Clone();
		dry.geometryOnly = true;
		return CastPreview.From(Bar[slot], dry.Cast(slot, target));
	}

	/// <summary>The HP the hero would lose if the turn ended now with the hero on this cell (0 if they can't stand there).</summary>
	public int Danger(Cell cell)
	{
		if (Status != FightStatus.Playing || cell != Hero && !IsFree(cell))
			return 0;
		var trial = Clone();
		trial.moves.Clear();
		trial.Hero = cell;
		var hp = trial.Hp;
		trial.EndTurn();
		return hp - trial.Hp;
	}

	/// <summary>Every cell's danger (see <see cref="Danger"/>), for the board's reading layer.</summary>
	public IReadOnlyDictionary<Cell, int> DangerMap()
	{
		var map = new Dictionary<Cell, int>();
		for (var y = 0; y < Size; y++)
		{
			for (var x = 0; x < Size; x++)
			{
				var c = new Cell(x, y);
				if (Danger(c) is > 0 and var d)
					map[c] = d;
			}
		}
		return map;
	}

	/// <summary>The cells from which this enemy alone could strike the hero next phase: its reach, shown on hover.</summary>
	public IReadOnlySet<Cell> Reach(Unit enemy)
	{
		var reach = new HashSet<Cell>();
		if (enemy.Def.Attack == Attack.None)
			return reach;
		var from = PathsWithin(enemy, StepsOf(enemy), heroBlocks: false).Keys.ToList();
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

	// ---- Actions ----

	public IReadOnlyList<FightEvent> Move(Cell to)
	{
		if (!ReachableCells().TryGetValue(to, out var cost))
			throw new InvalidOperationException($"The hero cannot reach {to}.");
		moves.Push((Hero, MovementPoints));
		var from = Hero;
		Hero = to;
		MovementPoints -= cost;
		Version++;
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
		Version++;
		return [new HeroMoved(from, cell)];
	}

	public IReadOnlyList<FightEvent> Cast(int slot, Cell target)
	{
		if (!CanCastAt(slot, target))
			throw new InvalidOperationException($"Slot {slot} cannot be cast at {target}.");
		var spell = Bar[slot];
		var direction = Hero.LineTo(target) ?? Hero.Toward(target) ?? Direction.Down;
		var action = HeroAction();
		action.Events.Add(new SpellCast(slot, spell, target, direction));

		ActionPoints -= spell.Cost;
		uses[slot] = UsesThisTurn(slot) + 1;
		moves.Clear();
		Version++;
		Trigger(action, TriggerEvent.Cast, null, default);

		switch (spell.Effect)
		{
			case SpellEffect.Teleport or SpellEffect.PlaceRock or SpellEffect.PlaceBomb:
				Place(action, spell, target);
				break;
			case SpellEffect.Bleed:
				Bleed(action, spell);
				break;
			default:
				var area = AreaOf(slot, target);
				if (spell.IsArea)
					LeaveRunes(action, area);
				foreach (var unit in area.Select(UnitAt).OfType<Unit>().ToList())
				{
					// Pushes go away from where the spell lands: along the cast for the aimed cell and lines, outward for the rest.
					var push = spell.Area == Area.Line || unit.Cell == target ? direction : target.Toward(unit.Cell) ?? direction;
					Strike(action, spell, unit, push);
				}
				break;
		}

		Close(action);
		CheckEnd(action.Events);
		return action.Events;
	}

	public IReadOnlyList<FightEvent> EndTurn()
	{
		if (Status != FightStatus.Playing)
			throw new InvalidOperationException("The fight is over.");
		moves.Clear();
		Version++;
		var events = new List<FightEvent>();

		// Fuses burn down at the end of the hero's turn: a bomb whose fuse is out explodes, still in the turn's Mult.
		var turn = HeroAction(events);
		foreach (var bomb in units.Where(u => u.Fuse > 0).ToList())
		{
			bomb.Fuse--;
			if (bomb.Fuse > 0 || !units.Contains(bomb))
				continue;
			units.Remove(bomb);
			events.Add(new UnitDefeated(bomb.Id, bomb.Cell));
			turn.Explosions.Enqueue(bomb);
			Explode(turn);
		}
		Close(turn);
		events.Add(new TurnEnded(TurnTotal, TurnMult));
		if (CheckEnd(events))
			return events;

		events.Add(new EnemyPhaseStarted());
		var phase = new Action { Events = events };
		foreach (var enemy in Enemies.OrderBy(u => u.Order).ToList())
		{
			if (!units.Contains(enemy))
				continue;
			var (path, strikes) = PlanTurn(enemy);
			foreach (var next in path)
			{
				events.Add(new UnitMoved(enemy.Id, enemy.Cell, next, Pushed: false));
				enemy.Cell = next;
				EnterCell(phase, enemy);
				if (!units.Contains(enemy))
					break;
			}
			Explode(phase);
			if (CheckEnd(events))
				return events;
			if (!units.Contains(enemy))
				continue;
			if (enemy.Cell.Toward(Hero) is { } facing)
				Face(phase, enemy, facing);
			if (strikes && StrikesFrom(enemy, enemy.Cell, Hero))
			{
				events.Add(new EnemyStruck(enemy.Id, [Hero], DamageOf(enemy)));
				HurtHero(events, DamageOf(enemy));
			}
			if (CheckEnd(events))
				return events;
		}

		Turn++;
		StartTurn();
		events.Add(new TurnStarted(Turn));
		return events;
	}

	// ---- The cast's rules ----

	/// <summary>
	/// The running state of one action: a cast or the end of the hero's turn (which carry the turn's Mult and total),
	/// or the enemy phase (its own Mult from 1, outside the turn's total); and the bombs waiting to explode.
	/// </summary>
	sealed class Action
	{
		public bool HeroTurn { get; init; }
		public long Mult { get; set; } = 1;
		public long Total { get; set; }
		public List<FightEvent> Events { get; init; } = [];
		public Queue<Unit> Explosions { get; } = new();
	}

	Action HeroAction(List<FightEvent>? events = null) =>
		new() { HeroTurn = true, Mult = TurnMult, Total = TurnTotal, Events = events ?? [] };

	/// <summary>Keeps what a hero's action did to the turn's Mult and total.</summary>
	void Close(Action action)
	{
		if (!action.HeroTurn)
			return;
		(TurnMult, TurnTotal) = (action.Mult, action.Total);
		BestTurn = Math.Max(BestTurn, TurnTotal);
	}

	/// <summary>A figure (or a modifier) raises the running Mult for this hit and every later one.</summary>
	void Raise(Action action, long by, Figure source)
	{
		if (by <= 0)
			return;
		action.Mult += by;
		action.Events.Add(new MultRaised(action.Mult, by, source));
	}

	/// <summary>The Mult a hit with these tags uses: the running Mult, plus its +Mult, times its ×Mult.</summary>
	long HitMult(Action action, IReadOnlyCollection<string> tags, int distance)
	{
		var mult = action.Mult + Bonus(EffectKind.Mult, tags, distance);
		foreach (var times in Effects(EffectKind.Times).Where(e => e.Tags.All(tags.Contains)))
			mult *= times.Amount;
		return mult;
	}

	IEnumerable<RelicEffect> Effects(EffectKind kind) => Loadout.Effects.Where(e => e.Kind == kind);

	/// <summary>The +Base or +Mult the relics give a hit with these tags, at this distance from the hero.</summary>
	long Bonus(EffectKind kind, IReadOnlyCollection<string> tags, int distance) =>
		Effects(kind).Where(e => e.Tags.All(tags.Contains)).Sum(e => (long)e.Amount * PerValue(e.Per, distance));

	int PerValue(Per per, int distance) => per switch
	{
		Per.Distance => distance,
		Per.MissingHp => (MaxHp - Hp) / Rules.MissingHpStep,
		Per.MpLeft => MovementPoints,
		_ => 1,
	};

	void Strike(Action action, SpellDef spell, Unit unit, Direction direction)
	{
		if (!units.Contains(unit))
			return;
		if (spell.Base > 0)
		{
			var behind = !unit.IsObject && IsBehind(unit);
			var distance = Hero.Manhattan(unit.Cell);
			List<string> tags = [.. spell.HitTags, "spell"];
			if (behind)
				tags.Add("dos");
			if (distance >= Rules.FarDistance)
				tags.Add("far");
			var blocked = unit.Def.Has(Quirk.FrontGuard) && IsInFront(unit);
			if (behind)
				Raise(action, Rules.FigureMult, Figure.Dos);
			var @base = spell.Base + Bonus(EffectKind.Base, tags, distance);
			Deal(action, unit, HitKind.Spell, @base, HitMult(action, tags, distance), behind ? [Figure.Dos] : [], blocked);
		}
		if (units.Contains(unit))
		{
			var amount = spell.Amount + Loadout.PushBonus;
			if (spell.Effect == SpellEffect.Push)
				Displace(action, unit, direction, amount, echo: false);
			else if (spell.Effect == SpellEffect.Pull)
				Displace(action, unit, direction.Opposite(), amount, echo: false);
			else if (spell.Effect == SpellEffect.Swap)
				Swap(action, unit);
		}
		if (spell.Turns && units.Contains(unit) && Hero.Toward(unit.Cell) is { } away)
			Face(action, unit, away);
		Explode(action);
	}

	/// <summary>An enemy turns to face a direction (objects have no facing).</summary>
	void Face(Action action, Unit unit, Direction facing)
	{
		if (unit.IsObject || unit.Facing == facing)
			return;
		unit.Facing = facing;
		action.Events.Add(new UnitTurned(unit.Id, facing));
	}

	/// <summary>A spell aimed at a free cell: teleport there, or place something.</summary>
	void Place(Action action, SpellDef spell, Cell target)
	{
		switch (spell.Effect)
		{
			case SpellEffect.Teleport:
				action.Events.Add(new HeroMoved(Hero, target, Leap: true));
				Hero = target;
				Trigger(action, TriggerEvent.Teleported, null, default);
				break;
			case SpellEffect.PlaceRock:
				rocks.Add(target);
				action.Events.Add(new Placed(target, Placement.Rock));
				break;
			case SpellEffect.PlaceBomb:
				var bomb = content.Enemies[GameContent.BombId];
				var unit = new Unit(++nextId, bomb, target, Direction.Down, 0, bomb.Hp);
				units.Add(unit);
				action.Events.Add(new Placed(target, Placement.Bomb, unit.Id));
				break;
		}
	}

	void Swap(Action action, Unit unit)
	{
		var (heroCell, unitCell) = (Hero, unit.Cell);
		action.Events.Add(new HeroMoved(heroCell, unitCell, Leap: true));
		action.Events.Add(new UnitMoved(unit.Id, unitCell, heroCell, Pushed: true, Swapped: true));
		Hero = unitCell;
		unit.Cell = heroCell;
		EnterCell(action, unit);
		Trigger(action, TriggerEvent.Teleported, null, default);
	}

	void Bleed(Action action, SpellDef spell)
	{
		if (!geometryOnly)
		{
			Hp -= spell.Amount;
			action.Events.Add(new HeroPaid(spell.Amount, Hp));
		}
		Gain(action, HeroStat.Ap, Rules.BleedAp);
	}

	/// <summary>
	/// Pushes or pulls a unit; if something stops it early, a collision hits it and what it hit. An echo (a push
	/// caused by a collision) never triggers another (docs/design/foundations.md §3.4, rule 4).
	/// </summary>
	void Displace(Action action, Unit unit, Direction direction, int distance, bool echo)
	{
		var from = unit.Cell;
		var cell = from;
		var path = new List<Cell>();
		while (path.Count < distance && IsFree(cell + direction.Offset()))
		{
			cell += direction.Offset();
			path.Add(cell);
		}
		if (path.Count > 0)
		{
			unit.Cell = cell;
			action.Events.Add(new UnitMoved(unit.Id, from, cell, Pushed: true));
			foreach (var passed in path)
			{
				if (!units.Contains(unit))
					return;
				EnterCell(action, unit, passed);
			}
		}
		if (Effects(EffectKind.PushTurns).Any())
			Face(action, unit, direction);
		var lost = distance - path.Count;
		var against = cell + direction.Offset();
		if (lost == 0 || !units.Contains(unit) || against == Hero)
			return;
		var other = UnitAt(against);
		action.Events.Add(new Impact(unit.Id, cell, against, other?.Id, lost));
		// A collision is a figure: it raises the turn's Mult (twice with the wall rule), then hits both.
		var wall = Effects(EffectKind.CollisionFigure).FirstOrDefault();
		Raise(action, Rules.FigureMult * (wall is null ? 1 : 2), Figure.Collision);
		List<string> tags = ["collision"];
		var @base = (wall is null ? Rules.CollisionBase : (long)wall.Amount * lost) + Bonus(EffectKind.Base, tags, 0);
		var mult = HitMult(action, tags, 0);
		Deal(action, unit, HitKind.Impact, @base, mult, [Figure.Collision], blocked: false);
		if (other is not null && units.Contains(other))
			Deal(action, other, HitKind.Impact, @base, mult, [], blocked: false);
		if (!echo && other is not null)
			Trigger(action, TriggerEvent.Collided, other, direction);
	}

	/// <summary>Runs every relic trigger for an event.</summary>
	void Trigger(Action action, TriggerEvent @event, Unit? subject, Direction direction)
	{
		foreach (var effect in Effects(EffectKind.On).Where(e => e.Event == @event))
		{
			switch (effect.Do)
			{
				case TriggerAction.GainAp:
					Gain(action, HeroStat.Ap, effect.Amount);
					break;
				case TriggerAction.GainMp:
					Gain(action, HeroStat.Mp, effect.Amount);
					break;
				case TriggerAction.PlaceRock when subject is not null && subject.Cell != Hero && !rocks.Contains(subject.Cell)
					&& UnitAt(subject.Cell) is null:
					rocks.Add(subject.Cell);
					action.Events.Add(new Placed(subject.Cell, Placement.Rock));
					break;
				case TriggerAction.PushOn when subject is not null && units.Contains(subject):
					Displace(action, subject, direction, Math.Max(1, effect.Amount), echo: true);
					break;
				case TriggerAction.AddMult:
					Raise(action, effect.Amount, Figure.Modifier);
					break;
				case TriggerAction.Heal when !geometryOnly && Hp < MaxHp:
					var healed = Math.Min(effect.Amount, MaxHp - Hp);
					Hp += healed;
					action.Events.Add(new Gained(HeroStat.Hp, healed));
					break;
			}
		}
	}

	void Gain(Action action, HeroStat stat, int amount)
	{
		if (geometryOnly || amount <= 0)
			return;
		if (stat == HeroStat.Ap)
			ActionPoints += amount;
		else
			MovementPoints += amount;
		action.Events.Add(new Gained(stat, amount));
	}

	void LeaveRunes(Action action, IReadOnlyList<Cell> cells)
	{
		if (!Effects(EffectKind.Runes).Any())
			return;
		foreach (var c in cells.Where(c => InBounds(c) && !rocks.Contains(c) && runes.Add(c)))
			action.Events.Add(new Placed(c, Placement.Rune));
	}

	/// <summary>A unit has just entered a cell (walking, pushed, pulled, swapped): a rune there strikes it.</summary>
	void EnterCell(Action action, Unit unit, Cell? cell = null)
	{
		var at = cell ?? unit.Cell;
		if (unit.IsObject || !runes.Contains(at) || Effects(EffectKind.Runes).FirstOrDefault() is not { } rune)
			return;
		runes.Remove(at);
		action.Events.Add(new RuneTriggered(at));
		List<string> tags = ["rune"];
		Trigger(action, TriggerEvent.Rune, unit, default);
		if (!units.Contains(unit))
			return;
		Deal(action, unit, HitKind.Rune, rune.Amount + Bonus(EffectKind.Base, tags, 0), HitMult(action, tags, 0), [], blocked: false);
	}

	/// <summary>Every bomb that died explodes, in order; an explosion that kills a bomb queues it too.</summary>
	void Explode(Action action)
	{
		while (action.Explosions.TryDequeue(out var bomb))
		{
			action.Events.Add(new Exploded(bomb.Id, bomb.Cell));
			Raise(action, Rules.FigureMult, Figure.Explosion);
			Trigger(action, TriggerEvent.Exploded, null, default);
			List<string> tags = ["explosion"];
			var mult = HitMult(action, tags, 0);
			var @base = Rules.ExplosionBase + Bonus(EffectKind.Base, tags, 0);
			foreach (var cell in Around(bomb.Cell))
			{
				if (cell == Hero)
					HurtHero(action.Events, Rules.ExplosionHeroDamage);
				else if (UnitAt(cell) is { } unit)
					Deal(action, unit, HitKind.Explosion, @base, mult, [], blocked: false);
			}
		}
	}

	void Deal(Action action, Unit unit, HitKind kind, long @base, long mult, IReadOnlyList<Figure> figures, bool blocked)
	{
		var damage = blocked ? 0 : @base * mult;
		if (!geometryOnly)
			unit.Hp = Math.Max(0, unit.Hp - damage);
		action.Total += damage;
		action.Events.Add(new Hit(unit.Id, unit.Cell, kind, @base, mult, damage, figures, blocked, unit.Hp, action.Total, action.HeroTurn));
		if (unit.Hp > 0)
			return;
		units.Remove(unit);
		action.Events.Add(new UnitDefeated(unit.Id, unit.Cell));
		if (unit.Def.Has(Quirk.Explodes))
			action.Explosions.Enqueue(unit);
		if (unit.IsObject)
			return;
		Trigger(action, TriggerEvent.Killed, unit, default);
		if (figures.Contains(Figure.Dos))
			Trigger(action, TriggerEvent.KilledFromBehind, unit, default);
	}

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
		else if (!Enemies.Any())
			Status = FightStatus.Won;
		else
			return false;
		events.Add(new FightEnded(Status));
		return true;
	}

	// ---- Enemies ----

	/// <summary>Whether an enemy standing on one cell can strike a target cell.</summary>
	bool StrikesFrom(Unit enemy, Cell from, Cell target) => enemy.Def.Attack switch
	{
		Attack.Melee => from.IsAdjacent(target),
		Attack.Ranged => from.Manhattan(target) is var d && d >= enemy.Def.RangeMin && d <= enemy.Def.RangeMax
			&& HasLineOfSight(from, target, ignore: enemy),
		_ => false,
	};

	/// <summary>
	/// Where the enemy goes this phase: the nearest cell from which it can strike the hero; else the cell that brings it
	/// closest by the path around rocks and objects (see <see cref="Distances"/>), then the nearest.
	/// </summary>
	(IReadOnlyList<Cell> Path, bool Strikes) PlanTurn(Unit enemy)
	{
		var paths = PathsWithin(enemy, StepsOf(enemy), heroBlocks: true);
		var striking = paths.Where(p => StrikesFrom(enemy, p.Key, Hero)).OrderBy(p => p.Value.Count).FirstOrDefault();
		if (striking.Value is not null)
			return (striking.Value, true);
		var distances = Distances(enemy);
		var best = paths
			.OrderBy(p => distances.TryGetValue(p.Key, out var d) ? d : 1000 + Approach(enemy, p.Key))
			.ThenBy(p => p.Value.Count).First();
		return (best.Value, false);
	}

	/// <summary>
	/// For each cell, how many steps the enemy needs from there to a cell where it could strike the hero, walking around
	/// rocks and objects; other enemies count as passable, since they move too.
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

		bool Walkable(Cell c) => InBounds(c) && !rocks.Contains(c) && c != Hero && UnitAt(c) is not { IsObject: true };
	}

	int Approach(Unit enemy, Cell c)
	{
		var d = c.Manhattan(Hero);
		if (enemy.Def.Attack != Attack.Ranged)
			return d;
		return d > enemy.Def.RangeMax ? d - enemy.Def.RangeMax : d < enemy.Def.RangeMin ? enemy.Def.RangeMin - d : 0;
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
				if (paths.ContainsKey(next) || !InBounds(next) || rocks.Contains(next) || heroBlocks && next == Hero)
					continue;
				if (UnitAt(next) is { } other && other != u)
					continue;
				paths[next] = [.. paths[cell], next];
				frontier.Enqueue(next);
			}
		}
		return paths;
	}

	void StartTurn()
	{
		ActionPoints = Loadout.ActionPoints;
		MovementPoints = Loadout.MovementPoints;
		uses.Clear();
		(TurnMult, TurnTotal) = (1, 0);
	}

	IEnumerable<Cell> Around(Cell c)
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
