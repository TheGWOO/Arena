using System.Security.Cryptography;
using System.Text.Json;
using Arena.Core;
using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Game.Lab;

/// <summary>A fork carries its own prefix. Deleting the parent never breaks the new recording.</summary>
internal sealed record RunStart(string Catalogue, string? Sample, string Hero, ulong Seed, int RoomIndex, int Door,
	string[] Kit, int Bosses, bool DepotKnown, RunCommand[] Prefix);

internal sealed record RunFrame(Observation View, string Check, RunCommand? Command = null, RunStart? Start = null);
internal sealed record ResumePoint(GameContent Content, Run Run, RunStart Start, string Source);

internal static class RunTape
{
	static string Digest<T>(T value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)))[..16];

	// A build includes its actual catalogue. JSON-only iterations also invalidate older recordings.
	public static string Version(GameContent content)
	{
		var build = Digest(new
		{
			core = typeof(Run).Module.ModuleVersionId, game = typeof(RunTape).Module.ModuleVersionId, content
		});
		return $"1-{CoreInfo.Version}-{build}";
	}

	// Catch drift at the first differing action, including a different target with identical damage.
	public static string Check(Run run)
	{
		var f = run.Fight;
		return Digest(new
		{
			run.Status, run.FightIndex, run.Gold, run.Hp, run.Seed, run.BestTurn, run.DepotKnown, run.DepotSelected,
			run.CrateMask, run.Invincible, run.Bar, relics = run.Relics.Select(r => new { r.Id, growth = run.StacksOf(r) }),
			run.Reserved, run.Cards, run.Offers, run.Engraving, run.Pack, run.Pact, doors = run.Doors.Select(d => d.Id),
			f.Tableau.Id, f.Hero, f.Turn, f.TurnTotal, f.TurnMult, health = f.Hp, f.ActionPoints, f.MovementPoints,
			f.Rocks, f.Crates, f.Holes, f.Cracks, f.Runes, f.Delayed, f.Stacks,
			units = f.Units.Select(u => new { u.Id, kind = u.Def.Id, u.Cell, u.Hp, u.Facing, u.Prey, u.Slowed, u.Fuse })
		});
	}

	public static IEnumerable<RunFrame> Read(string path)
	{
		var file = new FileInfo(path);
		if (file.Extension != ".jsonl" || file.Length is 0 or > 64 * 1024 * 1024)
			throw new InvalidDataException("Invalid run file.");
		// The current run stays open for writing while browsing its history on Windows.
		using var reader = new StreamReader(file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
		while (reader.ReadLine() is { } line)
			yield return JsonSerializer.Deserialize<RunFrame>(line) ?? throw new InvalidDataException("Empty frame.");
	}

	public static ResumePoint Restore(IContentSource source, IEnumerable<RunFrame> frames, int? step = null,
		Action<Run, string>? beforeSettlement = null)
	{
		using var cursor = frames.GetEnumerator();
		if (!cursor.MoveNext() || cursor.Current is not { Start: { } start, Command: null, View: { Step: 0, Action: "start" } first }
			|| start.Catalogue != "reference" && !TrialSource.IsKnown(start.Catalogue))
			throw new InvalidDataException("Missing run start.");
		var errors = new List<ContentError>();
		var content = GameContent.LoadTrial(source, start.Catalogue, errors);
		if (errors.Count != 0 || first.Version != Version(content))
			throw new InvalidDataException("Version ou contenu différent.");
		if (start.RoomIndex < 0 || start.RoomIndex >= content.Run.Steps.Count || start.Bosses < 0
			|| start.Kit is null || start.Prefix is null || start.Prefix.Length > 100_000
			|| content.Heroes.FirstOrDefault(h => h.Id == start.Hero) is not { } hero)
			throw new InvalidDataException("Invalid opening.");
		var run = Run.Start(content, start.Seed, start.RoomIndex, hero, Unlocks.Archetypes(content, start.Bosses), start.Door);
		run.DepotKnown = start.DepotKnown;
		foreach (var item in start.Kit)
			if (!run.Grant(item))
				throw new InvalidDataException("Invalid starting kit.");
		var prefix = new List<RunCommand>();
		void Replay(RunCommand command)
		{
			if (command.Verb == Verb.Finish)
				beforeSettlement?.Invoke(run, start.Catalogue);
			command.Apply(run);
			prefix.Add(command);
		}
		foreach (var command in start.Prefix)
			Replay(command);
		var at = 0;
		do
		{
			var frame = cursor.Current;
			if (frame.Command is { } command)
			{
				Replay(command);
				at++;
			}
			if (frame.View == null || frame.View.RunId != first.RunId || frame.View.Step != at || frame.Check != Check(run))
				throw new InvalidDataException($"Divergence à l’action {at}.");
			if (at == step)
				break;
		} while (cursor.MoveNext());
		if (step.HasValue && step != at)
			throw new InvalidDataException("Unknown step.");

		// During the last animation the core has resolved the kill. Settle it exactly once.
		if (run.Status == RunStatus.Fighting && run.Fight.Status != FightStatus.Playing)
			Replay(new(Verb.Finish));
		return new(content, run, start with { Prefix = [.. prefix] }, $"{first.RunId} · {at}");
	}
}
