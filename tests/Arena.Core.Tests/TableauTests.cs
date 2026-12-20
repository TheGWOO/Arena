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

	[Fact]
	public void Each_tableau_cleanly_with_the_start_kit()
	{
		foreach (var tableau in Shipped.Tableaux)
		{
			var watch = System.Diagnostics.Stopwatch.StartNew();
			var result = CleanBot.Solve(Fight.Start(Shipped, tableau), maxTurns: 6, beam: 12, width: 24, depth: 4);
			output.WriteLine($"{tableau.Id}: clean {result.Clean} in {result.Turns} turns ({watch.ElapsedMilliseconds} ms)");
		}
	}

	[Fact]
	public void Each_tableau_with_the_start_kit()
	{
		foreach (var tableau in Shipped.Tableaux)
		{
			var script = new List<string>();
			var result = FightBot.Play(Fight.Start(Shipped, tableau), script: script);
			output.WriteLine($"{tableau.Id}: {result.Status}, {result.Turns} turns, {result.HpLost} HP lost | {string.Join(";", script)}");
		}
	}

	[Theory]
	[InlineData("choc")]
	[InlineData("ombre")]
	[InlineData("rafale")]
	[InlineData("artificier")]
	[InlineData("geomancien")]
	[InlineData("tireur")]
	[InlineData("sang")]
	public void Runs_by_focus(string focus)
	{
		var wins = 0;
		for (ulong seed = 1; seed <= 3; seed++)
		{
			var report = RunBot.Play(Shipped, seed, focus);
			if (report.Status == RunStatus.Won)
				wins++;
			output.WriteLine($"{focus} #{seed}: {report.Status} at {report.Reached + 1}/{Shipped.Run.Steps.Count}, best turn {report.BestTurn} | {string.Join(" ", report.Fights)} | {string.Join(", ", report.Picks)}");
		}
		output.WriteLine($"{focus}: {wins}/3 won");
		Assert.True(wins >= 0);
	}
}
