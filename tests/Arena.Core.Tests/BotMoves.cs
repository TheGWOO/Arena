using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Core.Tests;

/// <summary>What the bots share: the casts worth trying from a state, and a key that merges equal states.</summary>
static class BotMoves
{
	/// <summary>One (walk, cast) that does something: the walk first (or none), then the cast, and the fight after it.</summary>
	public sealed record Cast(Cell? Move, int Slot, Cell Target, Fight After);

	/// <summary>Every cast from where the hero stands, then after each walk, in a fixed order.</summary>
	public static IEnumerable<Cast> Casts(Fight f)
	{
		foreach (var move in f.ReachableCells().Keys.Select(c => (Cell?)c).Prepend(null))
		{
			var moved = f.Clone();
			if (move is { } m)
				moved.Move(m);
			for (var slot = 0; slot < moved.Bar.Count; slot++)
			{
				foreach (var target in moved.CastTargets(slot))
				{
					var after = moved.Clone();
					var events = after.Cast(slot, target);
					if (events.Any(e => e is Hit or UnitMoved or UnitTurned or Placed or HeroMoved or Gained or StatusApplied))
						yield return new Cast(move, slot, target, after);
				}
			}
		}
	}

	/// <summary>The script steps of the game's <c>--play</c> option for a cast.</summary>
	public static IEnumerable<string> Script(Cast c)
	{
		if (c.Move is { } m)
			yield return $"cell:{m.X},{m.Y};idle";
		yield return $"key:{c.Slot + 1};cell:{c.Target.X},{c.Target.Y};idle";
	}

	public static string Key(Fight f) =>
		$"{f.Hero}|{f.ActionPoints}|{f.MovementPoints}|{f.Hp}|{f.TurnMult}|{f.TraitReady}|{f.RicochetReady}|{string.Join(";", f.Units.Select(u => $"{u.Id}{u.Cell}{u.Hp}{u.Facing}{u.Prey}{u.GuardReady}{u.Open}"))}|{f.Rocks.Count}|{f.Runes.Count}";
}
