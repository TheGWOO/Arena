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
		nextId = other.nextId;
		Hero = other.Hero;
		Hp = other.Hp;
		ActionPoints = other.ActionPoints;
		MovementPoints = other.MovementPoints;
		Turn = other.Turn;
		Status = other.Status;
		Version = other.Version;
	}

	public Loadout Loadout { get; }
	public IReadOnlyList<SpellDef> Bar => Loadout.Bar;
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
		if (spell.Cost > ActionPoints || UsesThisTurn(slot) >= spell.Uses)
			return false;
		return spell.Effect != SpellEffect.Bleed || Hp > spell.Amount;
	}

	/// <summary>The cells the player may aim the spell in this slot at (empty if it cannot be cast).</summary>
	public IReadOnlyList<Cell> CastTargets(int slot)
	{
		if (!CanCast(slot))
			return [];
		var spell = Bar[slot];
		switch (spell.Shape)
		{
			case SpellShape.Melee:
				return Directions.All.Select(d => Hero + d.Offset()).Where(c => UnitAt(c) is not null).ToList();
			case SpellShape.Line:
				var lines = new List<Cell>();
				foreach (var d in Directions.All)
				{
					var line = LineCells(Hero, d, spell.RangeMax);
					if (line.Any(c => UnitAt(c) is not null))
						lines.AddRange(line);
				}
				return lines;
			case SpellShape.Around:
				return Around(Hero).Any(c => UnitAt(c) is not null) ? [Hero] : [];
			case SpellShape.Self:
				return [Hero];
		}
		var cells = new List<Cell>();
		for (var y = 0; y < Size; y++)
		{
			for (var x = 0; x < Size; x++)
			{
				var c = new Cell(x, y);
				var d = c.Manhattan(Hero);
				if (d < spell.RangeMin || d > spell.RangeMax)
					continue;
				if (spell.Aligned && Hero.LineTo(c) is null)
					continue;
				if (spell.NeedsEmpty ? !IsFree(c) : UnitAt(c) is null)
					continue;
				if (spell.LineOfSight && !HasLineOfSight(Hero, c))
					continue;
				cells.Add(c);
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

	/// <summary>The cells a spell aimed at a target covers: what the player sees highlighted.</summary>
	public IReadOnlyList<Cell> AreaOf(int slot, Cell target)
	{
		var spell = Bar[slot];
		return spell.Shape switch
		{
			SpellShape.Line when Hero.LineTo(target) is { } d => LineCells(Hero, d, spell.RangeMax),
			SpellShape.Around => Around(Hero).ToList(),
			_ => [target],
		};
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
		var from = PathsWithin(enemy, enemy.Def.Steps, heroBlocks: false).Keys.ToList();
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
		if (!CastTargets(slot).Contains(target))
			throw new InvalidOperationException($"Slot {slot} cannot be cast at {target}.");
		var spell = Bar[slot];
		var direction = Hero.LineTo(target) ?? Hero.Toward(target) ?? Direction.Down;
		var action = new Action(Rules.ChainMult);
		action.Events.Add(new SpellCast(slot, spell, target, direction));

		ActionPoints -= spell.Cost;
		uses[slot] = UsesThisTurn(slot) + 1;
		moves.Clear();
		Version++;

		switch (spell.Shape)
		{
			case SpellShape.Melee:
			case SpellShape.Ranged when !spell.NeedsEmpty:
				Strike(action, spell, UnitAt(target)!, direction);
				break;
			case SpellShape.Ranged:
				Aim(action, spell, target);
				break;
			case SpellShape.Line:
				var line = LineCells(Hero, direction, spell.RangeMax);
				LeaveRunes(action, line);
				foreach (var unit in line.Select(UnitAt).OfType<Unit>().ToList())
					Strike(action, spell, unit, direction);
				break;
			case SpellShape.Around:
				var around = Around(Hero).ToList();
				LeaveRunes(action, around);
				foreach (var unit in around.Select(UnitAt).OfType<Unit>().ToList())
					Strike(action, spell, unit, Hero.Toward(unit.Cell) ?? Direction.Down);
				break;
			case SpellShape.Self:
				Bleed(action, spell);
				break;
		}

		CheckEnd(action.Events);
		return action.Events;
	}

	public IReadOnlyList<FightEvent> EndTurn()
	{
		if (Status != FightStatus.Playing)
			throw new InvalidOperationException("The fight is over.");
		moves.Clear();
		Version++;
		var events = new List<FightEvent> { new EnemyPhaseStarted() };

		foreach (var enemy in Enemies.OrderBy(u => u.Order).ToList())
		{
			if (!units.Contains(enemy))
				continue;
			var action = new Action(chain: false) { Events = events };
			var (path, strikes) = PlanTurn(enemy);
			foreach (var next in path)
			{
				events.Add(new UnitMoved(enemy.Id, enemy.Cell, next, Pushed: false));
				enemy.Cell = next;
				EnterCell(action, enemy);
				if (!units.Contains(enemy))
					break;
			}
			Explode(action);
			if (CheckEnd(events))
				return events;
			if (!units.Contains(enemy))
				continue;
			if (enemy.Cell.Toward(Hero) is { } facing && facing != enemy.Facing)
			{
				enemy.Facing = facing;
				events.Add(new UnitTurned(enemy.Id, facing));
			}
			if (strikes && StrikesFrom(enemy, enemy.Cell, Hero))
			{
				events.Add(new EnemyStruck(enemy.Id, [Hero], enemy.Def.Damage));
				HurtHero(events, enemy.Def.Damage);
			}
			if (CheckEnd(events))
				return events;
		}

		// Fuses burn down at the end of the enemy phase; a bomb whose fuse is out explodes.
		var fuses = new Action(chain: false) { Events = events };
		foreach (var bomb in units.Where(u => u.Fuse > 0).ToList())
		{
			bomb.Fuse--;
			if (bomb.Fuse > 0 || !units.Contains(bomb))
				continue;
			units.Remove(bomb);
			events.Add(new UnitDefeated(bomb.Id, bomb.Cell));
			fuses.Explosions.Enqueue(bomb);
			Explode(fuses);
		}
		if (CheckEnd(events))
			return events;

		Turn++;
		StartTurn();
		events.Add(new TurnStarted(Turn));
		return events;
	}

	// ---- The cast's rules ----

	/// <summary>The running state of one action: the chain's Mult, the total, the bombs waiting to explode.</summary>
	sealed class Action(bool chain)
	{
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

		/// <summary>The Mult a hit with no figure uses.</summary>
		public long Current => Chain ? Mult : 1;
	}

	IEnumerable<RelicEffect> Effects(EffectKind kind) => Loadout.Effects.Where(e => e.Kind == kind);

	/// <summary>The +Base or +Mult the relics give a hit with these tags, at this distance from the hero.</summary>
	long Bonus(EffectKind kind, IReadOnlyCollection<string> tags, int distance) =>
		Effects(kind).Where(e => e.Tags.All(tags.Contains)).Sum(e => (long)e.Amount * PerValue(e.Per, distance));

	int PerValue(Per per, int distance) => per switch
	{
		Per.Distance => distance,
		Per.MissingHp => (MaxHp - Hp) / 10,
		Per.MpLeft => MovementPoints,
		_ => 1,
	};

	void Strike(Action action, SpellDef spell, Unit unit, Direction direction)
	{
		if (!units.Contains(unit))
			return;
		if (spell.Base > 0)
		{
			var behind = IsBehind(unit);
			List<string> tags = [.. spell.HitTags, "spell"];
			if (behind)
				tags.Add("dos");
			var distance = Hero.Manhattan(unit.Cell);
			var blocked = unit.Def.Has(Quirk.FrontGuard) && IsInFront(unit);
			var mult = action.MultFor(behind ? 1 : 0, Rules.FigureMult) + Bonus(EffectKind.Mult, tags, distance);
			var @base = spell.Base + Bonus(EffectKind.Base, tags, distance);
			Deal(action, unit, HitKind.Spell, @base, mult, behind ? [Figure.Dos] : [], blocked);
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
		Explode(action);
	}

	/// <summary>A ranged spell aimed at an empty cell: teleport there, or place something.</summary>
	void Aim(Action action, SpellDef spell, Cell target)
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
				action.Events.Add(new Placed(target, "rock"));
				break;
			case SpellEffect.PlaceBomb:
				var bomb = content.Enemies[GameContent.BombId];
				var unit = new Unit(++nextId, bomb, target, Direction.Down, 0, bomb.Hp);
				units.Add(unit);
				action.Events.Add(new Placed(target, "bomb", unit.Id));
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
		Gain(action, "ap", 2);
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
		var lost = distance - path.Count;
		var against = cell + direction.Offset();
		if (lost == 0 || !units.Contains(unit) || against == Hero)
			return;
		var other = UnitAt(against);
		action.Events.Add(new Impact(unit.Id, cell, against, other?.Id, lost));
		var figure = Effects(EffectKind.CollisionFigure).FirstOrDefault();
		List<string> tags = ["collision"];
		var @base = (figure is null ? Rules.CollisionBase : (long)figure.Amount * lost) + Bonus(EffectKind.Base, tags, 0);
		var mult = (figure is null ? action.Current : action.MultFor(1, Rules.FigureMult)) + Bonus(EffectKind.Mult, tags, 0);
		Figure[] figures = figure is null ? [] : [Figure.Mur];
		Deal(action, unit, HitKind.Impact, @base, mult, figures, blocked: false);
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
					Gain(action, "ap", effect.Amount);
					break;
				case TriggerAction.GainMp:
					Gain(action, "mp", effect.Amount);
					break;
				case TriggerAction.PlaceRock when subject is not null && subject.Cell != Hero && !rocks.Contains(subject.Cell)
					&& UnitAt(subject.Cell) is null:
					rocks.Add(subject.Cell);
					action.Events.Add(new Placed(subject.Cell, "rock"));
					break;
				case TriggerAction.PushOn when subject is not null && units.Contains(subject):
					Displace(action, subject, direction, Math.Max(1, effect.Amount), echo: true);
					break;
			}
		}
	}

	void Gain(Action action, string stat, int amount)
	{
		if (geometryOnly || amount <= 0)
			return;
		if (stat == "ap")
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
			action.Events.Add(new Placed(c, "rune"));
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
		var mult = action.Current + Bonus(EffectKind.Mult, tags, 0);
		Deal(action, unit, HitKind.Rune, rune.Amount + Bonus(EffectKind.Base, tags, 0), mult, [], blocked: false);
	}

	/// <summary>Every bomb that died explodes, in order; an explosion that kills a bomb queues it too.</summary>
	void Explode(Action action)
	{
		while (action.Explosions.TryDequeue(out var bomb))
		{
			action.Events.Add(new Exploded(bomb.Id, bomb.Cell));
			List<string> tags = ["explosion"];
			var mult = action.Current + Bonus(EffectKind.Mult, tags, 0);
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
		action.Events.Add(new Hit(unit.Id, unit.Cell, kind, @base, mult, damage, figures, blocked, unit.Hp, action.Total));
		if (unit.Hp > 0)
			return;
		units.Remove(unit);
		action.Events.Add(new UnitDefeated(unit.Id, unit.Cell));
		if (unit.Def.Has(Quirk.Explodes))
			action.Explosions.Enqueue(unit);
		if (!unit.IsObject)
			Trigger(action, TriggerEvent.Killed, unit, default);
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
	/// Where the enemy goes this phase: a cell from which it can strike the hero, out of a bomb's blast if it can, then
	/// the nearest; else the cell that brings it closest by the path around rocks and objects (see
	/// <see cref="Distances"/>), out of a blast, then the nearest.
	/// </summary>
	(IReadOnlyList<Cell> Path, bool Strikes) PlanTurn(Unit enemy)
	{
		var paths = PathsWithin(enemy, enemy.Def.Steps, heroBlocks: true);
		var striking = paths.Where(p => StrikesFrom(enemy, p.Key, Hero))
			.OrderBy(p => InBlast(p.Key)).ThenBy(p => p.Value.Count).FirstOrDefault();
		if (striking.Value is not null)
			return (striking.Value, true);
		var distances = Distances(enemy);
		var best = paths
			.OrderBy(p => distances.TryGetValue(p.Key, out var d) ? d : 1000 + Approach(enemy, p.Key))
			.ThenBy(p => InBlast(p.Key)).ThenBy(p => p.Value.Count).First();
		return (best.Value, false);
	}

	/// <summary>Whether a cell is next to a bomb whose fuse runs out at the end of this enemy phase.</summary>
	bool InBlast(Cell c) => units.Any(u => u.Fuse == 1 && u.Cell.Chebyshev(c) == 1);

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
