using Arena.Core.Content;
using Arena.Core.Fights;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>The shipped tableaux, played by the bot: every one is clearable, and the report helps tune them.</summary>
public class TableauTests(ITestOutputHelper output)
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	public static TheoryData<string> Tableaux() => [.. Shipped.Tableaux.Select(t => t.Id)];

	[Theory]
	[MemberData(nameof(Tableaux))]
	public void The_bot_clears_every_shipped_tableau(string id)
	{
		var tableau = Shipped.Tableaux.First(t => t.Id == id);
		var fight = Fight.Start(Shipped, tableau);
		var bar = fight.StartTotalHp;

		var script = new List<string>();
		var result = FightBot.Play(fight, script: script);

		output.WriteLine($"{id}: {result.Status}, {result.Turns} turns, {result.HpLost} HP lost, bar {bar}, best cast {result.BestCast}");
		output.WriteLine($"--play \"{string.Join(";", script)}\"");
		Assert.Equal(FightStatus.Won, result.Status);
		Assert.InRange(result.Turns, 1, 8);
	}
}
