using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>Separate bot measurement limits from the outcomes of real fights.</summary>
public class TableauTests(ITestOutputHelper output)
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	[SimFact]
	public void Each_tableau_cleanly_with_the_start_kit()
	{
		var results = Shipped.Tableaux.AsParallel().AsOrdered()
			.Select(t => (t.Id, CleanBot.Solve(Fight.Start(Shipped, t), maxTurns: 6, beam: 12, width: 24, depth: 4)));
		foreach (var (id, result) in results)
			output.WriteLine($"{id}: clean {result.Clean} in {result.Turns} turns | {string.Join(";", result.Script)}");
	}

	[SimFact]
	public void Each_tableau_with_the_start_kit_comes_to_an_end()
	{
		var results = Shipped.Tableaux.AsParallel().AsOrdered().Select(t =>
		{
			var script = new List<string>();
			return (t.Id, Result: FightBot.Play(Fight.Start(Shipped, t), script: script), script);
		}).ToList();
		foreach (var (id, result, script) in results)
			output.WriteLine($"{id}: {result.Status}, {result.TurnsPlayed} turns, {result.HpLost} HP lost | {string.Join(";", script)}");
		Assert.All(results, r => Assert.NotEqual(FightStatus.Playing, r.Result.Status));
	}

	[Fact]
	public void A_bot_at_its_turn_limit_has_not_lost_the_fight()
	{
		var report = RunBot.Play(Shipped, 1, RunBot.Kit, combat: (fight, _) => FightBot.Play(fight, maxTurns: 0));
		Assert.Equal(RunStatus.Fighting, report.Status);
		var stopped = Assert.Single(report.Fights);
		Assert.True(stopped.Stalled);
		Assert.Equal(0, stopped.Turns);
	}

	// The tuning reports stop at 15 turns. This guard checks termination, including slower victories.
	[SimFact]
	public void Runs_by_focus_come_to_an_end()
	{
		var starts = from focus in Shipped.Archetypes.Keys from seed in Enumerable.Range(1, 3) select (focus, seed);
		var reports = starts.AsParallel().AsOrdered().Select(start =>
			RunBot.Play(Shipped, (ulong)start.seed, start.focus, combat: (fight, _) => FightBot.Play(fight, maxTurns: 30)));
		Assert.NotEmpty(Shipped.Archetypes);
		Assert.All(reports.ToList(), report =>
		{
			var last = report.Fights[^1];
			Assert.True((report.Status is RunStatus.Won or RunStatus.Lost) && !last.Stalled,
				$"{report.Focus} #{report.Seed} stopped on {last.Board} after {last.Turns} turns.");
		});
	}
}
