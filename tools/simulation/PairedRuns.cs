using System.Text.Json;
using System.Text.Json.Serialization;
using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Tests;
using Arena.Game.Lab;

namespace Arena.Simulation;

// study.py assigns every case before play. All visits under a seed belong to one sampling block.
static class PairedRuns
{
	record Policy(string Setup, RunBot.Buyer Buyer, bool Legacy, int Width, int Depth, double HpWeight, bool ReverseTies);
	record Scenario(ulong Seed, string Hero, string Focus, int? Route);
	record Batch(string Id, int Limit, Policy A, Policy B, Scenario[] Cases);
	static readonly JsonSerializerOptions Json = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
		Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
		UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
		RespectRequiredConstructorParameters = true,
		RespectNullableAnnotations = true,
	};

	public static void Execute(TextReader input, TextWriter output)
	{
		var batch = JsonSerializer.Deserialize<Batch>(input.ReadToEnd(), Json) ?? throw new InvalidDataException();
		if (batch.Limit < 1 || batch.Cases.Length == 0)
			throw new InvalidDataException("Expected a positive turn limit and nonempty panel.");
		var a = Load(batch.A.Setup);
		var b = batch.B.Setup == batch.A.Setup ? a : Load(batch.B.Setup);
		foreach (var line in batch.Cases.AsParallel().AsOrdered()
			.WithDegreeOfParallelism(Math.Min(6, Environment.ProcessorCount))
			.Select(c => Compare(batch, c, a, b)))
			output.WriteLine(line);
	}

	sealed record Trace(Fight Entry, List<string> Script, FightBot.Result Result, string FinalKey);

	static string Compare(Batch batch, Scenario sample, GameContent first, GameContent second)
	{
		var left = new List<Trace>();
		var right = new List<Trace>();
		var a = Play(first, batch.A, sample, batch.Limit, left);
		var b = Play(second, batch.B, sample, batch.Limit, right);
		var replays = new List<int>();
		// Transfer both scripts, including failures, only on the same board, rules and complete starting kit.
		if (first == second)
		{
			for (var i = 0; i < Math.Min(left.Count, right.Count); i++)
			{
				var x = left[i];
				var y = right[i];
				if (!SameEntry(x.Entry, y.Entry) || x.Script.SequenceEqual(y.Script))
					continue;
				Check(y.Entry.Clone(), x);
				Check(x.Entry.Clone(), y);
				replays.Add(i + 1);
			}
		}
		return JsonSerializer.Serialize(new
		{
			batch.Id, sample.Seed, sample.Hero, sample.Focus, sample.Route, A = a, B = b, replays,
		}, Json);
	}

	static bool SameEntry(Fight x, Fight y) => x.Tableau == y.Tableau && x.Scale == y.Scale &&
		x.Loadout.Hero == y.Loadout.Hero && x.Loadout.MaxHpLost == y.Loadout.MaxHpLost &&
		x.Loadout.Bar.SequenceEqual(y.Loadout.Bar) && x.Loadout.Relics.SequenceEqual(y.Loadout.Relics) &&
		BotMoves.Key(x) == BotMoves.Key(y);

	static void Check(Fight entry, Trace trace)
	{
		Swaps.Replay(entry, trace.Script, trace.Result);
		if (BotMoves.Key(entry) != trace.FinalKey)
			throw new InvalidDataException("A script changed combat state on replay.");
	}

	static GameContent Load(string setup)
	{
		var files = DirectorySource.FindRepositoryContent();
		var trial = new TrialSource(files, "last");
		var content = setup switch
		{
			"classic" => GameContent.Load(files),
			"last" => GameContent.Load(trial),
			"short" => GameContent.Load(new ShortStage(trial)),
			_ => throw new ArgumentException($"Unknown setup {setup}"),
		};
		if (content.Problems.Count != 0 || setup != "classic" && !trial.Found)
			throw new InvalidDataException("Missing or invalid catalogue.");
		return content;
	}

	static object Play(GameContent content, Policy policy, Scenario sample, int limit, List<Trace> traces)
	{
		var hero = content.Heroes.Single(h => h.Id == sample.Hero);
		if (!content.Archetypes.ContainsKey(sample.Focus) || sample.Route is < 0 or > 7)
			throw new InvalidDataException("Unknown focus or route.");
		var rooms = new List<object>();
		var offers = new List<object>();
		var taken = new List<object>();
		var result = RunBot.Play(content, sample.Seed, sample.Focus, hero: hero, buyer: policy.Buyer,
			stageDoors: sample.Route is { } r ? [r >> 2, (r >> 1) & 1, r & 1] : null,
			adaptiveDoors: sample.Route is null,
			taken: o => taken.Add(new { Step = rooms.Count, o.Id, o.Price, o.Upgrade }),
			seen: (run, source, items) => offers.Add(new
			{
				Step = rooms.Count, source, run.Gold, run.Hp,
				Items = items.Select(o => new { o.Id, o.Price, o.Upgrade }).ToList(),
			}),
			combat: (fight, _) =>
			{
				var entry = fight.Clone();
				var script = new List<string>();
				var events = new List<FightEvent>();
				var outcome = FightBot.Play(fight, maxTurns: limit, script: script, log: events,
					width: policy.Width, depth: policy.Depth, hpWeight: policy.HpWeight,
					reverseTies: policy.ReverseTies, legacy: policy.Legacy);
				// Verify the actual moves (including crossing landing cells). Keep the commands for counterexamples.
				var trace = new Trace(entry, script, outcome, BotMoves.Key(fight));
				traces.Add(trace);
				Check(entry.Clone(), trace);
				rooms.Add(new
				{
					Board = fight.Tableau.Id, entry.Hp, EnemyHp = entry.StartEnemyHp,
					Encounter = RunTape.Digest(new
					{
						entry.Tableau, entry.Scale, units = entry.Units.Select(u => new { u.Def, u.Cell, u.Hp, u.Facing })
					}),
					Bar = entry.Bar.Select(s => s.Id), Relics = entry.Loadout.Relics.Select(s => s.Id),
					Casts = events.OfType<SpellCast>().Select(c => new
					{
						c.Spell.Id, Target = $"{(char)('A' + c.Target.X)}{c.Target.Y + 1}",
					}),
					Script = string.Join(';', script), outcome.Status, Turns = outcome.TurnsPlayed,
					outcome.HpLost, outcome.BestTurn,
				});
				return outcome;
			});
		return new { result.Status, result.Picks, rooms, offers, taken };
	}
}
