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

	/// <summary>The effects held at their grown amounts; rebuilt when a relic grows.</summary>
	List<(string Id, RelicEffect Effect)>? held;

	List<(string Id, RelicEffect Effect)> Held => held ??= Loadout.SourcedEffects(stacks ?? Loadout.Stacks).ToList();

	partial void CopyBuild(Fight other)
	{
		TraitReady = other.TraitReady;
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
	void Grow(Action action, TriggerEvent @event, Unit? subject)
	{
		foreach (var relic in Loadout.Held.Where(r => GrowsOn(r, g => g.On == GrowOn.Event && g.Event == @event)))
		{
			stacks ??= new Dictionary<string, int>(Loadout.Stacks ?? new Dictionary<string, int>());
			var count = stacks.GetValueOrDefault(relic.Id);
			if (GrowsOn(relic, g => g.CloseAfter > 0 && count >= g.CloseAfter
				&& (subject is null || Hero.Manhattan(subject.Cell) > g.Radius)))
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
		var percent = Math.Min(100, Sum(EffectKind.MultCarry));
		var mult = Math.Max(1, lastMult * percent / 100);
		var ap = Math.Min(apLeft, Sum(EffectKind.ApCarry));
		if (mult > 1 || ap > 0)
		{
			action.Mult = mult;
			ActionPoints += ap;
			events.Add(new Carried(mult, ap)
			{
				MultSources = mult > 1 ? CarrySources(EffectKind.MultCarry, percent) : [],
				ApSources = ap > 0 ? CarrySources(EffectKind.ApCarry, ap) : [],
			});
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
					action.Explosions.Enqueue((bomb.Id, bomb.Cell, null));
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
		var marked = unit.Prey;
		var neighbour = ricochetFrom is null && TraitReady && !unit.IsObject
			&& Loadout.Hero.Signature == EffectKind.Ricochet && Loadout.Hero.Supports(spell)
			? ReboundTarget(unit, spell) : null;
		var destination = neighbour?.Cell;
		var recoil = spell.Effect != SpellEffect.Push && spell.TakesRecoil;
		var push = spell.Effect == SpellEffect.Push ? spell.Amount : recoil ? Sum(EffectKind.RangedPush) : 0;
		// A barrel rolls before it breaks. A fall or collision may already have removed it.
		var rolled = push > 0 && spell.Base > 0 && unit.IsObject
			&& unit.Def.Fuse == 0 && unit.Def.Has(Quirk.Explodes);
		if (rolled)
		{
			Displace(action, unit, direction, push, recoil ? EffectKind.RangedPush : null);
			if (!units.Contains(unit))
			{
				Explode(action);
				return;
			}
		}
		if (spell.Base > 0)
		{
			var prey = unit.Prey && !unit.IsObject;
			var side = unit.SideFrom(source);
			var exposed = prey && side != AttackSide.Back ? Source(EffectKind.PreyExposed)?.Id : null;
			if (exposed is not null)
				side = AttackSide.Back;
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
				Raise(action, Rules.FigureMult, Figure.Dos, exposed);
			var values = CalculateHit(action, spell.Base, tags, distance, prey);
			var hit = Deal(action, unit, HitKind.Spell, values, behind ? [Figure.Dos] : [], side);
			if (hit.Damage <= 0)
				neighbour = null;
			if (spell.Effect == SpellEffect.Drain && !unit.IsObject && hit.Damage > 0)
				Heal(action, spell.Amount);
		}
		if (!rolled && units.Contains(unit))
		{
			if (push > 0)
				Displace(action, unit, direction, push, recoil ? EffectKind.RangedPush : null);
			else if (spell.Effect == SpellEffect.Pull)
				Displace(action, unit, direction.Opposite(), spell.Amount);
			else if (spell.Effect == SpellEffect.Swap)
				Swap(action, unit);
		}
		if (spell.Turns && units.Contains(unit) && Hero.Toward(unit.Cell) is { } away)
			Face(action, unit, away);
		if (spell.Status != SpellStatus.None && units.Contains(unit) && !unit.IsObject)
			Mark(action, unit, spell.Status);
		Explode(action);
		if (neighbour is not null && destination is { } to)
			Bounce(action, spell, impact, to, neighbour, marked);
	}

	/// <summary>Leaves a state on a unit; there is one prey at most, so a new one clears the old.</summary>
	void Mark(Action action, Unit unit, SpellStatus status, string? relicId = null, Cell? from = null)
	{
		if (status == SpellStatus.Prey)
		{
			foreach (var other in units)
				other.Prey = false;
			unit.Prey = true;
		}
		else
			unit.Slowed = true;
		action.Events.Add(new StatusApplied(unit.Id, status) { RelicId = relicId, PassedFrom = from });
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

	void Heal(Action action, int amount, string? relicId = null)
	{
		if (Hp >= MaxHp || amount <= 0)
			return;
		var healed = Math.Min(amount, MaxHp - Hp);
		Hp += healed;
		action.Events.Add(new Gained(HeroStat.Hp, healed) { RelicId = relicId, Balance = Hp });
	}

	/// <summary>
	/// Pushes or pulls a unit; if something stops it early, a collision hits it and what it hit. An echo (a push
	/// caused by a collision) never triggers another (docs/design/foundations.md §3.4, rule 4).
	/// </summary>
	void Displace(Action action, Unit unit, Direction direction, int amount, EffectKind? by = null, string? echo = null)
	{
		var (distance, sources) = Push(amount, by, echo);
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
			action.Events.Add(new UnitMoved(unit.Id, from, cell, Pushed: true) { PushSources = sources });
			foreach (var passed in path)
			{
				if (!units.Contains(unit))
					return;
				EnterCell(action, unit, passed);
			}
		}
		if (Source(EffectKind.PushTurns) is { } turns)
			Face(action, unit, direction, turns.Id);
		var lost = distance - path.Count;
		var against = cell + direction.Offset();
		if (lost == 0 || !units.Contains(unit) || against == Hero)
			return;
		var other = UnitAt(against);
		action.Events.Add(new Impact(unit.Id, cell, against, other?.Id, lost) { PushSources = path.Count == 0 ? sources : [] });
		if (!unit.IsObject && !unit.Prey && Source(EffectKind.ImpactMark) is { } brand)
			Mark(action, unit, SpellStatus.Prey, brand.Id);
		var burst = rocks.Contains(against) ? Source(EffectKind.ImpactBlast) : null;
		if (burst is null)
			Shatter(action, against);
		// A collision is a figure: it raises the turn's Mult (twice with the wall rule), then hits both.
		var wall = Source(EffectKind.CollisionFigure);
		Raise(action, Rules.FigureMult * (wall is null ? 1 : 2), Figure.Collision, wall?.Id);
		var values = CalculateHit(action, wall is { } w ? (long)w.Effect.Amount * lost : Rules.CollisionBase, ["collision"]);
		Deal(action, unit, HitKind.Impact, values, [Figure.Collision]);
		if (other is not null && units.Contains(other))
			Deal(action, other, HitKind.Impact, values, []);
		if (burst is { } source)
		{
			// Spend it now so a later impact cannot consume it again. Its blast waits for earlier ones.
			rocks.Remove(against);
			crates.Remove(against);
			action.Explosions.Enqueue((null, against, source.Id));
		}
		if (echo is null && other is not null)
			Trigger(action, TriggerEvent.Collided, other, direction);
	}

	/// <summary>Runs every relic trigger for an event.</summary>
	void Trigger(Action action, TriggerEvent @event, Unit? subject, Direction direction)
	{
		Grow(action, @event, subject);
		foreach (var (id, effect) in Held)
		{
			if (effect.Kind != EffectKind.On || effect.Event != @event)
				continue;
			switch (effect.Do)
			{
				case TriggerAction.GainAp:
					Gain(action, HeroStat.Ap, effect.Amount, id);
					break;
				case TriggerAction.GainMp:
					Gain(action, HeroStat.Mp, effect.Amount, id);
					break;
				case TriggerAction.PlaceRock when subject is not null && subject.Cell != Hero && !rocks.Contains(subject.Cell)
					&& UnitAt(subject.Cell) is null && LeavesPassage(subject.Cell):
					rocks.Add(subject.Cell);
					action.Events.Add(new Placed(subject.Cell, Placement.Rock) { RelicId = id });
					break;
				case TriggerAction.PushOn when subject is not null && units.Contains(subject):
					Displace(action, subject, direction, Math.Max(1, effect.Amount), echo: id);
					break;
				case TriggerAction.AddMult:
					Raise(action, effect.Amount, Figure.Modifier, id);
					break;
				case TriggerAction.Heal:
					Heal(action, effect.Amount, id);
					break;
			}
		}
	}

	void Gain(Action action, HeroStat stat, int amount, string? relicId = null)
	{
		if (amount <= 0)
			return;
		if (stat == HeroStat.Ap)
			ActionPoints += amount;
		else
			MovementPoints += amount;
		action.Events.Add(new Gained(stat, amount) { RelicId = relicId, Balance = stat == HeroStat.Ap ? ActionPoints : MovementPoints });
	}

	void LeaveRunes(Action action, IReadOnlyList<Cell> cells)
	{
		if (Source(EffectKind.Runes) is not { } rune)
			return;
		foreach (var c in cells.Where(c => InBounds(c) && !rocks.Contains(c) && runes.Add(c)))
			action.Events.Add(new Placed(c, Placement.Rune) { RelicId = rune.Id });
	}

	/// <summary>Finish each blast and its pushes before starting the next. Each centre consumes one object.</summary>
	void Explode(Action action)
	{
		while (action.Explosions.TryDequeue(out var centre))
		{
			action.Events.Add(centre switch
			{
				(null, var at, var source) => new RockBurst(at) { RelicId = source },
				(int id, var at, string source) => new PreyExploded(id, at, source),
				(int id, var at, _) => new Exploded(id, at),
			});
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
		var values = CalculateHit(action, Rules.ExplosionBase, ["explosion"]);
		foreach (var cell in Around(at))
		{
			Shatter(action, cell);
			if (cell == Hero)
			{
				if (Rules.ExplosionHeroDamage > 0 && Source(EffectKind.BlastSafe) is { } shield)
					action.Events.Add(new BlastBlocked(cell, Rules.ExplosionHeroDamage, shield.Id));
				else
					HurtHero(action.Events, Rules.ExplosionHeroDamage);
			}
			else if (UnitAt(cell) is { } unit)
				Deal(action, unit, HitKind.Explosion, values, []);
		}
		var push = Sum(EffectKind.BlastPush);
		if (push <= 0)
			return;
		foreach (var d in Directions.All)
		{
			if (UnitAt(at + d.Offset()) is { } unit)
				Displace(action, unit, d, push, EffectKind.BlastPush);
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

	Hit Deal(Action action, Unit unit, HitKind kind, HitValues values, IReadOnlyList<Figure> figures, AttackSide? side = null)
	{
		var (@base, mult, contributions) = values;
		var open = unit.Open;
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
			OpenedShell = !open && unit.Open,
			Contributions = contributions,
		};
		action.Events.Add(hit);
		if (unit.Hp > 0)
			return hit;
		units.Remove(unit);
		action.Events.Add(new UnitDefeated(unit.Id, unit.Cell));
		if (unit.Def.Has(Quirk.Explodes))
			action.Explosions.Enqueue((unit.Id, unit.Cell, null));
		else if (unit.Prey && Source(EffectKind.PreyBlast) is { } powder)
			action.Explosions.Enqueue((unit.Id, unit.Cell, powder.Id));
		if (unit.IsObject)
			return hit;
		if (unit.Prey)
		{
			unit.Prey = false;
			if (Source(EffectKind.PreyPasses) is { } passes
				&& Enemies.OrderBy(e => e.Cell.Manhattan(unit.Cell)).ThenBy(e => e.Id).FirstOrDefault() is { } next)
				Mark(action, next, SpellStatus.Prey, passes.Id, unit.Cell);
			Trigger(action, TriggerEvent.KilledPrey, unit, default);
		}
		Trigger(action, TriggerEvent.Killed, unit, default);
		if (figures.Contains(Figure.Dos))
			Trigger(action, TriggerEvent.KilledFromBehind, unit, default);
		return hit;
	}
}
