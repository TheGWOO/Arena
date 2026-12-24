using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Random;
using Arena.Core.Tests;

namespace Arena.Simulation;

static class Diagnostics
{
	public static void Run(bool legacy)
	{
		var files = DirectorySource.FindRepositoryContent();
		var classic = GameContent.Load(files);
		var source = new TrialSource(files, "last");
		var last = GameContent.Load(source);
		if (!source.Found || last.Problems.Count + classic.Problems.Count != 0)
			throw new InvalidDataException("Missing or invalid catalogue.");
		InspectMoves(classic, legacy);
		foreach (var (a, b) in new[] { (1007UL, 1004UL), (1030UL, 7UL) })
		foreach (var offset in new[] { 0UL, 2 * (a - b) })
		{
			var equal = Enumerable.Range(1, 1000).Count(i =>
				new Pcg32((ulong)i, a).NextUInt() == new Pcg32((ulong)i + offset, b).NextUInt());
			Console.WriteLine($"Streams {a}/{b} offset {offset}, equal first words {equal}/1000");
		}
		InspectScores(classic, legacy);
		TryOpenings(last, legacy);
	}

	static void InspectMoves(GameContent content, bool legacy)
	{
		var fresh = Loadout.Fresh(content);
		var kit = fresh with { Bar = [.. fresh.Bar, content.Spells["rage"], content.Spells["glas"], content.Spells["rempart"]] };
		var fight = Fight.Start(content, content.Tableau("s1a"), kit);
		var casts = BotMoves.Casts(fight, legacy).Where(c => c.Move is null).ToList();
		for (var slot = 3; slot < kit.Bar.Count; slot++)
		{
			var moves = casts.Where(c => c.Slot == slot).ToList();
			var keys = moves.Select(c => BotMoves.Key(c.After, legacy)).Distinct().Count();
			Console.WriteLine($"{kit.Bar[slot].Id} from spawn, legal {fight.CastTargets(slot).Count}, generated {moves.Count}, keys {keys}");
		}
		var left = casts.Single(c => c.Slot == 5 && c.Target == new Cell(2, 6)).After;
		var right = casts.Single(c => c.Slot == 5 && c.Target == new Cell(4, 6)).After;
		Console.WriteLine($"Wall C7/E7 same key {BotMoves.Key(left, legacy) == BotMoves.Key(right, legacy)}, C7 free {left.IsFree(new(2, 6))}/{right.IsFree(new(2, 6))}");

		var boss = Fight.Start(content, content.Tableau("boss1"), fresh with { Bar = [.. fresh.Bar, content.Spells["entrave"]] });
		boss.Move(new(4, 5));
		var copy = boss.Clone();
		boss.Cast(0, new(4, 4));
		copy.Cast(3, new(4, 4));
		Console.WriteLine($"Entaille/Entrave E5 same key {BotMoves.Key(boss, legacy) == BotMoves.Key(copy, legacy)}, Entrave D3 legal {boss.CanCastAt(3, new(3, 2))}/{copy.CanCastAt(3, new(3, 2))}");
	}

	// Repeat SignificanceSim's cohort. The score is cumulative within a turn.
	static void InspectScores(GameContent content, bool legacy)
	{
		int casts = 0, hits = 0, different = 0, zero = 0, positive = 0, terminal = 0, peak = 0, extraPeak = 0;
		foreach (var focus in content.Archetypes.Keys)
		for (ulong seed = 1; seed <= 3; seed++)
			RunBot.Play(content, seed, focus, combat: (f, _) =>
			{
				long previous = 0;
				return FightBot.Play(f, legacy: legacy, onAction: events =>
				{
					if (events.Any(e => e is SpellCast))
					{
						casts++;
						var impacts = events.OfType<Hit>().Where(h => h.HeroTurn).ToList();
						if (impacts.Count != 0)
						{
							hits++;
							var score = f.TurnTotal - previous;
							if (impacts.Sum(h => h.Damage) != score) different++;
							if (score == 0) zero++;
						}
						if (f.Status != FightStatus.Playing && f.TurnTotal > 0)
						{
							terminal++;
							if (f.TierOfTurn(f.TurnTotal) == Tier.Peak) extraPeak++;
						}
					}
					previous = f.TurnTotal;
					foreach (var end in events.OfType<TurnEnded>().Where(t => t.Total > 0))
					{
						positive++;
						if (f.TierOfTurn(end.Total) == Tier.Peak) peak++;
					}
				});
			});
		Console.WriteLine($"Casts {casts}, with hits {hits}, different from score {different}, with hits but zero score {zero}");
		Console.WriteLine($"Positive TurnEnded {positive} ({peak} peaks), additional positive cast finishes {terminal} ({extraPeak} peaks)");
	}

	// Test legal alternatives on copies. Only the baseline advances the run.
	static void TryOpenings(GameContent content, bool legacy)
	{
		Console.WriteLine("spell hero focus seed step board target entryHP baseStatus baseTurns baseHP altStatus altTurns altHP");
		var jobs = from hero in content.Heroes from focus in content.Archetypes.Keys.Order(StringComparer.Ordinal)
			from seed in Enumerable.Range(1, 8) select (hero, focus, seed);
		foreach (var lines in jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Min(4, Environment.ProcessorCount))
			.Select(job =>
			{
				var (hero, focus, seed) = job;
				var lines = new List<string>();
				var step = 0;
				RunBot.Play(content, (ulong)seed, focus, hero: hero, combat: (fight, _) =>
				{
					step++;
					var entry = fight.Clone();
					var baseline = FightBot.Play(fight, maxTurns: 30, legacy: legacy);
					for (var slot = 0; slot < entry.Bar.Count; slot++)
					{
						var id = entry.Bar[slot].Id;
						if (id is not ("glas" or "rage")) continue;
						var targets = entry.CastTargets(slot).Where(c => id == "rage" || entry.UnitAt(c) is { IsObject: false });
						foreach (var target in targets)
						{
							var copy = entry.Clone();
							copy.Cast(slot, target);
							var alt = FightBot.Play(copy, maxTurns: 30, legacy: legacy);
							lines.Add($"{id} {hero.Id} {focus} {seed} {step} {entry.Tableau.Id} {target.X},{target.Y} {entry.Hp} " +
								$"{baseline.Status} {baseline.TurnsPlayed} {fight.Hp} {alt.Status} {alt.TurnsPlayed} {copy.Hp}");
						}
					}
					return baseline;
				});
				return lines;
			}))
			foreach (var line in lines)
				Console.WriteLine(line);
	}
}
