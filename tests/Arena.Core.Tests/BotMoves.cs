using System.Text;
using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Core.Tests;

/// <summary>Legal actions and state comparisons shared by the simulated players.</summary>
static class BotMoves
{
	/// <summary>The walk (or none), then the cast, and the fight after it.</summary>
	public sealed record Cast(Cell? Move, int Slot, Cell Target, Fight After);

	/// <summary>Every cast from where the hero stands, then after each walk, in a fixed order.</summary>
	public static IEnumerable<Cast> Casts(Fight f, bool legacy = false)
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
					if (!legacy || events.Any(e => e is Hit or UnitMoved or UnitTurned or Placed or HeroMoved or Gained or StatusApplied))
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

	/// <summary>For ranking pending strikes before pruning. Keep the actual plan free to walk or cast again.</summary>
	public static Fight ProjectDelayed(Fight f)
	{
		if (f.Delayed.Count == 0 || f.Status != FightStatus.Playing)
			return f;
		var trial = f.Clone();
		trial.EndTurn();
		return trial;
	}

	/// <summary>
	/// Scoped to descendants of one fight, after a cast or EndTurn (no undo). Kit and board rules are fixed.
	/// Keep initiative and strike order. Only terrain and stack maps are unordered.
	/// </summary>
	public static string Key(Fight f, bool legacy = false)
	{
		if (legacy)
			return LegacyKey(f);
		var key = new StringBuilder(240);
		key.Append($"{f.Status}|{f.Turn}|{f.TurnStartCell}|{f.Hero}|{f.ActionPoints}|{f.MovementPoints}|{f.Hp}|");
		key.Append($"{f.TurnMult}|{f.TurnTotal}|{f.BestTurn}|{f.ChallengeMet}|{f.TraitReady}|{f.RicochetReady}|");
		for (var slot = 0; slot < f.Bar.Count; slot++)
			key.Append(f.UsesThisTurn(slot)).Append(',');
		foreach (var u in f.Units)
			key.Append($";{u.Id},{u.Cell},{u.Hp},{u.Facing},{u.Prey},{u.Slowed},{u.GuardReady},{u.Open},{u.Fuse}");
		foreach (var cells in new[] { f.Rocks, f.Crates, f.Holes, f.Cracks, f.Runes })
		{
			key.Append('|');
			if (cells.Count > 0)
				key.AppendJoin(',', cells.Select(c => c.Y * f.Size + c.X).Order());
		}
		foreach (var strike in f.Delayed)
		{
			// Two slots may carry different upgrades of a spell with the same id.
			var slot = Enumerable.Range(0, f.Bar.Count).First(i => ReferenceEquals(f.Bar[i], strike.Spell));
			key.Append($"|{slot},{strike.Target},{strike.Direction},");
			key.AppendJoin(',', strike.Cells);
		}
		key.Append('|');
		foreach (var (id, count) in f.Stacks.OrderBy(pair => pair.Key, StringComparer.Ordinal))
			key.Append($"{id.Length}:{id}={count};");
		return key.ToString();
	}

	static string LegacyKey(Fight f) =>
		$"{f.Hero}|{f.ActionPoints}|{f.MovementPoints}|{f.Hp}|{f.TurnMult}|{f.TraitReady}|{f.RicochetReady}|{string.Join(";", f.Units.Select(u => $"{u.Id}{u.Cell}{u.Hp}{u.Facing}{u.Prey}{u.GuardReady}{u.Open}"))}|{f.Rocks.Count}|{f.Runes.Count}";
}
