using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>
/// One fight: the hero moves and casts from the bar until no enemy is left, while the enemies move and strike wherever
/// the hero ends the turn (docs/design/mechanics.md). Deterministic. Every action returns the events it caused, in
/// order; an illegal action throws, so the game checks first.
/// </summary>
public sealed partial class Fight
{
	readonly GameContent content;
	readonly List<Unit> units;
	readonly HashSet<Cell> rocks;
	readonly HashSet<Cell> crates;
	readonly HashSet<Cell> holes;
	readonly HashSet<Cell> cracks;
	readonly HashSet<Cell> runes;
	readonly Dictionary<int, int> uses;
	readonly Stack<(Cell Hero, int Mp)> moves;
	readonly IReadOnlyList<SpellDef> bar;
	int nextId;
	int collapsed;

	Fight(GameContent content, Loadout loadout, TableauDef tableau, Scale scale)
	{
		this.content = content;
		Loadout = loadout;
		Tableau = tableau;
		Scale = scale;
		units = [];
		rocks = [];
		crates = [];
		holes = [];
		cracks = [];
		runes = [];
		uses = [];
		moves = [];
		var range = loadout.RangeBonus;
		bar = loadout.Bar.Select(s => s.WithRangeBonus(range)).ToList();
	}

	Fight(Fight other)
	{
		content = other.content;
		Loadout = other.Loadout;
		Tableau = other.Tableau;
		Scale = other.Scale;
		units = other.units.Select(u => u.Clone()).ToList();
		rocks = [.. other.rocks];
		crates = [.. other.crates];
		holes = [.. other.holes];
		cracks = [.. other.cracks];
		collapsed = other.collapsed;
		runes = [.. other.runes];
		uses = new Dictionary<int, int>(other.uses);
		moves = new Stack<(Cell, int)>(other.moves.Reverse());
		bar = other.bar;
		nextId = other.nextId;
		TurnMult = other.TurnMult;
		TurnTotal = other.TurnTotal;
		ChallengeMet = other.ChallengeMet;
		DoubleChasse = other.DoubleChasse;
		Detournement = other.Detournement;
		MarkedKills = other.MarkedKills;
		lastMarkedKill = other.lastMarkedKill;
		BestTurn = other.BestTurn;
		StartEnemyHp = other.StartEnemyHp;
		Hero = other.Hero;
		TurnStartCell = other.TurnStartCell;
		Hp = other.Hp;
		Invincible = other.Invincible;
		ActionPoints = other.ActionPoints;
		MovementPoints = other.MovementPoints;
		Turn = other.Turn;
		Status = other.Status;
		Version = other.Version;
		CopyBuild(other);
	}

	public Loadout Loadout { get; }
	/// <summary>The spells as cast in this fight: the loadout's bar, with the relics' range folded in.</summary>
	public IReadOnlyList<SpellDef> Bar => bar;
	public TableauDef Tableau { get; }

	/// <summary>How the stage grew this fight's enemies (and the titan mark they wear).</summary>
	public Scale Scale { get; }
	public Rules Rules => content.Rules;
	public int Size => content.Rules.GridSize;
	public Cell Hero { get; private set; }

	/// <summary>Where the hero stood when this turn began (a spell can send them back there).</summary>
	public Cell TurnStartCell { get; private set; }
	public int Hp { get; private set; }
	public int MaxHp => Loadout.MaxHp;
	public int ActionPoints { get; private set; }
	public int MovementPoints { get; private set; }
	public int Turn { get; private set; }
	public FightStatus Status { get; private set; }

	// A laboratory edit is visible to the same previews as a normal action.
	internal bool Invincible { get; set; }

	internal void SetVitals(int hp, int ap, int mp, bool invincible)
	{
		if (mp != MovementPoints)
			moves.Clear(); // Undo would restore the previous budget.
		(Hp, ActionPoints, MovementPoints, Invincible) = (hp, ap, mp, invincible);
		Version++;
	}

	/// <summary>
	/// The turn's Mult: every hit of the hero's turn uses it, and each figure (a hit from behind, a collision, an
	/// explosion) raises it for all the later hits of the turn. Back to 1 when the next turn starts.
	/// </summary>
	public long TurnMult { get; private set; } = 1;

	/// <summary>This turn's damage against enemies, including overkill and excluding objects.</summary>
	public long TurnTotal { get; private set; }

	/// <summary>The room's optional feat. It pays only on winning, in that visit's shop.</summary>
	public bool ChallengeMet { get; private set; }

	/// <summary>Two enemies died while marked on one hero turn, including indirect kills.</summary>
	public bool DoubleChasse { get; private set; }

	/// <summary>A displaced barrel or carrier killed beyond its original blast area on the same hero turn.</summary>
	public bool Detournement { get; private set; }

	internal int MarkedKills { get; private set; }
	int lastMarkedKill;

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

	public IReadOnlyList<Unit> Units => units;
	public IEnumerable<Unit> Enemies => units.Where(u => !u.IsObject);
	/// <summary>The cells that block walking, pushes and sight: rocks, and the crates among them (<see cref="Crates"/>).</summary>
	public IReadOnlyCollection<Cell> Rocks => rocks;

	/// <summary>The rocks that break: a collision against one or an explosion next to it turns it to floor.</summary>
	public IReadOnlyCollection<Cell> Crates => crates;

	/// <summary>The holes: nothing walks there, sight passes, a pushed unit falls in.</summary>
	public IReadOnlyCollection<Cell> Holes => holes;

	/// <summary>The cracked cells: they collapse into holes when the hero's next turn starts.</summary>
	public IReadOnlyCollection<Cell> Cracks => cracks;

	public IReadOnlyCollection<Cell> Runes => runes;

	/// <summary>Grows with every action, so the game can cache what it computes from the state.</summary>
	public int Version { get; private set; }

	/// <summary>Read a door without starting a fight. Objects never contribute to the HP bar.</summary>
	internal static long StartingEnemyHp(GameContent content, TableauDef board, Scale scale)
	{
		long total = 0;
		foreach (var row in board.Layout)
			foreach (var glyph in row)
				if (content.EnemyByGlyph(glyph) is { IsObject: false } enemy)
					total += ScaledHp(enemy, board, scale);
		return total;
	}

	// Round once for the room, then again for the stage, for each individual enemy.
	static long ScaledHp(EnemyDef enemy, TableauDef board, Scale scale) =>
		Math.Max(1, enemy.Hp * board.HpPercent / 100 * scale.HpPercent / 100);

	public static Fight Start(GameContent content, TableauDef tableau, Loadout? loadout = null, Scale? scale = null)
	{
		loadout ??= Loadout.Fresh(content);
		scale ??= Scale.One;
		var fight = new Fight(content, loadout, tableau, scale);
		var order = 0;
		for (var y = 0; y < tableau.Layout.Count; y++)
		{
			for (var x = 0; x < tableau.Layout[y].Length; x++)
			{
				var cell = new Cell(x, y);
				var glyph = tableau.Layout[y][x];
				if (glyph == GameContent.Rock)
					fight.rocks.Add(cell);
				else if (glyph == GameContent.Crate)
				{
					fight.rocks.Add(cell);
					fight.crates.Add(cell);
				}
				else if (glyph == GameContent.Hole)
					fight.holes.Add(cell);
				else if (glyph == GameContent.HeroGlyph)
					fight.Hero = cell;
				else if (content.EnemyByGlyph(glyph) is { } def)
				{
					fight.units.Add(def.IsObject
						? new Unit(++fight.nextId, def, cell, Direction.Down, 0, def.Hp)
						: new Unit(++fight.nextId, def, cell, Direction.Down, ++order, ScaledHp(def, tableau, scale))
						{
							Damage = (int)Math.Min(int.MaxValue, (long)def.Damage * scale.DamagePercent / 100),
							Stage = scale.Stage,
						});
				}
			}
		}
		fight.StartEnemyHp = fight.Enemies.Sum(u => u.Hp);
		fight.Hp = Math.Clamp(loadout.Hp, 1, loadout.MaxHp);
		fight.Turn = 1;
		if (tableau.Crumble)
			fight.cracks.UnionWith(fight.NextSide());
		fight.StartTurn();
		foreach (var unit in fight.Enemies)
			unit.Facing = unit.Cell.Toward(fight.Hero) ?? Direction.Down;
		return fight;
	}

	/// <summary>An independent copy, for previews and bots: acting on it leaves this fight untouched.</summary>
	public Fight Clone() => new(this);

	// ---- Queries ----

	public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Size && c.Y < Size;

	public Unit? UnitAt(Cell c)
	{
		foreach (var unit in units)
			if (unit.Cell == c)
				return unit;
		return null;
	}

	public Unit? UnitById(int id) => units.FirstOrDefault(u => u.Id == id);

	public bool IsRock(Cell c) => rocks.Contains(c);

	public bool IsRune(Cell c) => runes.Contains(c);

	public bool IsHole(Cell c) => holes.Contains(c);

	public bool IsCrate(Cell c) => crates.Contains(c);

	/// <summary>Whether the hero could stand there: on the board, not a rock, crate or hole, and empty.</summary>
	public bool IsFree(Cell c) => InBounds(c) && !rocks.Contains(c) && !holes.Contains(c) && c != Hero && UnitAt(c) is null;

	/// <summary>Whether the hero stands in the unit's back half-plane.</summary>
	public bool IsBehind(Unit u) => u.SideFrom(Hero) == AttackSide.Back;

	public bool CanUndo => Status == FightStatus.Playing && moves.Count > 0;

	/// <summary>
	/// Whether nothing blocks the line between two cells' centres: rocks, enemies and the hero block it; objects (barrels,
	/// bombs) and the two ends do not (<paramref name="ignore"/> is a unit that does not count, such as an enemy looking
	/// from another cell).
	/// </summary>
	public bool HasLineOfSight(Cell from, Cell to, Unit? ignore = null) =>
		ClearSight(from, to, ignore, Hero);

	// When testing a possible shot, vacate the shooter's old tile and put it on the proposed one.
	// The hero is at the endpoint in both enemy sight checks.
	bool ClearSight(Cell from, Cell to, Unit? ignore, Cell? blocker)
	{
		var steps = 8 * Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
		for (var i = 1; i < steps; i++)
		{
			var x = from.X + (to.X - from.X) * (double)i / steps;
			var y = from.Y + (to.Y - from.Y) * (double)i / steps;
			var c = new Cell((int)Math.Floor(x + 0.5), (int)Math.Floor(y + 0.5));
			if (c == from || c == to)
				continue;
			if (rocks.Contains(c) || c == blocker)
				return false;
			if (UnitAt(c) is { IsObject: false } u && u != ignore)
				return false;
		}
		return true;
	}

	/// <summary>The hero may step between the two rings while both are clear, including the ring underfoot.</summary>
	public bool PassageOpen => Tableau.Passage is { } p && (p.A == Hero || IsFree(p.A)) && (p.B == Hero || IsFree(p.B));

	/// <summary>The cells the hero can walk to with the MP left, with each one's cost in MP.</summary>
	public IReadOnlyDictionary<Cell, int> ReachableCells() => WalkCosts();

	/// <summary>One landing per MP, using the same shortest route for the preview and the move.</summary>
	public IReadOnlyList<Cell> WalkPath(Cell to)
	{
		var previous = new Dictionary<Cell, Cell>();
		if (!WalkCosts(previous).ContainsKey(to))
			return [];
		var path = new List<Cell>();
		for (var c = to; c != Hero; c = previous[c])
			path.Add(c);
		path.Reverse();
		return path;
	}

	IReadOnlyDictionary<Cell, int> WalkCosts(Dictionary<Cell, Cell>? previous = null)
	{
		var costs = new Dictionary<Cell, int>();
		if (Status != FightStatus.Playing)
			return costs;
		var passage = PassageOpen ? Tableau.Passage : null;
		var frontier = new Queue<Cell>();
		frontier.Enqueue(Hero);
		while (frontier.Count > 0)
		{
			var cell = frontier.Dequeue();
			var cost = costs.GetValueOrDefault(cell);
			if (cost == MovementPoints)
				continue;
			foreach (var d in Directions.All)
				Visit(cell + d.Offset());
			if (passage is { } p && (cell == p.A || cell == p.B))
				Visit(cell == p.A ? p.B : p.A);

			void Visit(Cell next)
			{
				if (next == Hero || costs.ContainsKey(next) || !IsFree(next))
					return;
				costs[next] = cost + 1;
				previous?.Add(next, cell);
				frontier.Enqueue(next);
			}
		}
		return costs;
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

	/// <summary>The HP the hero would lose if the turn ended now with the hero on this cell (0 if they can't stand there).</summary>
	public int Danger(Cell cell) => SimulateDanger(cell, out _);

	int SimulateDanger(Cell cell, out IReadOnlyList<FightEvent> events)
	{
		events = [];
		if (Status != FightStatus.Playing || cell != Hero && !IsFree(cell))
			return 0;
		var trial = Clone();
		trial.moves.Clear();
		trial.Hero = cell;
		var hp = trial.Hp;
		events = trial.EndTurn();
		return hp - trial.Hp;
	}

	/// <summary>Net loss and sources in actual initiative order. A blast is separate from enemy strikes.</summary>
	public sealed record Threat(int Loss, int[] Attackers, bool Environment);

	/// <summary>One end-of-turn trial per possible cell, including cells beyond movement range.</summary>
	public IReadOnlyDictionary<Cell, Threat> Threats()
	{
		var map = new Dictionary<Cell, Threat>();
		for (var y = 0; y < Size; y++)
		{
			for (var x = 0; x < Size; x++)
			{
				var cell = new Cell(x, y);
				var loss = SimulateDanger(cell, out var events);
				if (loss <= 0)
					continue;

				var attackers = new List<int>();
				bool environment = false;
				for (int i = 0; i < events.Count; i++)
				{
					if (events[i] is EnemyStruck strike && strike.Cells.Contains(cell))
						attackers.Add(strike.UnitId);
					// EndTurn emits HeroHurt immediately after a strike. An independent hit
					// (including a fuse expiring before initiative) has no attacking unit.
					if (events[i] is HeroHurt && (i == 0 || events[i - 1] is not EnemyStruck))
						environment = true;
				}
				map[cell] = new Threat(loss, attackers.ToArray(), environment);
			}
		}
		return map;
	}

	/// <summary>Every cell's danger (see <see cref="Danger"/>), for the board's reading layer.</summary>
	public IReadOnlyDictionary<Cell, int> DangerMap() => Threats().ToDictionary(pair => pair.Key, pair => pair.Value.Loss);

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
			turn.Explosions.Enqueue((bomb, bomb.Cell, null));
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
			if (strikes && LandsFrom(enemy, enemy.Cell, Hero))
			{
				events.Add(new EnemyStruck(enemy.Id, [Hero], DamageOf(enemy)));
				HurtHero(events, DamageOf(enemy));
			}
			enemy.Slowed = false;
			if (CheckEnd(events))
				return events;
		}

		var (lastMult, apLeft) = (TurnMult, ActionPoints);
		Turn++;
		if (Tableau.Crumble)
		{
			Collapse(phase);
			if (CheckEnd(events))
				return events;
		}
		StartTurn();
		events.Add(new TurnStarted(Turn));
		HeroTurnStarting(events, lastMult, apLeft);
		CheckEnd(events);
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
		/// <summary>Destroyed units and struck obstacles (no unit id), in the order they were spent.</summary>
		public Queue<(Unit? Source, Cell Cell, string? RelicId)> Explosions { get; } = new();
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

	/// <summary>An enemy turns to face a direction (objects have no facing).</summary>
	void Face(Action action, Unit unit, Direction facing, string? relicId = null)
	{
		if (unit.IsObject || unit.Facing == facing)
			return;
		unit.Facing = facing;
		action.Events.Add(new UnitTurned(unit.Id, facing) { RelicId = relicId });
	}

	/// <summary>
	/// A unit has just entered a cell (walking, pushed, pulled, swapped, charging): a hole there takes it, unless it
	/// flies; a rune there strikes it.
	/// </summary>
	void EnterCell(Action action, Unit unit, Cell? cell = null)
	{
		var at = cell ?? unit.Cell;
		if (holes.Contains(at) && !unit.Def.Has(Quirk.Flies))
		{
			Fall(action, unit, at);
			return;
		}
		if (unit.IsObject || !runes.Contains(at) || Source(EffectKind.Runes) is not { } rune)
			return;
		runes.Remove(at);
		action.Events.Add(new RuneTriggered(at) { RelicId = rune.Id });
		Trigger(action, TriggerEvent.Rune, unit, default);
		if (!units.Contains(unit))
			return;
		Deal(action, unit, HitKind.Rune, CalculateHit(action, rune.Effect.Amount, HitTag.Rune), []);
	}

	void HurtHero(List<FightEvent> events, int amount)
	{
		if (amount <= 0 || Invincible)
			return;
		Hp = Math.Max(0, Hp - amount);
		events.Add(new HeroHurt(amount, Hp));
	}

	bool CheckEnd(List<FightEvent> events)
	{
		if (Status != FightStatus.Playing)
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

	void StartTurn()
	{
		foreach (var unit in units)
		{
			unit.TurnStartCell = unit.Cell;
			unit.Open = false;
			unit.GuardReady = unit.Def.Has(Quirk.FrontGuard);
		}
		TurnStartCell = Hero;
		crossingReady = Loadout.Hero.Signature == EffectKind.Crossing;
		RicochetReady = Rules.SharedRicochet || Loadout.Hero.Signature == EffectKind.Ricochet;
		ActionPoints = Loadout.ActionPoints;
		MovementPoints = Loadout.MovementPoints;
		uses.Clear();
		(TurnMult, TurnTotal) = (1, 0);
	}

	// ---- The board's cells (docs/design/board.md) ----

	/// <summary>Whether a push or pull can carry the unit into this cell: a free one, or a hole unless it is heavy.</summary>
	bool CanPush(Unit unit, Cell c) =>
		IsFree(c) || holes.Contains(c) && c != Hero && UnitAt(c) is null && !unit.Def.Has(Quirk.Heavy);

	/// <summary>Whether a unit carried into this cell falls there, ending the push.</summary>
	bool FallsInto(Unit unit, Cell c) => holes.Contains(c) && !unit.Def.Has(Quirk.Flies);

	/// <summary>
	/// A unit falls into a hole and leaves the board. An enemy's fall is a figure (+Mult), then a hit of exactly its
	/// remaining HP, never multiplied, and a kill; it never explodes. An object just disappears (a bomb is defused).
	/// </summary>
	void Fall(Action action, Unit unit, Cell at)
	{
		if (!units.Remove(unit))
			return;
		unit.Cell = at;
		action.Events.Add(new UnitFell(unit.Id, at));
		if (unit.IsObject)
			return;
		Raise(action, Rules.FigureMult, Figure.Fall);
		var damage = unit.Hp;
		unit.Hp = 0;
		action.Total += damage;
		action.Events.Add(new Hit(unit.Id, at, HitKind.Fall, damage, 1, damage, [Figure.Fall], Protection.None, 0, action.Total, action.HeroTurn));
		Defeated(action, unit);
		Trigger(action, TriggerEvent.Killed, unit, default);
	}

	// Each defeated unit is removed once. Read the actual mark before a relic passes it on.
	void Defeated(Action action, Unit unit)
	{
		action.Events.Add(new UnitDefeated(unit.Id, unit.Cell));
		if (!action.HeroTurn || unit.IsObject || !unit.Prey)
			return;
		MarkedKills++;
		DoubleChasse |= lastMarkedKill == Turn;
		lastMarkedKill = Turn;
	}

	/// <summary>A crate struck by a collision or an explosion breaks into floor.</summary>
	void Shatter(Action action, Cell c)
	{
		if (!crates.Remove(c))
			return;
		rocks.Remove(c);
		action.Events.Add(new CellChanged(c, Terrain.Floor));
	}

	/// <summary>
	/// The crumbling edge: the cracked cells collapse into holes and what stood there falls, then the next side
	/// cracks. The hero and a heavy unit don't fall: they slide one cell toward the centre first, so no one is left on
	/// a pillar; if that cell is taken, theirs stays cracked until the next turn.
	/// </summary>
	void Collapse(Action action)
	{
		var centre = new Cell(Size / 2, Size / 2);
		foreach (var c in cracks.OrderBy(c => c.Y).ThenBy(c => c.X).ToList())
		{
			var inward = c.Toward(centre) is { } d ? c + d.Offset() : c;
			if (c == Hero)
			{
				if (!IsFree(inward))
					continue;
				action.Events.Add(new HeroMoved(c, inward));
				Hero = inward;
			}
			else if (UnitAt(c) is { } heavy && heavy.Def.Has(Quirk.Heavy))
			{
				if (!IsFree(inward))
					continue;
				action.Events.Add(new UnitMoved(heavy.Id, c, inward, Pushed: true));
				heavy.Cell = inward;
				EnterCell(action, heavy);
			}
			cracks.Remove(c);
			rocks.Remove(c);
			crates.Remove(c);
			runes.Remove(c);
			holes.Add(c);
			action.Events.Add(new CellChanged(c, Terrain.Hole));
			if (UnitAt(c) is { } unit)
				EnterCell(action, unit, c);
		}
		var next = NextSide();
		cracks.UnionWith(next);
		if (next.Count > 0)
			action.Events.Add(new Cracked(next));
	}

	/// <summary>The next side of the crumbling edge: top, right, bottom, left of the outer ring, then the next ring in.</summary>
	List<Cell> NextSide()
	{
		while (collapsed < 4 * (Size / 2 + 1))
		{
			var (ring, side) = (collapsed / 4, collapsed % 4);
			collapsed++;
			var far = Size - 1 - ring;
			var cells = Enumerable.Range(ring, far - ring + 1).Select(i => side switch
			{
				0 => new Cell(i, ring),
				1 => new Cell(far, i),
				2 => new Cell(i, far),
				_ => new Cell(ring, i),
			}).Where(c => !holes.Contains(c) && !cracks.Contains(c)).ToList();
			if (cells.Count > 0)
				return cells;
		}
		return [];
	}

	/// <summary>The eight neighbours on the board, in reading order. Blasts never hit their centre.</summary>
	public IEnumerable<Cell> Around(Cell c)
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
