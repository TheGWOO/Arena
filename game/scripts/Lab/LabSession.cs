using System.Diagnostics;
using System.Text.Json;
using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Game.Lab;

/// <summary>One local session, one append-only file per run. No clock or disk access in Arena.Core.</summary>
internal sealed class LabSession(string root, bool tools, Action<string> warning) : IDisposable
{
	readonly Stopwatch clock = new();
	readonly List<Observation> rows = [];
	StreamWriter? writer;
	string id = "";
	bool assisted;
	int count, step;

	internal string Root => root;
	internal bool Tools => tools;
	internal bool Assisted => assisted;
	internal string Folder { get; } = Path.Combine(root, "sessions", $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}"[..22]);
	internal bool Recording => writer != null;

	internal void Begin(GameContent content, Run run, RunStart start, string title, bool modified, bool resumed = false)
	{
		assisted = modified;
		id = $"run-{++count:000}";
		step = 0;
		clock.Reset();
		WithStorage(() =>
		{
			Directory.CreateDirectory(Folder);
			writer = new StreamWriter(new FileStream(Path.Combine(Folder, id + ".jsonl"), FileMode.CreateNew,
				FileAccess.Write, FileShare.Read)) { AutoFlush = true };
			var row = Observe(run, "start", title) with
			{
				Hero = run.Hero.Name, Seed = run.Seed.ToString(), Version = RunTape.Version(content)
			};
			Append(run, row, start: start, resumed: resumed);
			Outcome(run);
		});
		clock.Start();
	}

	internal void Active(bool active)
	{
		if (active && Recording)
			clock.Start();
		else
			clock.Stop();
	}

	internal void Record(Run run, RunCommand command, string detail, long damage)
	{
		assisted |= command.Verb is Verb.Edit or Verb.Win;
		if (!Recording)
			return;
		step++;
		var action = JsonNamingPolicy.CamelCase.ConvertName(command.Verb.ToString());
		var target = command.Verb == Verb.Cast ? $"{(char)('A' + command.Target.X)}{command.Target.Y + 1}" : "";
		Append(run, Observe(run, action, detail) with { Damage = damage, Target = target }, command);
		Outcome(run);
	}

	void Outcome(Run run)
	{
		if (run.Status is RunStatus.Won or RunStatus.Lost)
		{
			Append(run, Observe(run, run.Victory ? "won" : "lost"));
			Report();
		}
	}

	internal void Mark(Run run, string note, string shot)
	{
		if (Recording)
			Append(run, Observe(run, "mark", note) with { Shot = shot });
	}

	internal void End(Run run, string reason)
	{
		if (!Recording)
			return;
		clock.Stop();
		if (reason != "abandon" || run.Status is not (RunStatus.Won or RunStatus.Lost))
			Append(run, Observe(run, reason));
		Dispose();
		Report();
	}

	internal void Report()
	{
		if (rows.Count == 0)
			return;
		WithStorage(() =>
		{
			var path = Path.Combine(Folder, "rapport.html");
			File.WriteAllText(path + ".tmp", SessionReport.Render(rows));
			File.Move(path + ".tmp", path, true);
		}, keepRecording: true);
	}

	Observation Observe(Run run, string action, string detail = "")
	{
		var f = run.Fight;
		var fighting = run.Status == RunStatus.Fighting;
		var offers = run.Status switch
		{
			RunStatus.Shop => run.Cards.Select(c => c == null ? "—" : $"{RunCommand.Card(c)} ({c.Price})")
				.Concat(new[] { run.Pack?.Name, run.Pact?.Name, run.Engraving?.Name }.OfType<string>()).ToArray(),
			RunStatus.Pack or RunStatus.Reward => run.Offers.Select(RunCommand.Card).ToArray(),
			RunStatus.Doors => run.Doors.Select(d => d.Id).ToArray(),
			_ => []
		};
		var doors = run.Status == RunStatus.Doors;
		return new(id, step, clock.ElapsedMilliseconds, action, run.FightIndex + 1, doors ? "Portes" : f.Tableau.Id, doors ? 1 : f.Turn,
			run.Status.ToString(), fighting ? f.Hp : run.Hp, fighting ? f.ActionPoints : run.Loadout.ActionPoints,
			run.Gold, run.Bar.Select(s => s.Name).ToArray(), run.Relics.Select(r => r.Name).ToArray(),
			offers, detail, Assisted: assisted, Mp: fighting ? f.MovementPoints : run.Loadout.MovementPoints);
	}

	void Append(Run run, Observation row, RunCommand? command = null, RunStart? start = null, bool resumed = false)
	{
		if (writer is null)
			return;
		WithStorage(() =>
		{
			var mode = start is null ? null : tools ? "tools" : "observe";
			writer.WriteLine(JsonSerializer.Serialize(new RunFrame(row, RunTape.Check(run), command, start, mode, resumed,
				start is null ? null : RunTape.Digest(start))));
			rows.Add(row);
		});
	}

	// Never keep appending to a broken stream. A failed recording must not break play.
	void WithStorage(Action save, bool keepRecording = false)
	{
		try { save(); }
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
		{
			if (!keepRecording)
				Dispose();
			warning(ex.Message);
		}
	}

	public void Dispose()
	{
		var file = writer;
		writer = null;
		if (file != null)
			WithStorage(file.Dispose);
	}
}
