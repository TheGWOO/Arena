using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

public sealed partial class Fight
{
	bool crossingReady;

	/// <summary>The shared prey shot and Silence's long return draw from the same use.</summary>
	public bool RicochetReady { get; private set; }

	/// <summary>The hero's own talent on the HUD. A marked shot never spends a crossing.</summary>
	public bool TraitReady => Loadout.Hero.Signature == EffectKind.Ricochet ? RicochetReady : crossingReady;

	/// <summary>The enemy struck when aiming at a legal crossing's landing cell.</summary>
	public Cell? CrossingTarget(int slot, Cell landing)
	{
		if (!crossingReady || Hero.Manhattan(landing) != 2
			|| Hero.LineTo(landing) is not { } direction || !IsFree(landing) || !CanCast(slot))
			return null;
		var spell = Bar[slot];
		var target = Hero + direction.Offset();
		return Loadout.Hero.Supports(spell) && InPattern(spell, target) && Aimable(spell, target)
			&& UnitAt(target) is { IsObject: false } ? target : null;
	}

	void Cross(Action action, Cell landing)
	{
		crossingReady = false;
		if (!IsFree(landing))
			return;
		action.Events.Add(new HeroMoved(Hero, landing) { Crossing = true });
		Hero = landing;
	}

	/// <summary>Whether this spell can still bounce this turn, before choosing a victim.</summary>
	public bool CanRicochet(SpellDef spell) => RicochetReady && spell.CanBounce;

	/// <summary>The prey keeps its local bounce. On a long shot, look for a visible back.</summary>
	Unit? ReboundTarget(Unit target, SpellDef spell, int distance)
	{
		if (!target.Prey && Loadout.Hero.Signature != EffectKind.Ricochet)
			return null;
		var from = target.Cell;
		if (target.Prey && Neighbour(from) is { } neighbour)
			return neighbour;
		if (distance < Rules.FarDistance || spell.Effect == SpellEffect.Pull)
			return null;
		return Enemies.Where(u => u != target && u.SideFrom(from) == AttackSide.Back && HasLineOfSight(from, u.Cell))
			.MinBy(u => (from.Manhattan(u.Cell), u.Cell.Y, u.Cell.X));
	}

	/// <summary>Prefer a living enemy, then an explosive object. Around visits in reading order.</summary>
	Unit? Neighbour(Cell from)
	{
		Unit? explosive = null;
		foreach (var cell in Around(from))
		{
			if (UnitAt(cell) is not { } unit)
				continue;
			if (!unit.IsObject)
				return unit;
			if (unit.Def.Has(Quirk.Explodes))
				explosive ??= unit;
		}
		return explosive;
	}

	void Bounce(Action action, SpellDef spell, Cell from, Cell to, Unit neighbour, bool marked)
	{
		RicochetReady = false;
		var missed = UnitAt(to) != neighbour;
		action.Events.Add(new Ricochet(from, to, missed));
		if (missed)
			return;
		// Inherit the forged Base. No second cast, copied status, native push/pull or drain.
		var power = marked ? spell.Base : Math.Max(1, (int)((long)spell.Base * Rules.UnmarkedRicochetPercent / 100));
		var dart = spell with { Base = power, Effect = SpellEffect.None, Turns = false, Status = SpellStatus.None };
		Strike(action, dart, neighbour, from.Toward(to)!.Value, ricochetFrom: from);
	}
}
