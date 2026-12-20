using Arene.Core.Content;
using Arene.Core.Rounds;
using Xunit.Abstractions;

namespace Arene.Core.Tests;

/// <summary>
/// The greedy bot over the shipped content. By default a few seeds, to prove rounds always end; with the environment
/// variable ARENE_SIM set to a number of seeds, it prints the score distribution used to place the threshold:
/// <c>$env:ARENE_SIM=200; dotnet test --filter Simulation --logger "console;verbosity=detailed"</c>.
/// </summary>
public class SimulationTests(ITestOutputHelper output)
{
	[Fact]
	public void Simulation_of_the_shipped_round()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());
		var seeds = int.TryParse(Environment.GetEnvironmentVariable("ARENE_SIM"), out var n) ? n : 5;

		var rounds = Enumerable.Range(1, seeds).Select(seed => GreedyBot.Play(Round.Start(content, (ulong)seed))).ToList();

		Assert.All(rounds, r => Assert.NotEqual(RoundStatus.Playing, r.Status));
		var won = rounds.Count(r => r.Status == RoundStatus.Won);
		var hearts = rounds.Count(r => r.Loss == LossReason.Hearts);
		output.WriteLine($"threshold {content.Rounds[0].Threshold}: won {won}/{seeds}, lost on hearts {hearts}");

		// The same rounds with an unreachable threshold, to see the bot's full score.
		var uncapped = Enumerable.Range(1, seeds)
			.Select(seed => GreedyBot.Play(Round.Start(Uncapped(content), (ulong)seed)).Score)
			.Order()
			.ToList();
		output.WriteLine($"uncapped score: min {uncapped[0]}, p25 {uncapped[seeds / 4]}, median {uncapped[seeds / 2]}, " +
			$"p75 {uncapped[seeds * 3 / 4]}, max {uncapped[^1]}");
	}

	static GameContent Uncapped(GameContent c) => new()
	{
		Rules = c.Rules,
		Spells = c.Spells,
		Targets = c.Targets,
		Classes = c.Classes,
		Rounds = [c.Rounds[0] with { Threshold = 1_000_000 }],
	};
}
