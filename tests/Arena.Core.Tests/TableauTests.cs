using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>The shipped run, played by the bots: the start kit clears the first fight, and the report helps tune.</summary>
public class TableauTests(ITestOutputHelper output)
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	[Fact]
	public void The_start_kit_clears_the_first_fight()
	{
		var fight = Fight.Start(Shipped, Shipped.Tableau(Shipped.Run.Steps[0][0]));
		var script = new List<string>();

		var result = FightBot.Play(fight, script: script);

		output.WriteLine($"{result.Status}, {result.Turns} turns, {result.HpLost} HP lost, best cast {result.BestCast}");
		output.WriteLine($"--play \"{string.Join(";", script)}\"");
		Assert.Equal(FightStatus.Won, result.Status);
		Assert.InRange(result.Turns, 2, 7);
	}

	[Fact]
	public void A_good_player_wins_the_first_fight_without_a_scratch()
	{
		var fight = Fight.Start(Shipped, Shipped.Tableau(Shipped.Run.Steps[0][0]));

		var result = CleanBot.Solve(fight);

		output.WriteLine($"clean: {result.Clean} in {result.Turns} turns");
		output.WriteLine($"--play \"{string.Join(";", result.Script)}\"");
		Assert.True(result.Clean);
	}

	[Fact(Skip = "A tuning report, about 15 s: remove the skip to run it.")]
	public void Each_tableau_cleanly_with_the_start_kit()
	{
		var results = Shipped.Tableaux.AsParallel().AsOrdered()
			.Select(t => (t.Id, CleanBot.Solve(Fight.Start(Shipped, t), maxTurns: 6, beam: 12, width: 24, depth: 4)));
		foreach (var (id, result) in results)
			output.WriteLine($"{id}: clean {result.Clean} in {result.Turns} turns");
	}

	[Fact]
	public void Each_tableau_with_the_start_kit_comes_to_an_end()
	{
		var results = Shipped.Tableaux.AsParallel().AsOrdered().Select(t =>
		{
			var script = new List<string>();
			return (t.Id, Result: FightBot.Play(Fight.Start(Shipped, t), script: script), script);
		}).ToList();
		foreach (var (id, result, script) in results)
			output.WriteLine($"{id}: {result.Status}, {result.Turns} turns, {result.HpLost} HP lost | {string.Join(";", script)}");
		Assert.All(results, r => Assert.NotEqual(FightStatus.Playing, r.Result.Status));
	}

	/// <summary>Every archetype's runs, seeds 1 to 3, played to their end in parallel: a smoke test of the whole run, and a tuning report.</summary>
	[Fact]
	public void Runs_by_focus_come_to_an_end()
	{
		string[] focuses = ["choc", "ombre", "rafale", "artificier", "geomancien", "tireur", "sang"];
		var reports = focuses.SelectMany(f => new ulong[] { 1, 2, 3 }.Select(seed => (f, seed)))
			.AsParallel().AsOrdered().Select(r => RunBot.Play(Shipped, r.seed, r.f)).ToList();
		foreach (var report in reports)
			output.WriteLine($"{report.Focus} #{report.Seed}: {report.Status} at {report.Reached + 1}/{Shipped.Run.Steps.Count}, best turn {report.BestTurn} | {string.Join(" ", report.Fights)} | {string.Join(", ", report.Picks)}");
		foreach (var focus in focuses)
			output.WriteLine($"{focus}: {reports.Count(r => r.Focus == focus && r.Status == RunStatus.Won)}/3 won");
		Assert.All(reports, r => Assert.Contains(r.Status, new[] { RunStatus.Won, RunStatus.Lost }));
	}
}
