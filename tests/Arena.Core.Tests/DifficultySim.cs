using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>Paired combat policies on the same offer seeds. See docs/design/difficulty.md.</summary>
public class DifficultySim(ITestOutputHelper output)
{
	enum Policy { Hit, Cover, Plan, Setup }
	sealed record Trial(string Hero, string Focus, ulong Seed, Policy Policy);
	sealed record Row(Trial Trial, int Step, string Board, FightBot.Result Result, string? Opening = null, bool Engraved = false);

	[SimFact]
	public void Compare_combat_policies()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());
		var seeds = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_SEEDS"), out var n) ? n : 6;
		var bosses = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_BOSSES"), out var b) ? b : 0;
		Assert.True(seeds > 0 && bosses >= 0);
		var open = Unlocks.Archetypes(content, bosses);
		var snapshots = Environment.GetEnvironmentVariable("ARENA_SIM_SNAPSHOTS") == "1";
		var openings = Environment.GetEnvironmentVariable("ARENA_SIM_OPENINGS");
		var engraveAt = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_ENGRAVE_AT"), out var shop) ? shop : 0;
		Assert.InRange(engraveAt, 0, content.Run.Stages.Sum(s => s.Steps.Count) - 1);
		int? alternate = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_ALTERNATE_AT"), out var stepNumber) ? stepNumber : null;
		if (alternate is { } number)
		{
			var steps = content.Run.Stages.SelectMany(stage => stage.Steps).ToArray();
			Assert.InRange(number, 1, steps.Length);
			Assert.True(steps[number - 1].Count > 1, "The selected step must have alternative doors.");
		}
		var trials = from hero in Unlocks.Heroes(content, bosses)
			from focus in open.Order(StringComparer.Ordinal)
			from seed in Enumerable.Range(1, seeds)
			from policy in new[] { Policy.Hit, Policy.Cover, Policy.Plan }
			where !snapshots || policy == Policy.Plan
			select new Trial(hero.Id, focus, (ulong)seed, policy);

		List<Row> Play(Trial trial)
		{
			var rows = new List<Row>();
			var step = 0;
			void Visit(Run run, string source, IReadOnlyList<Offer> offers)
			{
				if (source != "shop" || step != engraveAt || !run.CanEngrave)
					return;
				// Pay the usual rest first. The ordinary shop policy still handles cards and packs.
				if (run.Hp < run.MaxHp / 2 && run.CanRest)
					run.Rest();
				if (!run.CanEngrave)
					return;
				run.Engrave();
				rows[^1] = rows[^1] with { Engraved = true };
			}

			FightBot.Result Combat(Fight f, List<FightEvent>? log)
			{
				step++;
				// Only Plan carries its result into the next fight. Compare the others on identical starts.
				if (snapshots)
				{
					foreach (var policy in new[] { Policy.Hit, Policy.Cover, Policy.Setup })
					{
						var copy = f.Clone();
						rows.Add(new Row(trial with { Policy = policy }, step, f.Tableau.Id, PlayGreedy(copy, policy)));
					}
				}
				if (openings is { Length: > 0 } && trial.Policy == Policy.Plan)
					log = [];
				var result = trial.Policy == Policy.Plan
					? FightBot.Play(f, log: log)
					: PlayGreedy(f, trial.Policy);
				rows.Add(new Row(trial, step, f.Tableau.Id, result, log is null ? null : Opening(log)));
				return result;
			}
			var hero = content.Heroes.Single(h => h.Id == trial.Hero);
			var run = RunBot.Play(content, trial.Seed, trial.Focus, hero: hero, open: open, combat: Combat,
				alternateAt: alternate, seen: engraveAt > 0 ? Visit : null);
			Assert.Equal(run.Victory, step == content.Run.Stages.Sum(s => s.Steps.Count) && Won(rows[^1]));
			return rows;
		}

		// Keep the report deterministic even if long-running trials complete in a different order.
		var all = trials.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Min(4, Environment.ProcessorCount))
			.Select(Play).SelectMany(rows => rows).ToList();
		output.WriteLine($"bosses beaten {bosses}, seeds 1–{seeds}, focuses {string.Join(" ", open.Order(StringComparer.Ordinal))}");
		if (snapshots)
			output.WriteLine("Individual fights copied from Plan. Only Plan plays a continuous run.");
		if (alternate is not null)
			output.WriteLine($"Alternate door at step {alternate}");
		if (engraveAt > 0)
			foreach (var group in all.Where(r => r.Step == engraveAt).GroupBy(r => r.Trial.Policy))
				output.WriteLine($"{group.Key} bought an engraving at shop {engraveAt}: {group.Count(r => r.Engraved)}");
		output.WriteLine("hero policy step entered cleared lost stalled total_turns");
		foreach (var group in all.GroupBy(r => (r.Trial.Hero, r.Trial.Policy, r.Step)).OrderBy(g => g.Key))
		{
			var (hero, policy, step) = group.Key;
			var lost = group.Count(r => r.Result.Status == FightStatus.Lost);
			var stalled = group.Count(r => r.Result.Status == FightStatus.Playing);
			output.WriteLine($"{hero} {policy} {step} {group.Count()} {group.Count(Won)} {lost} {stalled} {group.Sum(Turns)}");
		}
		if (Environment.GetEnvironmentVariable("ARENA_SIM_CSV") is { Length: > 0 } path)
			File.WriteAllLines(path, all.Select(r => $"{r.Trial.Hero},{r.Trial.Focus},{r.Trial.Seed},{r.Trial.Policy},{r.Step},{r.Board},{r.Result.Status},{Turns(r)},{r.Result.HpLost}")
				.Prepend("hero,focus,seed,policy,step,board,status,turns,hp_lost"));
		if (openings is { Length: > 0 })
			File.WriteAllLines(openings, all.Where(r => r.Opening is not null)
				.Select(r => $"{r.Trial.Hero},{r.Trial.Focus},{r.Trial.Seed},{r.Step},{r.Board},{r.Opening}")
				.Prepend("hero,focus,seed,step,board,spells,crossings,ricochets,explosions"));
	}

	static string Opening(List<FightEvent> log)
	{
		var events = log.TakeWhile(e => e is not TurnEnded).ToList();
		var spells = string.Join(" ", events.OfType<SpellCast>().Select(c => c.Spell.Id));
		return $"{spells},{events.Count(e => e is HeroMoved { Crossing: true })}," +
			$"{events.Count(e => e is Ricochet { Missed: false })},{events.Count(e => e is Exploded)}";
	}

	static bool Won(Row row) => row.Result.Status == FightStatus.Won;
	static int Turns(Row row) => row.Result.Status == FightStatus.Playing ? row.Result.Turns - 1 : row.Result.Turns;

	// Only Cover prices retaliation before committing. Setup also tries a mark or turn before the hit.
	static FightBot.Result PlayGreedy(Fight f, Policy policy)
	{
		var hp = f.Hp;
		var cover = policy == Policy.Cover;
		while (f.Status == FightStatus.Playing && f.Turn <= 15)
		{
			for (var i = 0; i < 24 && f.Status == FightStatus.Playing; i++)
			{
				var before = Value(f);
				var casts = BotMoves.Casts(f).ToList();
				var best = casts.MaxBy(c => Score(c.After, before, cover));
				if (best is null)
					break;
				var value = Score(best.After, before, cover);
				if (policy == Policy.Setup && value < long.MaxValue)
				{
					foreach (var first in casts.Where(c => c.Move is null && f.Bar[c.Slot].Id is "flair" or "feinte"))
					{
						if (first.After.Status != FightStatus.Playing)
							continue;
						var next = BotMoves.Casts(first.After).Select(c => Score(c.After, before, false)).DefaultIfEmpty().Max();
						if (next > value)
							(best, value) = (first, next);
					}
				}
				if (value <= 0)
					break;
				if (best.Move is { } move)
					f.Move(move);
				f.Cast(best.Slot, best.Target);
			}
			if (f.Status != FightStatus.Playing)
				break;
			var retreat = f.ReachableCells().Keys.Prepend(f.Hero).MinBy(f.Danger);
			if (retreat != f.Hero)
				f.Move(retreat);
			f.EndTurn();
		}
		return new FightBot.Result(f.Status, f.Turn, hp - f.Hp, f.BestTurn);
	}

	static long Value(Fight f) => f.Enemies.Sum(u => u.Hp + 12) - 2L * f.Hp;

	static long Score(Fight after, long before, bool cover) => after.Status switch
	{
		FightStatus.Won => long.MaxValue,
		FightStatus.Lost => long.MinValue,
		_ => before - Value(after) - (cover ? after.Danger(after.Hero) : 0),
	};
}
