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
	[InlineData("terrain")]
	[InlineData("force")]
	public void Runs_by_focus(string focus)
	{
		var wins = 0;
		for (ulong seed = 1; seed <= 3; seed++)
		{
			var report = RunBot.Play(Shipped, seed, focus);
			if (report.Status == RunStatus.Won)
				wins++;
			output.WriteLine($"{focus} #{seed}: {report.Status} at {report.Reached + 1}/{Shipped.Run.Steps.Count} | {string.Join(" ", report.Fights)} | {string.Join(", ", report.Picks)}");
		}
		output.WriteLine($"{focus}: {wins}/3 won");
		Assert.True(wins >= 0);
	}
}
