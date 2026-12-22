using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

// The hero's spells and relics: casting, striking, placing, the turn's Mult and the relics' triggers.
public sealed partial class Fight
{
	/// <summary>A delayed spell waiting to land: where it was aimed, the cells it covers and the cast's direction.</summary>
	public sealed record DelayedStrike(SpellDef Spell, Cell Target, IReadOnlyList<Cell> Cells, Direction Direction);

	readonly List<DelayedStrike> delayed = [];

	/// <summary>The delayed spells that land at the start of the hero's next turn, in cast order.</summary>
	public IReadOnlyList<DelayedStrike> Delayed => delayed;

	/// <summary>The growing relics' stacks, once one grew in this fight (until then, the loadout's).</summary>
	Dictionary<string, int>? stacks;

	public int PreyKillsThisTurn { get; private set; }

	/// <summary>The effects held at their grown amounts; rebuilt when a relic grows.</summary>
	List<(string Id, RelicEffect Effect)>? held;

	List<(string Id, RelicEffect Effect)> Held => held ??= Loadout.SourcedEffects(stacks ?? Loadout.Stacks).ToList();

	partial void CopyBuild(Fight other)
	{
		TraitReady = other.TraitReady;
		PreyKillsThisTurn = other.PreyKillsThisTurn;
		delayed.AddRange(other.delayed);
		if (other.stacks is not null)
			stacks = new Dictionary<string, int>(other.stacks);
	}

	/// <summary>
	/// The growing relics' stacks to carry into the run: the loadout's, what grew in this fight and, once it is won,
	/// a growth for the fight and one for a boss (docs/design/pool.md, « Growth »).
	/// </summary>
	public IReadOnlyDictionary<string, int> Stacks
	{
		get
		{
			var after = new Dictionary<string, int>(stacks ?? Loadout.Stacks ?? new Dictionary<string, int>());
			if (Status != FightStatus.Won)
				return after;
			foreach (var relic in Loadout.Held.Where(r => GrowsOn(r, g => g.On == GrowOn.Fight || g.On == GrowOn.Boss && Tableau.Boss)))
				after[relic.Id] = after.GetValueOrDefault(relic.Id) + 1;
			return after;
		}
	}

	static bool GrowsOn(RelicDef relic, Func<Growth, bool> when) => relic.Effects.Any(e => e.Grow is { } g && when(g));

	/// <summary>Each relic that grows on this event grows once.</summary>
	void Grow(Action action, TriggerEvent @event)
	{
		if (@event == TriggerEvent.KilledPrey)
			PreyKillsThisTurn++;
		foreach (var relic in Loadout.Held.Where(r => GrowsOn(r, g => g.On == GrowOn.Event && g.Event == @event)))
		{
			stacks ??= new Dictionary<string, int>(Loadout.Stacks ?? new Dictionary<string, int>());
			var count = stacks.GetValueOrDefault(relic.Id);
			if (PreyKillsThisTurn != 2 && GrowsOn(relic, g => g.PairAfter > 0 && count >= g.PairAfter))
				continue;
			stacks[relic.Id] = count + 1;
			held = null;
			action.Events.Add(new Grew(relic.Id, stacks[relic.Id]));
		}
	}

	/// <summary>
	/// The hero's turn begins: the Mult and AP carried over (their relics), then the delayed spells land, in the new
	/// turn's Mult, from where the hero stands.
	/// </summary>
	partial void HeroTurnStarting(List<FightEvent> events, long lastMult, int apLeft)
	{
		var action = HeroAction(events);
		var percent = Math.Min(100, Effects(EffectKind.MultCarry).Sum(e => e.Amount));
		var mult = Math.Max(1, lastMult * percent / 100);
		var ap = Math.Min(apLeft, Effects(EffectKind.ApCarry).Sum(e => e.Amount));
		if (mult > 1 || ap > 0)
		{
			action.Mult = mult;
			ActionPoints += ap;
			events.Add(new Carried(mult, ap));
		}
		var landing = delayed.ToList();
		delayed.Clear();
		foreach (var strike in landing)
		{
			events.Add(new DelayedLanded(strike.Cells, strike.Spell));
			StrikeArea(action, strike.Spell, strike.Target, strike.Cells, strike.Direction, late: true);
		}
		Close(action);
	}
	/// <summary>How many times the spell in this slot has been cast this turn.</summary>
	public int UsesThisTurn(int slot) => uses.GetValueOrDefault(slot);
	public bool CanCast(int slot)
	{
		if (Status != FightStatus.Playing || slot < 0 || slot >= Bar.Count)
			return false;
		var spell = Bar[slot];
		if (spell.Cost > ActionPoints || !spell.Unlimited && UsesThisTurn(slot) >= spell.Uses)
			return false;
		return spell.Effect switch
		{
			SpellEffect.Bleed or SpellEffect.Rage => Hp > spell.Amount,
			SpellEffect.Detonate => Bombs().Any(),
			SpellEffect.Rewind => TurnStartCell != Hero && IsFree(TurnStartCell),
			_ => true,
		};
	}

	/// <summary>The bombs on the board, in the order they were laid.</summary>
	IEnumerable<Unit> Bombs() => units.Where(u => u.Def.Id == GameContent.BombId).OrderBy(u => u.Id);

	/// <summary>The cells the player may aim the spell in this slot at (empty if it cannot be cast).</summary>
	public IReadOnlyList<Cell> CastTargets(int slot)
	{
		if (!CanCast(slot))
			return [];
		var spell = Bar[slot];
		return RangeCells(slot).Where(r => r.Sight && (Aimable(spell, r.Cell) || CrossingTarget(slot, r.Cell) is not null))
			.Select(r => r.Cell).ToList();
	}

	/// <summary>Whether the spell in this slot can be aimed at this cell: one of <see cref="CastTargets"/>, checked alone.</summary>
	public bool CanCastAt(int slot, Cell target)
	{
		if (!CanCast(slot))
			return false;
		var spell = Bar[slot];
		if (spell.OnSelf)
			return target == Hero && Aimable(spell, target);
		if (CrossingTarget(slot, target) is not null)
			return true;
		return InBounds(target) && target != Hero && (spell.Aim == Aim.Rock || !rocks.Contains(target)) && InPattern(spell, target)
			&& (!spell.LineOfSight || HasLineOfSight(Hero, target)) && Aimable(spell, target);
	}

	bool Aimable(SpellDef spell, Cell c) => spell.Aim switch
	{
		Aim.Unit => UnitAt(c) is not null && (spell.Effect != SpellEffect.Swap || !IsHole(c)),
		Aim.Empty => IsFree(c) && (spell.Effect != SpellEffect.PlaceRock || LeavesPassage(c)),
		Aim.Rock => rocks.Contains(c) && !crates.Contains(c),
		Aim.Prey => UnitAt(c) is { Prey: true },
		_ => !rocks.Contains(c),
	};

	/// <summary>New rocks may force detours but must keep each connected enemy within reach.</summary>
	bool LeavesPassage(Cell rock) => Enemies.All(enemy => HasPath(enemy, rock) || !HasPath(enemy, null));

	// Follow the terrain alone. Units and objects can move or die, and next turn restores movement points.
	bool HasPath(Unit enemy, Cell? rock)
	{
		var seen = new HashSet<Cell> { Hero };
		var frontier = new Queue<Cell>();
		frontier.Enqueue(Hero);
		while (frontier.TryDequeue(out var cell))
		{
			foreach (var d in Directions.All)
			{
				var next = cell + d.Offset();
				if (next == rock || !Walks(enemy, next) || !seen.Add(next))
					continue;
				if (next == enemy.Cell)
					return true;
				frontier.Enqueue(next);
			}
		}
		return false;
	}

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
				if (c == Hero || rocks.Contains(c) && spell.Aim != Aim.Rock || !InPattern(spell, c))
					continue;
				cells.Add((c, !spell.LineOfSight || HasLineOfSight(Hero, c)));
			}
		}
		if (TraitReady && Loadout.Hero.Signature == EffectKind.Crossing && Loadout.Hero.Supports(spell))
		{
			foreach (var direction in Directions.All)
			{
				var landing = Hero + direction.Offset() * 2;
				if (CrossingTarget(slot, landing) is not null)
					cells.Add((landing, true));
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

	/// <summary>The cells a spell aimed at a target covers: what the player sees highlighted, and what it hits.</summary>
	public IReadOnlyList<Cell> AreaOf(int slot, Cell target)
	{
		var spell = Bar[slot];
		target = CrossingTarget(slot, target) ?? target;
		IEnumerable<Cell> cells = spell.Area switch
		{
			Area.Line when Hero.LineTo(target) is { } d => LineCells(Hero, d, spell.RangeMax),
			Area.Cross => Directions.All.Select(d => target + d.Offset()).Prepend(target),
			Area.Circle => Around(target).Prepend(target),
			_ => [target],
		};
		return cells.Where(c => InBounds(c) && !rocks.Contains(c) && (c != Hero || !spell.IsArea)).Distinct().ToList();
	}

	/// <summary>HP lost to ending the turn after a legal cast, including the new positions after a swap.</summary>
	public int DangerAfterCast(int slot, Cell target)
	{
		var trial = Clone();
		trial.Cast(slot, target);
		if (trial.Status != FightStatus.Playing)
			return 0;
		var hp = trial.Hp;
		trial.EndTurn();
		return hp - trial.Hp;
	}

	/// <summary>Replay on a clone so the preview follows the actual chain, including kills that change its path.</summary>
	public CastPreview Preview(int slot, Cell target)
	{
		var trial = Clone();
		var events = trial.Cast(slot, target);
		return CastPreview.From(Bar[slot], events, trial.ActionPoints);
	}

	public IReadOnlyList<FightEvent> Cast(int slot, Cell target)
	{
		if (!CanCastAt(slot, target))
			throw new InvalidOperationException($"Slot {slot} cannot be cast at {target}.");
		var spell = Bar[slot];
		Cell? landing = null;
		if (CrossingTarget(slot, target) is { } enemy)
			(landing, target) = (target, enemy);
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
			case SpellEffect.Rage:
				Pay(action, spell.Amount);
				Raise(action, spell.Mult, Figure.Modifier);
				break;
			case SpellEffect.Detonate:
				foreach (var bomb in Bombs().ToList())
				{
					units.Remove(bomb);
					action.Events.Add(new UnitDefeated(bomb.Id, bomb.Cell));
					action.Explosions.Enqueue((bomb.Id, bomb.Cell));
				}
				Explode(action);
				break;
			case SpellEffect.Rewind:
				action.Events.Add(new HeroMoved(Hero, TurnStartCell, Leap: true));
				Hero = TurnStartCell;
				Trigger(action, TriggerEvent.Teleported, null, default);
				break;
			case SpellEffect.Burst:
				// a rock bursts, or an empty cell (a firecracker): either way an explosion there
				if (rocks.Remove(target))
					action.Events.Add(new RockBurst(target));
				Blast(action, target);
				Explode(action);
				break;
			case SpellEffect.None when spell.Delay:
				var cells = AreaOf(slot, target);
				delayed.Add(new DelayedStrike(spell, target, cells, direction));
				action.Events.Add(new DelayedPlaced(cells, spell));
				break;
			default:
				StrikeArea(action, spell, target, AreaOf(slot, target), direction, late: false);
				break;
		}

		if (landing is { } to)
			Cross(action, to);
		if (!ChallengeMet && Tableau.Challenge != Challenge.None)
			ChallengeMet = MeetsChallenge(action);
		Close(action);
		CheckEnd(action.Events);
		return action.Events;
	}

	// A single direct cast, including the chain it caused. Only damage to a foe advances the total.
	bool MeetsChallenge(Action action)
	{
		var previous = TurnTotal;
		int? first = null;
		foreach (var hit in action.Events.OfType<Hit>())
		{
			if (hit.Total <= previous)
				continue;
			previous = hit.Total;
			first ??= hit.UnitId;
			if (Tableau.Challenge switch
			{
				Challenge.Pair => hit.UnitId != first,
				Challenge.Back => hit.Figures.Contains(Figure.Dos),
				Challenge.Impact => hit.Kind == HitKind.Impact,
				_ => false,
			})
				return true;
		}
		return false;
	}

	/// <summary>A figure (or a modifier) raises the running Mult for this hit and every later one.</summary>
	void Raise(Action action, long by, Figure source, string? relicId = null)
	{
		if (by <= 0)
			return;
		action.Mult += by;
		action.Events.Add(new MultRaised(action.Mult, by, source) { RelicId = relicId });
	}

	/// <summary>The Mult a hit with these tags uses: the running Mult, plus its +Mult, times its ×Mult.</summary>
	long HitMult(Action action, IReadOnlyCollection<string> tags, int distance)
	{
		var mult = action.Mult + Bonus(EffectKind.Mult, tags, distance);
		foreach (var times in Effects(EffectKind.Times).Where(e => e.Tags.All(tags.Contains)))
			mult *= times.Amount;
		return mult;
	}

	IEnumerable<RelicEffect> Effects(EffectKind kind) => Held.Where(pair => pair.Effect.Kind == kind).Select(pair => pair.Effect);

	/// <summary>The +Base or +Mult the relics give a hit with these tags, at this distance from the hero.</summary>
	long Bonus(EffectKind kind, IReadOnlyCollection<string> tags, int distance) =>
		Effects(kind).Where(e => e.Tags.All(tags.Contains)).Sum(e => (long)e.Amount * PerValue(e.Per, distance));

	int PerValue(Per per, int distance) => per switch
	{
		Per.Distance => distance,
		Per.MissingHp => (MaxHp - Hp) / Rules.MissingHpStep,
		Per.MpLeft => MovementPoints,
		Per.AdjacentEnemies => Enemies.Count(e => e.Cell.IsAdjacent(Hero)),
		_ => 1,
	};

	/// <summary>A spell strikes every unit on its cells (after leaving runes, for an area).</summary>
	void StrikeArea(Action action, SpellDef spell, Cell target, IReadOnlyList<Cell> cells, Direction direction, bool late)
	{
		if (spell.IsArea)
			LeaveRunes(action, cells);
		foreach (var unit in cells.Select(UnitAt).OfType<Unit>().ToList())
		{
			// Pushes go away from where the spell lands: along the cast for the aimed cell and lines, outward for the rest.
			var push = spell.Area == Area.Line || unit.Cell == target ? direction : target.Toward(unit.Cell) ?? direction;
			Strike(action, spell, unit, push, late);
		}
	}

	void Strike(Action action, SpellDef spell, Unit unit, Direction direction, bool late = false, Cell? ricochetFrom = null)
	{
		if (!units.Contains(unit))
			return;
		var source = ricochetFrom ?? Hero;
		var impact = unit.Cell;
		var neighbour = unit.Prey && ricochetFrom is null && TraitReady && Loadout.Hero.Signature == EffectKind.Ricochet
			&& Loadout.Hero.Supports(spell) ? Neighbour(impact) : null;
		var destination = neighbour?.Cell;
		var push = spell.Effect == SpellEffect.Push ? spell.Amount
			: spell.TakesRecoil ? Effects(EffectKind.RangedPush).Sum(e => e.Amount) : 0;
		// A barrel rolls before it breaks. A fall or collision may already have removed it.
		var rolled = push > 0 && spell.Base > 0 && unit.IsObject
			&& unit.Def.Fuse == 0 && unit.Def.Has(Quirk.Explodes);
		if (rolled)
		{
			Displace(action, unit, direction, push + Loadout.PushBonus, echo: false);
			if (!units.Contains(unit))
			{
				Explode(action);
				return;
			}
		}
		if (spell.Base > 0)
		{
			var prey = unit.Prey && !unit.IsObject;
			var exposed = prey && Effects(EffectKind.PreyExposed).Any();
			var side = exposed ? AttackSide.Back : unit.SideFrom(source);
			var behind = !unit.IsObject && side == AttackSide.Back;
			var distance = source.Manhattan(impact);
			List<string> tags = [.. spell.HitTags, "spell"];
			if (behind)
				tags.Add("dos");
			if (distance >= Rules.FarDistance)
				tags.Add("far");
			if (prey)
				tags.Add("proie");
			if (unit.Slowed)
				tags.Add("slowed");
			if (late)
				tags.Add("delayed");
			if (behind)
				Raise(action, Rules.FigureMult, Figure.Dos);
			var @base = spell.Base + Bonus(EffectKind.Base, tags, distance);
			var mult = HitMult(action, tags, distance) + (prey ? Rules.PreyMult : 0);
			var hit = Deal(action, unit, HitKind.Spell, @base, mult, behind ? [Figure.Dos] : [], side);
			if (hit.Damage <= 0)
				neighbour = null;
			if (spell.Effect == SpellEffect.Drain && !unit.IsObject && hit.Damage > 0)
				Heal(action, spell.Amount);
		}
		if (!rolled && units.Contains(unit))
		{
			if (push > 0)
				Displace(action, unit, direction, push + Loadout.PushBonus, echo: false);
			else if (spell.Effect == SpellEffect.Pull)
				Displace(action, unit, direction.Opposite(), spell.Amount + Loadout.PushBonus, echo: false);
			else if (spell.Effect == SpellEffect.Swap)
				Swap(action, unit);
		}
		if (spell.Turns && units.Contains(unit) && Hero.Toward(unit.Cell) is { } away)
			Face(action, unit, away);
		if (spell.Status != SpellStatus.None && units.Contains(unit) && !unit.IsObject)
			Mark(action, unit, spell.Status);
		Explode(action);
		if (neighbour is not null && destination is { } to)
			Bounce(action, spell, impact, to, neighbour);
	}

	/// <summary>Leaves a state on a unit; there is one prey at most, so a new one clears the old.</summary>
	void Mark(Action action, Unit unit, SpellStatus status)
	{
		if (status == SpellStatus.Prey)
		{
			foreach (var other in units)
				other.Prey = false;
			unit.Prey = true;
		}
		else
			unit.Slowed = true;
		action.Events.Add(new StatusApplied(unit.Id, status));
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
		Pay(action, spell.Amount);
		Gain(action, HeroStat.Ap, Rules.BleedAp);
	}

	/// <summary>The hero pays HP for a spell (never the last: the spell cannot be cast then).</summary>
	void Pay(Action action, int amount)
	{
		Hp -= amount;
		action.Events.Add(new HeroPaid(amount, Hp));
	}

	void Heal(Action action, int amount)
	{
		if (Hp >= MaxHp || amount <= 0)
			return;
		var healed = Math.Min(amount, MaxHp - Hp);
		Hp += healed;
		action.Events.Add(new Gained(HeroStat.Hp, healed));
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
		while (path.Count < distance && CanPush(unit, cell + direction.Offset()))
		{
			cell += direction.Offset();
			path.Add(cell);
			if (FallsInto(unit, cell))
				break;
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
		var burst = rocks.Contains(against) && Effects(EffectKind.ImpactBlast).Any();
		if (!burst)
			Shatter(action, against);
		// A collision is a figure: it raises the turn's Mult (twice with the wall rule), then hits both.
		var wall = Effects(EffectKind.CollisionFigure).FirstOrDefault();
		Raise(action, Rules.FigureMult * (wall is null ? 1 : 2), Figure.Collision);
		List<string> tags = ["collision"];
		var @base = (wall is null ? Rules.CollisionBase : (long)wall.Amount * lost) + Bonus(EffectKind.Base, tags, 0);
		var mult = HitMult(action, tags, 0);
		Deal(action, unit, HitKind.Impact, @base, mult, [Figure.Collision]);
		if (other is not null && units.Contains(other))
			Deal(action, other, HitKind.Impact, @base, mult, []);
		if (burst)
		{
			// Spend it now so a later impact cannot consume it again. Its blast waits for earlier ones.
			rocks.Remove(against);
			crates.Remove(against);
			action.Explosions.Enqueue((null, against));
		}
		if (!echo && other is not null)
			Trigger(action, TriggerEvent.Collided, other, direction);
	}

	/// <summary>Runs every relic trigger for an event.</summary>
	void Trigger(Action action, TriggerEvent @event, Unit? subject, Direction direction)
	{
		Grow(action, @event);
		foreach (var (id, effect) in Held)
		{
			if (effect.Kind != EffectKind.On || effect.Event != @event)
				continue;
			switch (effect.Do)
			{
				case TriggerAction.GainAp:
					Gain(action, HeroStat.Ap, effect.Amount);
					break;
				case TriggerAction.GainMp:
					Gain(action, HeroStat.Mp, effect.Amount);
					break;
				case TriggerAction.PlaceRock when subject is not null && subject.Cell != Hero && !rocks.Contains(subject.Cell)
					&& UnitAt(subject.Cell) is null && LeavesPassage(subject.Cell):
					rocks.Add(subject.Cell);
					action.Events.Add(new Placed(subject.Cell, Placement.Rock));
					break;
				case TriggerAction.PushOn when subject is not null && units.Contains(subject):
					Displace(action, subject, direction, Math.Max(1, effect.Amount), echo: true);
					break;
				case TriggerAction.AddMult:
					Raise(action, effect.Amount, Figure.Modifier, id);
					break;
				case TriggerAction.Heal:
					Heal(action, effect.Amount);
					break;
			}
		}
	}

	void Gain(Action action, HeroStat stat, int amount)
	{
		if (amount <= 0)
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

	/// <summary>Finish each blast and its pushes before starting the next. Each centre consumes one object.</summary>
	void Explode(Action action)
	{
		while (action.Explosions.TryDequeue(out var centre))
		{
			action.Events.Add(centre.UnitId is { } id ? new Exploded(id, centre.Cell) : new RockBurst(centre.Cell));
			Blast(action, centre.Cell);
		}
	}

	/// <summary>
	/// An explosion at a cell: a figure if a foe is caught, then a hit on its eight neighbours (the hero is hurt instead, unless a rule
	/// spares the hero); with the blast rule, the four orthogonal neighbours left standing are pushed away.
	/// </summary>
	void Blast(Action action, Cell at)
	{
		if (Around(at).Any(c => UnitAt(c) is { IsObject: false }))
		{
			Raise(action, Rules.FigureMult, Figure.Explosion);
			Trigger(action, TriggerEvent.Exploded, null, default);
		}
		List<string> tags = ["explosion"];
		var mult = HitMult(action, tags, 0);
		var @base = Rules.ExplosionBase + Bonus(EffectKind.Base, tags, 0);
		foreach (var cell in Around(at))
		{
			Shatter(action, cell);
			if (cell == Hero && !Effects(EffectKind.BlastSafe).Any())
				HurtHero(action.Events, Rules.ExplosionHeroDamage);
			else if (UnitAt(cell) is { } unit)
				Deal(action, unit, HitKind.Explosion, @base, mult, []);
		}
		var push = Effects(EffectKind.BlastPush).Sum(e => e.Amount);
		if (push <= 0)
			return;
		foreach (var d in Directions.All)
		{
			if (UnitAt(at + d.Offset()) is { } unit)
				Displace(action, unit, d, push + Loadout.PushBonus, echo: false);
		}
	}

	// A back hit, blast or impact opens a shell before damage. Only a straight spell spends a guard.
	static Protection Protect(Unit unit, HitKind kind, AttackSide? side)
	{
		if (unit.Def.Has(Quirk.Carapace) && !unit.Open)
		{
			unit.Open = kind is HitKind.Impact or HitKind.Explosion || side == AttackSide.Back;
			if (!unit.Open)
				return Protection.Shell;
		}
		if (!unit.GuardReady || side != AttackSide.Front)
			return Protection.None;
		unit.GuardReady = false;
		return Protection.Guard;
	}

	Hit Deal(Action action, Unit unit, HitKind kind, long @base, long mult, IReadOnlyList<Figure> figures, AttackSide? side = null)
	{
		var protection = Protect(unit, kind, side);
		if (protection != Protection.None)
			@base -= @base * Rules.ProtectionPercent / 100;
		var damage = @base * mult;
		unit.Hp = Math.Max(0, unit.Hp - damage);
		if (!unit.IsObject)
			action.Total += damage;
		var hit = new Hit(unit.Id, unit.Cell, kind, @base, mult, damage, figures, protection, unit.Hp, action.Total, action.HeroTurn)
		{
			Prey = kind == HitKind.Spell && unit.Prey,
			Side = unit.IsObject ? null : side,
		};
		action.Events.Add(hit);
		if (unit.Hp > 0)
			return hit;
		units.Remove(unit);
		action.Events.Add(new UnitDefeated(unit.Id, unit.Cell));
		if (unit.Def.Has(Quirk.Explodes))
			action.Explosions.Enqueue((unit.Id, unit.Cell));
		if (unit.IsObject)
			return hit;
		if (unit.Prey)
		{
			unit.Prey = false;
			if (Effects(EffectKind.PreyPasses).Any()
				&& Enemies.OrderBy(e => e.Cell.Manhattan(unit.Cell)).ThenBy(e => e.Id).FirstOrDefault() is { } next)
				Mark(action, next, SpellStatus.Prey);
			Trigger(action, TriggerEvent.KilledPrey, unit, default);
		}
		Trigger(action, TriggerEvent.Killed, unit, default);
		if (figures.Contains(Figure.Dos))
			Trigger(action, TriggerEvent.KilledFromBehind, unit, default);
		return hit;
	}
}
