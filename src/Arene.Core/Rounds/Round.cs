using Arene.Core.Content;
using Arene.Core.Grid;
using Arene.Core.Random;

namespace Arene.Core.Rounds;

/// <summary>
/// One round (tableau): the hero spends AP on spells and MP on steps over a few turns to reach a score threshold
/// (docs/design/arena-round.md). Deterministic: the same content, seed and inputs give the same round. Every action
/// returns the events it caused, in order; an illegal action throws, so the game checks first.
/// </summary>
public sealed class Round
{
	readonly Rules rules;
	readonly Pcg32 rng;
	readonly List<Target> targets;
	readonly HashSet<Cell> obstacles;
	readonly List<Card> deck;
	readonly List<Card> hand;
	readonly List<Card> discard;
	readonly HashSet<int> hitThisTurn;
	readonly List<TargetDef> pendingSpawns;
	int nextTargetId;

	Round(Rules rules, RoundDef def, Pcg32 rng)
	{
		this.rules = rules;
		Def = def;
		this.rng = rng;
		targets = [];
		obstacles = [];
		deck = [];
		hand = [];
		discard = [];
		hitThisTurn = [];
		pendingSpawns = [];
	}

	Round(Round other)
	{
		rules = other.rules;
		Def = other.Def;
		rng = other.rng.Clone();
		targets = other.targets.Select(t => t.Clone()).ToList();
		obstacles = [.. other.obstacles];
		deck = [.. other.deck];
		hand = [.. other.hand];
		discard = [.. other.discard];
		hitThisTurn = [.. other.hitThisTurn];
		pendingSpawns = [.. other.pendingSpawns];
		nextTargetId = other.nextTargetId;
		Hero = other.Hero;
		Turn = other.Turn;
		ActionPoints = other.ActionPoints;
		MovementPoints = other.MovementPoints;
		Hearts = other.Hearts;
		Score = other.Score;
		Status = other.Status;
		Loss = other.Loss;
	}

	public RoundDef Def { get; }
	public int Size => rules.GridSize;
	public int TurnsPerRound => rules.TurnsPerRound;
	public int Threshold => Def.Threshold;
	public Cell Hero { get; private set; }
	public int Turn { get; private set; }
	public int ActionPoints { get; private set; }
	public int MovementPoints { get; private set; }
	public int Hearts { get; private set; }
	public int Score { get; private set; }
	public RoundStatus Status { get; private set; }
	public LossReason Loss { get; private set; }
	public IReadOnlyList<Target> Targets => targets;
	public IReadOnlyCollection<Cell> Obstacles => obstacles;
	public IReadOnlyList<Card> Hand => hand;
	public int DeckCount => deck.Count;
	public int DiscardCount => discard.Count;

	/// <summary>Starts the content's first round with its first class; the seed lays out the grid and shuffles the deck.</summary>
	public static Round Start(GameContent content, ulong seed) => Start(content, seed, setup: null);

	public static Round Start(GameContent content, ulong seed, RoundSetup? setup, string? classId = null, string? roundId = null)
	{
		var def = roundId is null ? content.Rounds[0] : content.Rounds.First(r => r.Id == roundId);
		var cls = classId is null ? content.Classes[0] : content.Classes.First(c => c.Id == classId);
		var round = new Round(content.Rules, def, new Pcg32(seed));

		if (setup is null)
			round.LayOut(content);
		else
			round.Place(content, setup);

		var deckIds = setup?.DeckOrder ?? cls.Deck;
		foreach (var id in deckIds)
			round.deck.Add(new Card(round.deck.Count + 1, content.Spells[id]));
		if (setup?.DeckOrder is null)
			round.Shuffle(round.deck);

		round.Turn = 1;
		round.Hearts = content.Rules.Hearts;
		round.StartTurn();
		return round;
	}

	/// <summary>An independent copy, for previews: acting on it leaves this round untouched.</summary>
	public Round Clone() => new(this);

	// ---- Queries ----

	public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Size && c.Y < Size;

	public Target? TargetAt(Cell c) => targets.FirstOrDefault(t => t.Cell == c);

	public bool IsFree(Cell c) => InBounds(c) && !obstacles.Contains(c) && c != Hero && TargetAt(c) is null;

	/// <summary>Whether the hero stands on the target's back side (the half-plane behind its facing).</summary>
	public bool IsBehind(Target t)
	{
		var v = Hero - t.Cell;
		var f = t.Facing.Offset();
		return v.X * f.X + v.Y * f.Y < 0;
	}

	/// <summary>The cells the hero can walk to with the MP left, with each one's cost in MP.</summary>
	public IReadOnlyDictionary<Cell, int> ReachableCells()
	{
		var costs = new Dictionary<Cell, int>();
		if (Status != RoundStatus.Playing)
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

	public bool CanCast(int handIndex) =>
		Status == RoundStatus.Playing && handIndex >= 0 && handIndex < hand.Count
		&& hand[handIndex].Spell.Cost <= ActionPoints;

	/// <summary>The cells the player may pick for the card in hand at this index (empty if it cannot be cast).</summary>
	public IReadOnlyList<Cell> CastCells(int handIndex)
	{
		if (!CanCast(handIndex))
			return [];
		var spell = hand[handIndex].Spell;
		var cells = new List<Cell>();
		foreach (var d in Directions.All)
		{
			switch (spell.Pattern)
			{
				case SpellPattern.Melee:
					var adjacent = Hero + d.Offset();
					if (TargetAt(adjacent) is not null)
						cells.Add(adjacent);
					break;
				case SpellPattern.Line:
				case SpellPattern.Charge:
					for (var k = 1; k <= spell.Range; k++)
					{
						var c = Hero + d.Offset() * k;
						if (!InBounds(c) || obstacles.Contains(c))
							break;
						cells.Add(c);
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

	public Intention IntentionOf(Target t) => t.Def.Behaviour switch
	{
		Behaviour.Brute => t.Cell.IsAdjacent(Hero) ? Intention.Strike : Intention.Step,
		_ => t.Cell.Toward(Hero) is { } d && d != t.Facing ? Intention.Turn : Intention.None,
	};

	/// <summary>The events a cast would cause, without changing this round.</summary>
	public IReadOnlyList<RoundEvent> Preview(int handIndex, Cell cell) => Clone().Cast(handIndex, cell);

	// ---- Actions ----

	public IReadOnlyList<RoundEvent> Move(Cell to)
	{
		if (!ReachableCells().TryGetValue(to, out var cost))
			throw new InvalidOperationException($"The hero cannot reach {to}.");
		var from = Hero;
		Hero = to;
		MovementPoints -= cost;
		return [new HeroMoved(from, to)];
	}

	public IReadOnlyList<RoundEvent> Cast(int handIndex, Cell cell)
	{
		if (!CastCells(handIndex).Contains(cell))
			throw new InvalidOperationException($"Card {handIndex} cannot be cast at {cell}.");
		var card = hand[handIndex];
		var spell = card.Spell;
		var direction = Hero.LineTo(cell)!.Value;
		var events = new List<RoundEvent> { new SpellCast(spell, cell) };

		ActionPoints -= spell.Cost;
		hand.RemoveAt(handIndex);
		discard.Add(card);

		var struck = new List<Target>();
		switch (spell.Pattern)
		{
			case SpellPattern.Melee:
				struck.Add(TargetAt(cell)!);
				break;
			case SpellPattern.Line:
				for (var k = 1; k <= spell.Range; k++)
				{
					var c = Hero + direction.Offset() * k;
					if (!InBounds(c) || obstacles.Contains(c))
						break;
					if (TargetAt(c) is { } t)
						struck.Add(t);
				}
				break;
			case SpellPattern.Charge:
				var start = Hero;
				for (var k = 0; k < spell.Range && IsFree(Hero + direction.Offset()); k++)
					Hero += direction.Offset();
				if (Hero != start)
					events.Add(new HeroMoved(start, Hero));
				if (TargetAt(Hero + direction.Offset()) is { } front)
					struck.Add(front);
				break;
			case SpellPattern.Leap:
				events.Add(new HeroMoved(Hero, cell));
				Hero = cell;
				break;
		}

		var aligned = struck.Count - 1;
		foreach (var target in struck)
		{
			if (!targets.Contains(target))
				continue;
			if (spell.Base > 0)
				SpellHit(target, spell.Base, aligned, events);
			foreach (var effect in spell.Effects)
			{
				if (!targets.Contains(target))
					break;
				Apply(effect, target, direction, events);
			}
		}

		if (Score >= Threshold)
			End(RoundStatus.Won, LossReason.None, events);
		return events;
	}

	public IReadOnlyList<RoundEvent> EndTurn()
	{
		if (Status != RoundStatus.Playing)
			throw new InvalidOperationException("The round is over.");
		var events = new List<RoundEvent>();

		foreach (var target in targets.OrderBy(t => t.Id).ToList())
			Act(target, events);
		if (Hearts <= 0)
		{
			End(RoundStatus.Lost, LossReason.Hearts, events);
			return events;
		}

		foreach (var kind in pendingSpawns)
			Spawn(kind, events);
		pendingSpawns.Clear();

		if (Turn >= TurnsPerRound)
		{
			End(RoundStatus.Lost, LossReason.Threshold, events);
			return events;
		}

		Turn++;
		StartTurn();
		events.Add(new TurnStarted(Turn));
		return events;
	}

	// ---- Rules ----

	void SpellHit(Target target, int damage, int aligned, List<RoundEvent> events)
	{
		var bonuses = new List<MultBonus>();
		if (IsBehind(target))
			bonuses.Add(new MultBonus(Bonus.Behind, 1));
		if (aligned > 0)
			bonuses.Add(new MultBonus(Bonus.Aligned, aligned));
		if (hitThisTurn.Contains(target.Id))
			bonuses.Add(new MultBonus(Bonus.Chain, 1));
		Damage(target, HitKind.Spell, damage, bonuses, events);
	}

	void Damage(Target target, HitKind kind, int damage, IReadOnlyList<MultBonus> bonuses, List<RoundEvent> events)
	{
		var hit = new Hit(target.Id, target.Cell, kind, damage, 1 + bonuses.Sum(b => b.Amount), bonuses);
		events.Add(hit);
		Score += hit.Score;
		hitThisTurn.Add(target.Id);
		target.Hp -= hit.Score;
		if (target.Hp > 0)
			return;
		targets.Remove(target);
		pendingSpawns.Add(target.Def);
		events.Add(new TargetDefeated(target.Id, target.Cell));
	}

	void Apply(Effect effect, Target target, Direction direction, List<RoundEvent> events)
	{
		switch (effect.Kind)
		{
			case EffectKind.Push:
				Push(target, direction, effect.Distance, events);
				break;
			case EffectKind.TurnAway:
				Face(target, direction, events);
				break;
		}
	}

	/// <summary>Pushes a target; the cells it could not travel become an impact hit on it and on the target it hit.</summary>
	void Push(Target target, Direction direction, int distance, List<RoundEvent> events)
	{
		var from = target.Cell;
		var moved = 0;
		var cell = from;
		while (moved < distance && IsFree(cell + direction.Offset()))
		{
			cell += direction.Offset();
			moved++;
		}
		if (moved > 0)
		{
			target.Cell = cell;
			events.Add(new TargetMoved(target.Id, from, cell, Pushed: true));
		}
		var blocked = distance - moved;
		if (blocked == 0)
			return;
		var impact = blocked * rules.ImpactBasePerCell;
		var other = TargetAt(cell + direction.Offset());
		Damage(target, HitKind.Impact, impact, [], events);
		if (other is not null)
			Damage(other, HitKind.Impact, impact, [], events);
	}

	void Face(Target target, Direction facing, List<RoundEvent> events)
	{
		if (target.Facing == facing)
			return;
		target.Facing = facing;
		events.Add(new TargetTurned(target.Id, facing));
	}

	void Act(Target target, List<RoundEvent> events)
	{
		if (target.Def.Behaviour == Behaviour.Brute)
		{
			if (target.Cell.IsAdjacent(Hero))
			{
				Hearts--;
				events.Add(new HeroStruck(target.Id, Hearts));
			}
			else
				Step(target, events);
		}
		if (target.Cell.Toward(Hero) is { } d)
			Face(target, d, events);
	}

	/// <summary>One step toward the hero, on the axis with the larger gap first, then the other; else it stays.</summary>
	void Step(Target target, List<RoundEvent> events)
	{
		var gap = Hero - target.Cell;
		var horizontal = gap.X == 0 ? (Direction?)null : gap.X > 0 ? Direction.Right : Direction.Left;
		var vertical = gap.Y == 0 ? (Direction?)null : gap.Y > 0 ? Direction.Down : Direction.Up;
		var order = Math.Abs(gap.X) > Math.Abs(gap.Y) ? new[] { horizontal, vertical } : [vertical, horizontal];
		foreach (var d in order)
		{
			if (d is not { } dir || !IsFree(target.Cell + dir.Offset()))
				continue;
			var from = target.Cell;
			target.Cell += dir.Offset();
			events.Add(new TargetMoved(target.Id, from, target.Cell, Pushed: false));
			return;
		}
	}

	/// <summary>A replacement enters on a free edge cell not next to the hero, facing them.</summary>
	void Spawn(TargetDef def, List<RoundEvent> events)
	{
		var cells = AllCells().Where(c => IsEdge(c) && IsFree(c) && !c.IsAdjacent(Hero)).ToList();
		if (cells.Count == 0)
			return;
		var cell = cells[rng.NextBelow(cells.Count)];
		var target = new Target(++nextTargetId, def, cell, cell.Toward(Hero) ?? Direction.Down);
		targets.Add(target);
		events.Add(new TargetSpawned(target.Id, cell));
	}

	void End(RoundStatus status, LossReason reason, List<RoundEvent> events)
	{
		Status = status;
		Loss = reason;
		events.Add(new RoundEnded(status, reason));
	}

	void StartTurn()
	{
		ActionPoints = rules.ActionPoints;
		MovementPoints = rules.MovementPoints;
		hitThisTurn.Clear();
		while (hand.Count < rules.HandSize)
		{
			if (deck.Count == 0)
			{
				if (discard.Count == 0)
					break;
				deck.AddRange(discard);
				discard.Clear();
				Shuffle(deck);
			}
			hand.Add(deck[0]);
			deck.RemoveAt(0);
		}
	}

	// ---- Setup ----

	/// <summary>The seeded layout: hero at the bottom centre, obstacles inside the ring, targets two or more cells away.</summary>
	void LayOut(GameContent content)
	{
		Hero = new Cell(Size / 2, Size - 1);
		for (var i = 0; i < Def.Obstacles; i++)
		{
			var inner = AllCells().Where(c => !IsEdge(c) && IsFree(c) && c.Manhattan(Hero) > 1).ToList();
			if (inner.Count == 0)
				break;
			obstacles.Add(inner[rng.NextBelow(inner.Count)]);
		}
		foreach (var kind in Def.Targets)
		{
			var free = AllCells().Where(c => IsFree(c) && c.Manhattan(Hero) >= 2).ToList();
			if (free.Count == 0)
				break;
			var cell = free[rng.NextBelow(free.Count)];
			targets.Add(new Target(++nextTargetId, content.Targets[kind], cell, Directions.All[rng.NextBelow(4)]));
		}
	}

	void Place(GameContent content, RoundSetup setup)
	{
		Hero = setup.Hero;
		foreach (var cell in setup.Obstacles)
			obstacles.Add(cell);
		foreach (var p in setup.Targets)
			targets.Add(new Target(++nextTargetId, content.Targets[p.Kind], p.Cell, p.Facing));
	}

	void Shuffle(List<Card> cards)
	{
		for (var i = cards.Count - 1; i > 0; i--)
		{
			var j = rng.NextBelow(i + 1);
			(cards[i], cards[j]) = (cards[j], cards[i]);
		}
	}

	IEnumerable<Cell> AllCells()
	{
		for (var y = 0; y < Size; y++)
		{
			for (var x = 0; x < Size; x++)
				yield return new Cell(x, y);
		}
	}

	bool IsEdge(Cell c) => c.X == 0 || c.Y == 0 || c.X == Size - 1 || c.Y == Size - 1;
}
