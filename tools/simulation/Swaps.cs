using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Tests;

namespace Arena.Simulation;

// Evaluate the last free spell before shopping. Can the better line be played without the exchange?
static class Swaps
{
	record Line(FightBot.Result Result, List<string> Script, bool Used);

	public static void Run(bool legacy)
	{
		var source = new TrialSource(DirectorySource.FindRepositoryContent(), "last");
		var content = GameContent.Load(source);
		if (!source.Found || content.Problems.Count != 0)
			throw new InvalidDataException("Missing or invalid catalogue.");
		Console.WriteLine("hero focus seed alternate board width old new keep turns used take turns used transfer");
		var jobs = from hero in content.Heroes from focus in content.Archetypes.Keys.Order(StringComparer.Ordinal)
			from seed in Enumerable.Range(1, 8) select (hero, focus, seed);
		foreach (var set in jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Min(4, Environment.ProcessorCount))
			.Select(x => Compare(content, x.hero, x.focus, x.seed, legacy)))
			foreach (var row in set)
				Console.WriteLine(row);
	}

	static List<string> Compare(GameContent content, HeroDef hero, string focus, int seed, bool legacy)
	{
		var rows = new List<string>();
		Loadout? before = null;
		RunBot.Play(content, (ulong)seed, focus, hero: hero, combat: (f, _) => FightBot.Play(f, maxTurns: 30, legacy: legacy),
			seen: (r, source, _) =>
			{
				if (r.FightIndex != 6 || r.Bar.Count != 6) return;
				if (source == "loot") before = r.Loadout;
				if (source != "shop" || before is not { } old) return;
				before = null;
				var after = r.Loadout;
				var slot = Enumerable.Range(0, 6).Where(i => old.Bar[i].Id != after.Bar[i].Id).SingleOrDefault(-1);
				if (slot == -1) return;
				foreach (var alternate in new[] { 0, 1 })
				foreach (var width in new[] { 14, 28 })
				{
					var board = r.NextDoors[(seed + 7 + alternate) % 2];
					Line Play(Loadout kit)
					{
						var log = new List<FightEvent>();
						var script = new List<string>();
						var result = FightBot.Play(Fight.Start(content, board, kit, r.Scale), maxTurns: 30,
							width: width, log: log, script: script, legacy: legacy);
						return new Line(result, script, log.OfType<SpellCast>().Any(c => c.Slot == slot));
					}
					var keep = Play(old);
					var take = Play(after);
					var transfer = "-";
					if (Better(take, keep) && !take.Used)
					{
						Replay(Fight.Start(content, board, old, r.Scale), take.Script, take.Result);
						transfer = "to-old";
					}
					if (Better(keep, take) && !keep.Used)
					{
						Replay(Fight.Start(content, board, after, r.Scale), keep.Script, keep.Result);
						transfer = "to-new";
					}
					static string Describe(Line line) => $"{line.Result.Status} {line.Result.TurnsPlayed} {line.Used}";
					rows.Add($"{hero.Id} {focus} {seed} {alternate} {board.Id} {width} {old.Bar[slot].Id} {after.Bar[slot].Id} " +
						$"{Describe(keep)} {Describe(take)} {transfer}");
				}
			});
		return rows;
	}

	static bool Better(Line x, Line y) => x.Result.Status == FightStatus.Won &&
		(y.Result.Status == FightStatus.Lost || y.Result.Status == FightStatus.Won && x.Result.TurnsPlayed < y.Result.TurnsPlayed);

	internal static void Replay(Fight fight, List<string> script, FightBot.Result expected)
	{
		var hp = fight.Hp;
		int? slot = null;
		foreach (var action in script.SelectMany(s => s.Split(';')))
		{
			if (action == "idle") continue;
			if (action == "keyname:Space") fight.EndTurn();
			else if (action.StartsWith("key:")) slot = int.Parse(action[4..]) - 1;
			else if (action.StartsWith("cell:"))
			{
				var xy = action[5..].Split(',');
				var cell = new Cell(int.Parse(xy[0]), int.Parse(xy[1]));
				if (slot is int cast) fight.Cast(cast, cell);
				else fight.Move(cell);
				slot = null;
			}
			else throw new InvalidDataException(action);
		}
		if (slot != null || new FightBot.Result(fight.Status, fight.Turn, hp - fight.Hp, fight.BestTurn) != expected)
			throw new InvalidDataException("The same script produced a different result.");
	}
}
