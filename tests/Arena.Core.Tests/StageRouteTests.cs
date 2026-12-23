using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Game.View;

namespace Arena.Core.Tests;

public class StageRouteTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	static StageRoute Read(Run run) => StageRoute.Read(Shipped, run);

	[Theory]
	[InlineData(0, "Forge", Reward.Upgrade)]
	[InlineData(1, "Relique", Reward.Rare)]
	public void The_fork_is_visible_before_spending_and_resolves_to_the_chosen_door(int door, string label, Reward reward)
	{
		var run = Run.Start(Shipped, 7);
		var start = Read(run);
		Assert.Equal((0, 0), (start.Stage, start.Step));
		Assert.Equal(3, start.StepCount);
		Assert.Equal("Sort", StageRoute.Label(run.Fight.Tableau));
		Assert.Equal(["Forge", "Relique"], run.NextDoors.Select(StageRoute.Label));
		Assert.Empty(start.DoorHp);
		Assert.Null(start.Plan);

		run.Win();
		Assert.Equal(1, Read(run).Step);
		var forecast = Read(run);
		Assert.Equal(run.NextDoors.Select(run.DoorHp), forecast.DoorHp);
		run.Skip();
		Assert.Equal(1, Read(run).Step);
		Assert.Equal(0, run.Step);
		var budget = Assert.IsType<StageRoute.Budget>(Read(run).Plan);
		Assert.Equal(forecast.Plan, budget);
		Assert.Equal(Shipped.Shop.GoldPerFight, budget.Win);
		Assert.Equal(Shipped.Shop.GoldClean, budget.Clean);
		Assert.Equal(Shipped.Shop.UpgradePrice, budget.Forge);
		Assert.Equal(Shipped.Shop.Packs.Single(p => p.Rare).Price, budget.RarePack);
		run.OpenPack();
		Assert.Equal(1, Read(run).Step);
		Assert.Equal(budget, Read(run).Plan);
		Assert.Equal(forecast.DoorHp, Read(run).DoorHp);
		run.Skip();
		run.Leave();
		Assert.Equal(RunStatus.Doors, run.Status);
		var expectedHp = Read(run).DoorHp[door];
		Assert.Equal(budget, Read(run).Plan);
		Assert.Equal(1, Read(run).Step);
		Assert.Equal(forecast.DoorHp, Read(run).DoorHp);
		Assert.Equal(label, StageRoute.Label(run.Doors[door]));

		run.ChooseDoor(door);
		Assert.Equal(expectedHp, run.Fight.StartEnemyHp);
		Assert.Equal(reward, run.Fight.Tableau.Reward);
		Assert.Equal(label, StageRoute.Label(run.Fight.Tableau));
		Assert.Empty(Read(run).DoorHp);
		Assert.Null(Read(run).Plan);
		run.Win();
		run.Skip();
		Assert.Equal(2, Read(run).Step);
		Assert.Equal(new StageRoute.Budget(Shipped.Shop.GoldBoss, budget.Clean, null, null), Read(run).Plan);
		Assert.Equal(reward, run.RewardKind);
		Assert.Equal("Boss", StageRoute.Label(Assert.Single(run.NextDoors)));
		Assert.Equal(Read(run).BossHp, Assert.Single(Read(run).DoorHp));
		run.Leave();
		Assert.True(run.Fight.Tableau.Boss);
		Assert.Equal(2, Read(run).Step);
	}

	[Fact]
	public void Each_boss_is_announced_before_leaving_the_previous_shop_including_endless()
	{
		var run = Run.Start(Shipped, 7);
		string[] names = ["Colosse", "Scarabée", "Béhémoth", "Colosse", "Scarabée"];
		string[] hints = ["Décale-toi ou frappe deux fois de face.",
			"Brise sa carapace de dos ou avec un tonneau.", "Le bord du plateau s’effondre."];
		for (var stage = 0; stage < names.Length; stage++)
		{
			var start = Read(run);
			Assert.Equal((stage, 0, names[stage]), (start.Stage, start.Step, start.Boss));
			Assert.Equal(hints[stage % hints.Length], start.Hint);
			if (run.Status == RunStatus.Shop)
			{
				Assert.Equal(Shipped.Shop.GoldPerFight, start.Plan?.Win);
				var opener = Assert.Single(start.DoorHp);
				run.Leave();
				Assert.Equal(opener, run.Fight.StartEnemyHp);
			}
			while (!run.Fight.Tableau.Boss)
			{
				run.Win();
				run.Skip();
				run.Leave();
				if (run.Status == RunStatus.Doors)
					run.ChooseDoor(0);
			}
			var final = stage == Shipped.Run.Stages.Count - 1;
			if (final)
				Assert.Empty(run.NextDoors);
			Assert.Equal(start.Boss, Read(run).Boss);
			Assert.Equal(start.BossHp, run.Fight.StartEnemyHp);
			Assert.Equal(run.LegendaryPromised(run.Fight.Tableau), start.Promised);
			run.Win();
			if (run.Status == RunStatus.Won)
			{
				Assert.Equal(stage, Read(run).Stage);
				Assert.False(Read(run).Promised);
				Assert.Empty(Read(run).DoorHp);
				Assert.Empty(run.NextDoors);
				run.Continue();
				Assert.Equal(Shipped.Run.Steps[0][0], Assert.Single(run.NextDoors).Id);
			}
			Assert.Equal(stage + 1, Read(run).Stage);
			run.Skip();
		}
	}

	[Fact]
	public void A_pact_changes_the_announced_total_only_for_its_fight()
	{
		var content = TestRuns.WithShop(Shipped.Shop with
		{
			Pacts = [new PactDef("test", "Test", 1, 0, 25, 1, Reward.None)],
		});
		var run = Run.Start(content, 1, startAt: 1);
		run.Win();
		run.Skip();
		var before = Read(run).BossHp;
		Assert.Equal(run.StageBossHp, before);
		run.TakePact();
		var promised = Read(run).BossHp;
		Assert.True(promised > before);
		Assert.Equal(before, run.StageBossHp);
		Assert.Equal(promised, run.DoorHp(Assert.Single(run.NextDoors)));
		run.Leave();
		Assert.Equal(promised, run.Fight.StartEnemyHp);
		Assert.Equal(promised, Read(run).BossHp);
		var next = run.DoorHp(Assert.Single(run.NextDoors));
		run.RetryFight();
		Assert.Equal(promised, run.Fight.StartEnemyHp);
		run.Win();
		var second = Read(run);
		run.Skip();
		run.Leave();
		Assert.Equal(next, run.Fight.StartEnemyHp);
		Assert.Equal(run.StageBossHp, second.BossHp);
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
		var peek = viewed.NextDoors;
		Assert.Empty(viewed.Doors);
		Assert.Equal(2, peek.Count);
		viewed.Leave();
		Assert.Equal(peek, viewed.Doors);
		Assert.Equal(peek, viewed.NextDoors);
		baseline.Leave();
		foreach (var run in new[] { viewed, baseline })
		{
			run.ChooseDoor(0);
			run.Win();
			run.Skip();
		}
		Assert.Equal(viewed.StageBoss, Assert.Single(viewed.NextDoors));
		Assert.Equal(baseline.Cards, viewed.Cards);
		Assert.Equal(baseline.Pact, viewed.Pact);
	}
}
