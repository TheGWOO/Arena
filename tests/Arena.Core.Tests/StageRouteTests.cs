using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Game.View;

namespace Arena.Core.Tests;

public class StageRouteTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	static StageRoute Read(Run run) => StageRoute.Read(Shipped, run);

	[Theory]
	[InlineData(0, "Forge")]
	[InlineData(1, "Relique rare")]
	public void The_fork_is_visible_before_spending_and_resolves_to_the_chosen_door(int door, string reward)
	{
		var run = Run.Start(Shipped, 7);
		var start = Read(run);
		Assert.Equal((0, 0), (start.Stage, start.Step));
		Assert.Equal(["Sort", "Forge/Relique", "Boss"], start.Labels);

		run.Win();
		Assert.Equal(1, Read(run).Step);
		run.Skip();
		Assert.Equal(1, Read(run).Step);
		Assert.Equal(0, run.Step);
		var budget = Assert.IsType<StageRoute.Budget>(Read(run).Plan);
		Assert.Equal(Shipped.Shop.GoldPerFight, budget.Win);
		Assert.Equal(Shipped.Shop.GoldClean, budget.Clean);
		Assert.Equal(Shipped.Shop.UpgradePrice, budget.Forge);
		Assert.Equal(Shipped.Shop.Packs.Single(p => p.Rare).Price, budget.RarePack);
		run.OpenPack();
		Assert.Equal(1, Read(run).Step);
		Assert.Null(Read(run).Plan);
		run.Skip();
		run.Leave();
		Assert.Equal(RunStatus.Doors, run.Status);
		Assert.Equal(budget, Read(run).Plan);
		Assert.Equal(1, Read(run).Step);
		Assert.Equal(start.Labels, Read(run).Labels);

		run.ChooseDoor(door);
		Assert.Equal(reward, Read(run).Labels[1]);
		Assert.Null(Read(run).Plan);
		run.Win();
		run.Skip();
		Assert.Equal(2, Read(run).Step);
		Assert.Equal(new StageRoute.Budget(Shipped.Shop.GoldBoss, budget.Clean, null, null), Read(run).Plan);
		Assert.Equal(reward, Read(run).Labels[1]);
		run.Leave();
		Assert.True(run.Fight.Tableau.Boss);
		Assert.Equal(2, Read(run).Step);
	}

	[Fact]
	public void Each_boss_is_announced_before_leaving_the_previous_shop_including_endless()
	{
		var run = Run.Start(Shipped, 7);
		string[] names = ["Colosse", "Scarabée", "Béhémoth", "Colosse", "Scarabée"];
		string[] hints = ["Bloque de face", "Dos ou tonneau", "Le bord cède"];
		for (var stage = 0; stage < names.Length; stage++)
		{
			var start = Read(run);
			Assert.Equal((stage, 0, names[stage]), (start.Stage, start.Step, start.Boss));
			Assert.Equal(hints[stage % hints.Length], start.Hint);
			if (run.Status == RunStatus.Shop)
			{
				Assert.Equal(Shipped.Shop.GoldPerFight, start.Plan?.Win);
				run.Leave();
			}
			while (!run.Fight.Tableau.Boss)
			{
				run.Win();
				run.Skip();
				run.Leave();
				if (run.Status == RunStatus.Doors)
					run.ChooseDoor(0);
			}
			Assert.Equal(start.Boss, Read(run).Boss);
			Assert.Equal(run.LegendaryPromised(run.Fight.Tableau), start.Promised);
			run.Win();
			if (run.Status == RunStatus.Won)
			{
				Assert.Equal(stage, Read(run).Stage);
				run.Continue();
			}
			Assert.Equal(stage + 1, Read(run).Stage);
			run.Skip();
		}
	}

	[Fact]
	public void Checking_the_route_does_not_change_loot_or_shop_rolls()
	{
		var baseline = Run.Start(Shipped, 7);
		var viewed = Run.Start(Shipped, 7);
		Read(viewed);
		baseline.Win();
		viewed.Win();
		Read(viewed);
		Assert.Equal(baseline.Offers, viewed.Offers);
		baseline.Skip();
		viewed.Skip();
		Read(viewed);
		Assert.Equal(baseline.Cards, viewed.Cards);
		Assert.Equal(baseline.Pack, viewed.Pack);
	}
}
