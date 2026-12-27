using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.Lab;

namespace Arena.Core.Tests;

public sealed class RunTapeTests : IDisposable
{
	readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("arena-lab-");
	readonly IContentSource source = DirectorySource.FindRepositoryContent();

	public void Dispose() => folder.Delete(recursive: true);

	static RunStart Start(Run run) => new("reference", null, run.Hero.Id, run.Seed, 0, 0, [], 0, false, []);

	static Run Open() => Run.Start(TestRuns.Shipped, 71, open: Unlocks.Archetypes(TestRuns.Shipped, 0));

	[Fact]
	public void The_end_card_can_restart_a_prepared_comparison_from_the_matching_menu_entry()
	{
		var samples = GameContent.ReadTrials(source, []);
		var start = new RunStart("last", null, "rodeur", 1, 0, 0, [], 0, false, []);
		var last = Assert.Single(samples, s => s.Id == "last");
		Assert.Same(last, start.MenuStart(samples));
		Assert.Same(last, (start with { Sample = "last" }).MenuStart(samples));
		Assert.Null(start.Sample);
		Assert.Equal("convoy", (start with { Catalogue = "convoy" }).MenuStart(samples)?.Id);
		Assert.Null((start with { Catalogue = "reference" }).MenuStart(samples));
		Assert.Null((start with { Sample = "draft" }).MenuStart(samples));
	}

	[Fact]
	public void Fork_an_open_recording_in_a_paid_pack_then_replay_the_branch_alone()
	{
		using var session = new LabSession(folder.FullName, true, Assert.Fail);
		var run = Open();
		session.Begin(TestRuns.Shipped, run, Start(run), "test", false);
		void Play(RunCommand command)
		{
			var description = command.Describe(run);
			command.Apply(run);
			session.Record(run, command, description, 0);
		}
		Play(new(Verb.Edit, Edit: new("gold", Index: 42)));
		Play(new(Verb.Win));
		Play(new(Verb.Skip));
		Play(new(Verb.Reserve, 0));
		Play(new(Verb.OpenPack));
		var paid = run.Gold;
		session.Mark(run, "<repère>", "");
		var file = Path.Combine(session.Folder, "run-001.jsonl");
		var offers = run.Offers.Select(o => o.Id).ToArray();
		Play(new(Verb.Skip));
		Assert.Equal(RunStatus.Shop, run.Status);

		// Read even before the writer closes and without rolling back the live run.
		var point = RunTape.Restore(source, RunTape.Read(file), 5);
		Assert.Equal(RunStatus.Pack, point.Run.Status);
		Assert.Equal(paid, point.Run.Gold);
		Assert.Equal(offers, point.Run.Offers.Select(o => o.Id));
		Assert.Equal(run.Reserved!.Id, point.Run.Reserved!.Id);
		Assert.Equal(RunStatus.Shop, run.Status);
		session.End(run, "fork");
		run = point.Run;
		session.Begin(point.Content, run, point.Start, point.Source, true);
		Play(new(Verb.Choose, 0));
		Play(new(Verb.Leave));
		session.End(run, "quit");
		var fork = RunTape.Restore(source, RunTape.Read(Path.Combine(session.Folder, "run-002.jsonl")));
		Assert.Equal(paid, fork.Run.Gold);
		Assert.Contains(offers[0], fork.Run.Bar.Select(s => s.Id).Concat(fork.Run.Relics.Select(r => r.Id)));
		Assert.Equal(run.Doors.Select(d => d.Id), fork.Run.Doors.Select(d => d.Id));
		Assert.Equal(RunStatus.Doors, fork.Run.Status);
		foreach (var copy in new[] { run, fork.Run })
		{
			copy.ChooseDoor(1);
			copy.Win();
		}
		Assert.NotEmpty(run.Offers);
		Assert.Equal(run.Offers.Select(o => o.Id), fork.Run.Offers.Select(o => o.Id));
		Assert.Contains("&lt;rep", File.ReadAllText(Path.Combine(session.Folder, "rapport.html")));
	}

	[Fact]
	public void Reject_a_different_build_a_missing_step_and_a_changed_command_even_when_valid()
	{
		using var session = new LabSession(folder.FullName, true, Assert.Fail);
		var run = Open();
		session.Begin(TestRuns.Shipped, run, Start(run), "test", false);
		var move = new RunCommand(Verb.Move, Target: run.Fight.ReachableCells().Keys.First());
		var other = move with { Target = run.Fight.ReachableCells().Keys.Last() };
		Assert.NotEqual(move, other);
		move.Apply(run);
		session.Record(run, move, "", 0);
		session.End(run, "quit");
		var frames = RunTape.Read(Path.Combine(session.Folder, "run-001.jsonl")).ToArray();
		var header = frames[0];
		Assert.Throws<InvalidDataException>(() => RunTape.Restore(source, frames, 2));
		Assert.Throws<InvalidDataException>(() => RunTape.Restore(source, [header with { View = header.View with { Version = "old" } }]));
		Assert.Throws<InvalidDataException>(() => RunTape.Restore(source, [header, frames[1] with { Command = other }]));
		Assert.Equal(move.Target, RunTape.Restore(source, frames).Run.Fight.Hero);
	}

	[Fact]
	public void A_portable_situation_checks_every_action_without_leaking_feedback_or_loosening_resume()
	{
		using var session = new LabSession(folder.FullName, false, Assert.Fail);
		var run = Open();
		session.Begin(TestRuns.Shipped, run, Start(run), "private-title", false);
		var move = new RunCommand(Verb.Move, Target: run.Fight.ReachableCells().Keys.First());
		move.Apply(run);
		session.Record(run, move, "", 0);
		session.Mark(run, "private-note", "private.png");
		var undo = new RunCommand(Verb.Undo);
		undo.Apply(run);
		session.Record(run, undo, "", 0);
		session.End(run, "quit");
		var frames = RunTape.Read(Path.Combine(session.Folder, "run-001.jsonl")).ToArray();
		Assert.Equal("observe", frames[0].Mode);
		var changed = frames[0] with { Start = frames[0].Start! with { Bosses = 3 } };
		Assert.Throws<InvalidDataException>(() => RunTape.Restore(source, [changed]));
		Assert.Throws<InvalidDataException>(() => Situation.Pin(source, [changed], 0));
		frames[0] = frames[0] with { View = frames[0].View with { Version = "2-other-0123456789ABCDEF" } };
		Assert.Throws<InvalidDataException>(() => RunTape.Restore(source, frames));
		var path = Path.Combine(folder.FullName, "move.json");
		var item = Situation.Pin(source, frames, 2);
		item.Save(path);
		Assert.Throws<IOException>(() => item.Save(path));
		Assert.DoesNotContain("private", File.ReadAllText(path));
		var saved = Situation.Read(path);
		var point = saved.Replay(source, "move");
		Assert.Equal(RunTape.Check(run), RunTape.Check(point.Run));
		Assert.Equal([move, undo], point.Start.Prefix);
		var edited = item with { Trail = item.Trail with { Start = item.Trail.Start with { Bosses = 3 } } };
		Assert.Throws<InvalidDataException>(() => edited.Replay(source, "move"));
		// The undo would hide drift if we only compared the final board.
		saved.Trail.Moves[0] = saved.Trail.Moves[0] with { Check = saved.Landing };
		Assert.Contains("1 (Move)", Assert.Throws<InvalidDataException>(() => saved.Replay(source, "move")).Message);
		Assert.Throws<InvalidDataException>(() => (item with { Landing = "wrong" }).Replay(source, "move"));
	}

	[Fact]
	public void Reject_a_fork_with_a_different_undo_path_to_the_same_cell()
	{
		var run = Open();
		using var session = new LabSession(folder.FullName, true, Assert.Fail);
		var first = new RunCommand(Verb.Move, Target: new(2, 6));
		var second = new RunCommand(Verb.Move, Target: new(2, 5));
		first.Apply(run);
		second.Apply(run);
		session.Begin(TestRuns.Shipped, run, Start(run) with { Prefix = [first, second] }, "branch", true, resumed: true);
		var frames = RunTape.Read(Path.Combine(session.Folder, "run-001.jsonl")).ToArray();
		var point = RunTape.Restore(source, frames);
		point.Run.Fight.Undo();
		Assert.Equal(first.Target, point.Run.Fight.Hero);
		var other = Open();
		var replacement = first with { Target = new(3, 5) };
		replacement.Apply(other);
		second.Apply(other);
		Assert.Equal(RunTape.Check(run), RunTape.Check(other));
		frames[0].Start!.Prefix[0] = replacement;
		Assert.Throws<InvalidDataException>(() => RunTape.Restore(source, frames));
	}

	[Fact]
	public void A_valid_marker_before_a_torn_write_is_still_available()
	{
		using var session = new LabSession(folder.FullName, true, Assert.Fail);
		var run = Open();
		session.Begin(TestRuns.Shipped, run, Start(run), "fork", true, resumed: true);
		session.Mark(run, "test", "");
		session.Dispose();
		var path = Path.Combine(session.Folder, "run-001.jsonl");
		File.AppendAllText(path, "{");
		Assert.True(RunTape.Read(path).First().Resumed);
		Assert.Throws<System.Text.Json.JsonException>(() => RunTape.Restore(source, RunTape.Read(path)));
		var item = Situation.Pin(source, RunTape.Read(path), 0);
		Assert.Empty(item.Trail.Moves);
		Assert.Equal(RunTape.Check(run), RunTape.Check(item.Replay(source, "opening").Run));
	}

	[Fact]
	public void A_marker_during_the_last_animation_resolves_the_result_once()
	{
		using var session = new LabSession(folder.FullName, true, Assert.Fail);
		var run = Open();
		session.Begin(TestRuns.Shipped, run, Start(run), "test", false);
		var pass = new RunCommand(Verb.EndTurn);
		for (var n = 0; n < 20 && run.Fight.Status == FightStatus.Playing; n++)
		{
			pass.Apply(run);
			session.Record(run, pass, "", 0);
		}
		Assert.Equal(FightStatus.Lost, run.Fight.Status);
		var path = Path.Combine(session.Folder, "run-001.jsonl");
		var before = RunTape.Restore(source, RunTape.Read(path));
		Assert.Equal(RunStatus.Lost, before.Run.Status);
		var pin = Situation.Pin(source, RunTape.Read(path), before.Start.Prefix.Length - 1);
		Assert.NotEqual(pin.Trail.Moves[^1].Check, RunTape.Check(before.Run));
		Assert.Equal(before.Start.Prefix, pin.Replay(source, "death").Start.Prefix);
		run.FinishFight();
		session.Record(run, new(Verb.Finish), "", 0);
		var after = RunTape.Restore(source, RunTape.Read(path));
		Assert.Equal(before.Start.Prefix, after.Start.Prefix);
	}

	[Fact]
	public void A_storage_error_leaves_live_play_available()
	{
		var path = Path.Combine(folder.FullName, "file");
		File.WriteAllText(path, "existing");
		var warnings = new List<string>();
		using var session = new LabSession(path, false, warnings.Add);
		var run = Open();
		session.Begin(TestRuns.Shipped, run, Start(run), "test", false);
		Assert.Single(warnings);
		Assert.False(session.Recording);
		Assert.Equal("existing", File.ReadAllText(path));
		Assert.Equal(RunStatus.Fighting, run.Status);
	}
}
