using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Tests;
using Arena.Simulation;

if (args is ["pin" or "situations", ..])
	return Situations.Execute(args);

if (args is ["paired"])
{
	PairedRuns.Execute(Console.In, Console.Out);
	return 0;
}

// Keep the audit reproducible. The current variants use the revised search on the same starts.
if (args is ["probe" or "probe-current" or "swaps" or "swaps-current" or "offers"])
{
	if (args[0].StartsWith("probe"))
		Diagnostics.Run(legacy: args[0] == "probe");
	else if (args[0] == "offers")
		Offers.Measure();
	else
		Swaps.Run(legacy: args[0] == "swaps");
	return 0;
}
if (args is not [("cross" or "fresh" or "narrow" or "smoke"), _])
	throw new ArgumentException("Expected paired, probe[-current], swaps[-current], offers, or cross|fresh|narrow|smoke and a new .jsonl path.");

var source = new TrialSource(DirectorySource.FindRepositoryContent(), "last");
var nine = GameContent.Load(source);
if (!source.Found)
	throw new InvalidDataException(string.Join(", ", source.Missing));
var eight = GameContent.Load(new ShortStage(source));
foreach (var content in new[] { nine, eight })
{
	if (content.Problems.Count > 0)
		throw new InvalidDataException(string.Join(Environment.NewLine, content.Problems));
	if (content.Heroes.Count != 2 || content.Archetypes.Count != 9 || content.Run.Stages.Count != 3 ||
		content.Run.Stages.Any(s => s.Steps.Count(d => d.Count == 2) != 1 || s.Steps.Any(d => d.Count > 2)))
		throw new InvalidDataException("This study expects two heroes, nine focuses and three binary forks.");
}

var panel = args[0];
var width = panel == "narrow" ? 4 : 14;
var blocks = panel switch { "cross" => 8, "fresh" => 64, "narrow" => 16, _ => 1 };
var focuses = nine.Archetypes.Keys.Order(StringComparer.Ordinal).ToArray();
var jobs = from block in Enumerable.Range(1, blocks)
	let draw = SHA256.HashData(Encoding.ASCII.GetBytes($"arena-20261224-{block}"))
	let seed = panel == "cross" ? (ulong)block : BinaryPrimitives.ReadUInt64LittleEndian(draw)
	from h in Enumerable.Range(0, 2)
	from i in Enumerable.Range(0, focuses.Length)
	// Rotate the full set of routes within each hero. The ninth focus repeats one route.
	from route in panel == "cross" ? Enumerable.Range(0, 8) : new[] { (i + draw[8 + h]) % 8 }
	select (block, seed, hero: nine.Heroes[h].Id, focus: focuses[i], route);

using var writer = new StreamWriter(new FileStream(args[1], FileMode.CreateNew));
var completed = 0;
foreach (var line in jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Min(8, Environment.ProcessorCount))
	.Select(job =>
	{
		var (block, seed, hero, focus, route) = job;
		var doors = new[] { route >> 2, (route >> 1) & 1, route & 1 };
		Arm Play(GameContent content)
		{
			var fights = new List<Room>();
			var report = RunBot.Play(content, seed, focus, hero: content.Heroes.Single(h => h.Id == hero),
				stageDoors: doors, combat: (f, _) =>
				{
					var hp = f.Hp;
					var log = new List<FightEvent>();
					var result = FightBot.Play(f, maxTurns: 30, width: width, log: log, legacy: true);
					fights.Add(new Room(f.Tableau.Id, hp, result.Status.ToString(), result.TurnsPlayed,
						result.HpLost, result.BestTurn, f.StartEnemyHp, string.Join(" ", f.Bar.Select(s => s.Id)),
						string.Join(" ", log.OfType<SpellCast>().Select(s => s.Spell.Id))));
					return result;
				});
			if (report.Victory != (fights.Count == content.Run.Steps.Count && fights[^1].Status == "Won"))
				throw new InvalidDataException("Run result disagrees with final room.");
			return new Arm(report.Status.ToString(), fights);
		}
		var a = Play(nine);
		var b = Play(eight);
		if (!a.Rooms.Take(6).SequenceEqual(b.Rooms.Take(6)) ||
			a.Rooms.Skip(7).Zip(b.Rooms.Skip(6)).Any(p => p.First.Board != p.Second.Board))
			throw new InvalidDataException($"Unmatched pair {hero}/{focus}/{seed}/{route}.");
		return JsonSerializer.Serialize(new { panel, width, block, seed, hero, focus, route, nine = a, eight = b });
	}))
{
	writer.WriteLine(line);
	if (++completed % 144 == 0)
	{
		writer.Flush();
		Console.WriteLine($"{panel} {completed} pairs");
	}
}
if (completed != blocks * 18 * (panel == "cross" ? 8 : 1))
	throw new InvalidDataException("Incomplete panel.");
return 0;

record Arm(string Status, List<Room> Rooms);
record Room(string Board, int Hp, string Status, int Turns, int HpLost, long Best, long EnemyHp, string Bar, string Casts);

sealed class ShortStage(IContentSource original) : IContentSource
{
	public string? Read(string name)
	{
		var text = original.Read(name);
		if (name != "run.json")
			return text;
		var plan = JsonNode.Parse(text!)!;
		var steps = plan["stages"]![2]!["steps"]!.AsArray();
		if (steps[0]!["doors"]![0]!.ToString() != "s3a")
			throw new InvalidDataException("Expected the third-stage opener.");
		steps.RemoveAt(0);
		// Still draw the unused variation so the last door and boss keep their original roll.
		var change = plan["variations"]!.AsArray().Single(v => v!["boards"]![0]!.ToString() == "s3a")!;
		change["boards"]![0] = "s3n";
		change["alternatives"]![0]!["boards"]![0] = "s3n";
		return plan.ToJsonString();
	}
}
