using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

// Where a spell can land and what the hero can see before committing to the cast.
public sealed partial class Fight
{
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
		return TargetsInRange(slot, RangeCells(slot));
	}

	/// <summary>The hand shows the range even when the spell is exhausted. Compute sight just once.</summary>
	public (IReadOnlyList<(Cell Cell, bool Sight)> Range, IReadOnlyList<Cell> Targets) AimOptions(int slot)
	{
		var range = RangeCells(slot);
		return (range, CanCast(slot) ? TargetsInRange(slot, range) : []);
	}

	IReadOnlyList<Cell> TargetsInRange(int slot, IReadOnlyList<(Cell Cell, bool Sight)> range)
	{
		var spell = Bar[slot];
		return range.Where(r => r.Sight && (Aimable(spell, r.Cell) || CrossingTarget(slot, r.Cell) is not null
			|| ThroughRing(slot, r.Cell) is not null))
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
		if (CrossingTarget(slot, target) is not null || ThroughRing(slot, target) is not null)
			return true;
		return InBounds(target) && target != Hero && (spell.Aim == Aim.Rock || !rocks.Contains(target)) && InPattern(spell, target)
			&& (!spell.LineOfSight || HasLineOfSight(Hero, target)) && Aimable(spell, target);
	}

	/// <summary>Aim at an empty entrance. Previewing a walk uses the same ray from the proposed cell.</summary>
	public RingShot? ThroughRing(int slot, Cell entry, Cell? standing = null)
	{
		if (Tableau.PassageSpell is null || Tableau.PassageSpell != Bar[slot].Id || Tableau.Passage is not { } pair
			|| entry != pair.A && entry != pair.B || !PassageOpen || !CanCast(slot))
			return null;
		var from = standing ?? Hero;
		var exit = entry == pair.A ? pair.B : pair.A;
		if (from == exit || from.LineTo(entry) is not { } direction)
			return null;

		var delta = direction.Offset();
		for (var c = from + delta; c != entry; c += delta)
			if (c == exit || IsRock(c) || UnitAt(c) is not null)
				return null;
		var spell = Bar[slot];
		var cell = exit;
		for (var distance = from.Manhattan(entry) + 1; distance <= spell.RangeMax; distance++)
		{
			cell += delta;
			if (!InBounds(cell) || IsRock(cell) || cell == from || cell == entry)
				break;
			if (UnitAt(cell) is not null)
				return distance >= spell.RangeMin ? new RingShot(entry, exit, cell, distance) : null;
		}
		return null;
	}

	bool Aimable(SpellDef spell, Cell c) => spell.Aim switch
	{
		Aim.Unit => UnitAt(c) is not null && (spell.Effect != SpellEffect.Swap || !IsHole(c)),
		Aim.Empty => spell.Effect == SpellEffect.PlaceRock ? CanPlaceRock(c) : IsFree(c),
		Aim.Rock => rocks.Contains(c) && !crates.Contains(c),
		Aim.Prey => UnitAt(c) is { Prey: true },
		_ => !rocks.Contains(c),
	};

	bool CanPlaceRock(Cell cell) => IsFree(cell) && LeavesPassage(cell);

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
				if (c == Hero || rocks.Contains(c) && spell.Aim != Aim.Rock
					|| !InPattern(spell, c) && ThroughRing(slot, c) is null)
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
		target = CrossingTarget(slot, target) ?? ThroughRing(slot, target)?.Target ?? target;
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
		return trial.EndTurnLoss();
	}

	// Only on a trial. Use its actual occupants after the cast, including the other half of a swap.
	int EndTurnLoss()
	{
		if (Status != FightStatus.Playing)
			return 0;
		var hp = Hp;
		EndTurn();
		return hp - Hp;
	}

	/// <summary>Replay on a clone so the preview follows the actual chain, including kills that change its path.</summary>
	public CastPreview Preview(int slot, Cell target)
	{
		var trial = Clone();
		var events = trial.Cast(slot, target);
		var ap = trial.ActionPoints;
		var danger = trial.Hero == Hero ? 0 : trial.EndTurnLoss();
		return CastPreview.From(Bar[slot], events, ap, danger);
	}
}
