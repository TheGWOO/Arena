using System.Text.Json.Nodes;
using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.View;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

public class TrialRouteTests(ITestOutputHelper output)
{
	static readonly DirectorySource Source = DirectorySource.FindRepositoryContent();
	static readonly GameContent Content = GameContent.Load(new TrialSource(Source, "route"));

	static Run Fork(GameContent? content = null)
	{
		var run = Run.Start(content ?? Content, 1);
		run.Win();
		run.Skip();
		run.Leave();
		return run;
	}

	[Fact]
	public void Only_the_escort_moves_and_the_same_forge_is_waiting()
	{
		Assert.Empty(Content.Problems);
		Assert.Null(Run.Start(GameContent.Load(Source), 1).InterceptionAhead());
		var pass = Fork();
		var stop = Fork();
		var fork = stop.InterceptionAhead()!.Value;
		Assert.Equal(stop.Doors[1].Id, fork.Door);
		var escort = Content.Run.Stages[0].Interception!.Enemy;
		Assert.Equal(Content.Enemies[escort].Name, fork.Escort);
		var forecast = StageRoute.Read(Content, stop);
		Assert.Equal(fork, forecast.Fork);
		var escortedHp = forecast.BossHp;
		Assert.True(escortedHp > fork.SoloHp);
		Assert.Equal(forecast.DoorHp[0] + escortedHp, forecast.DoorHp[1] + fork.SoloHp);
		pass.ChooseDoor(0);
		stop.ChooseDoor(1);
		foreach (var run in new[] { pass, stop })
		{
			var early = run == stop;
			var hp = early ? fork.SoloHp : escortedHp;
			Assert.Null(run.InterceptionAhead());
			Assert.Equal(hp, run.StageBossHp);
			Assert.Equal(forecast.DoorHp[early ? 1 : 0], run.Fight.StartEnemyHp);
			Assert.Equal(early, run.Fight.Enemies.Any(u => u.Def.Id == "poudrier"));
			run.Win();
			run.Skip();
			run.Reroll();
			var actual = StageRoute.Read(Content, run);
			Assert.Equal(hp, actual.BossHp);
			Assert.Equal(early ? "seul" : $"et le {fork.Escort}", actual.Company);
			Assert.Same(run.StageBoss, Assert.Single(run.NextDoors));
		}
		Assert.Equal(pass.Gold, stop.Gold);
		Assert.Equal(pass.Cards, stop.Cards);
		Assert.Equal(pass.Pact, stop.Pact);
		foreach (var run in new[] { pass, stop })
		{
			var forecastHp = run.StageBossHp;
			run.Leave();
			run.RetryFight();
			Assert.Equal(forecastHp, run.Fight.StartEnemyHp);
			Assert.Equal(run == pass, run.Fight.Enemies.Any(u => u.Def.Id == "poudrier"));
		}
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	public void The_forge_pact_applies_to_the_chosen_boss_and_the_next_cycle_starts_fresh(int door)
	{
		var content = TestRuns.WithShop(Content, Content.Shop with
		{
			Pacts = [new PactDef("test", "Test", 1, 0, 25, 1, Reward.None)],
		});
		var run = Fork(content);
		run.ChooseDoor(door);
		run.Win();
		run.Skip();
		run.TakePact();
		var promised = StageRoute.Read(content, run).BossHp;
		Assert.True(promised > run.StageBossHp);
		run.Leave();
		Assert.Equal(promised, run.Fight.StartEnemyHp);
		Assert.Equal(door == 0, run.Fight.Enemies.Any(u => u.Def.Id == "poudrier"));
		run.Win();
		run.Continue();
		run.Skip();
		run.Leave();
		Assert.True(run.Endless);
		Assert.Equal("escorte", run.StageBoss!.Id);
		run.Win();
		run.Skip();
		run.Leave();
		run.ChooseDoor(1 - door);
		Assert.Equal(door == 1 ? "escorte" : "isole", run.StageBoss!.Id);
	}

	[Fact]
	public void An_interception_does_not_change_the_scale_of_a_later_replay()
	{
		var content = GameContent.Load(new TrialSource(new TwoStages(), "route"));
		Assert.Empty(content.Problems);
		long Replay(int choice)
		{
			var run = Fork(content);
			run.ChooseDoor(choice);
			var replayBoss = Run.StageStart(content, content.Run.Stages.Count + 1) - 1;
			for (var index = run.FightIndex; index < replayBoss; index++)
			{
				run.Win();
				if (run.Status == RunStatus.Won)
					run.Continue();
				if (run.Status == RunStatus.Reward)
					run.Skip();
				run.Leave();
				if (run.Status == RunStatus.Doors)
					run.ChooseDoor(0);
			}
			Assert.Equal("escorte", run.Fight.Tableau.Id);
			Assert.Equal(run.StageBossHp, run.Fight.StartEnemyHp);
			return run.Fight.StartEnemyHp;
		}
		Assert.Equal(Replay(0), Replay(1));
	}

	sealed class TwoStages : IContentSource
	{
		public string? Read(string name)
		{
			var json = Source.Read(name);
			if (name != "route.run.json")
				return json;
			var route = JsonNode.Parse(json!)!;
			var second = JsonNode.Parse(Source.Read("run.json")!)!["stages"]![1]!;
			route["stages"]!.AsArray().Add(second.DeepClone());
			return route.ToJsonString();
		}
	}

	[Theory]
	[InlineData("enemy", "tonneau")]
	[InlineData("enemy", "missing")]
	[InlineData("solo_boss", "boss1")]
	[InlineData("solo_boss", "escorte")]
	[InlineData("door", "s1a")]
	public void Invalid_interceptions_are_rejected(string field, string replacement)
	{
		var content = GameContent.Load(new TrialSource(new InvalidRoute(field, replacement), "route"));
		Assert.Contains(content.Problems, p => p.Field == "interception");
	}

	sealed class InvalidRoute(string field, string replacement) : IContentSource
	{
		public string? Read(string name)
		{
			var json = Source.Read(name);
			if (name != "route.run.json")
				return json;
			var route = JsonNode.Parse(json!)!;
			route["stages"]![0]!["interception"]![field] = replacement;
			return route.ToJsonString();
		}
	}

	[SimFact]
	public void Compare_both_paths_with_the_same_forge_policy()
	{
		foreach (var hero in Content.Heroes)
		foreach (var spell in new[] { "", "feinte", "poussee", "petard" })
		foreach (var door in new[] { 0, 1 })
		{
			var run = Run.Start(Content, 1, startAt: 1, hero: hero, door: door);
			if (spell.Length > 0)
				Assert.True(run.Grant(spell));
			var rooms = new List<string>();
			for (var i = 0; i < 2; i++)
			{
				var script = new List<string>();
				var result = FightBot.Play(run.Fight, script: script);
				rooms.Add($"{run.Fight.Tableau.Id} {result.Status} {result.TurnsPlayed}t -{result.HpLost}HP {string.Join(";", script.TakeWhile(a => !a.StartsWith("keyname:Space")))}");
				if (i == 1 || result.Status != FightStatus.Won)
					break;
				run.FinishFight();
				run.Skip();
				run.Leave();
			}
			output.WriteLine($"{hero.Id}/{spell} · {string.Join(" | ", rooms)}");
		}
	}

	[SimFact]
	public void A_shop_purchase_can_reverse_the_faster_path()
	{
		// Skip free offers. Only the purchase and the door vary within each hero's seed.
		foreach (var (id, seed, slot) in new[] { ("bretteur", 2UL, 0), ("rodeur", 5UL, 1) })
		{
			var hero = Content.Heroes.Single(h => h.Id == id);
			var totals = new Dictionary<(bool Buy, int Door), int>();
			foreach (var buy in new[] { false, true })
			foreach (var door in new[] { 0, 1 })
			{
				var run = Run.Start(Content, seed, hero: hero);
				var start = FightBot.Play(run.Fight);
				run.FinishFight();
				run.Skip();
				Assert.Equal("poussee", run.Cards[slot]?.Id);
				if (buy)
					run.Buy(slot);
				run.Leave();
				run.ChooseDoor(door);
				var forge = FightBot.Play(run.Fight);
				run.FinishFight();
				run.Skip();
				run.Leave();
				var boss = FightBot.Play(run.Fight);
				output.WriteLine($"{hero.Id} seed {run.Seed} shop {slot + 1} buy {buy} door {door + 1} turns {start.TurnsPlayed}/{forge.TurnsPlayed}/{boss.TurnsPlayed} HP {run.Fight.Hp} gold {run.Gold}");
				Assert.Equal(FightStatus.Won, boss.Status);
				totals[(buy, door)] = forge.TurnsPlayed + boss.TurnsPlayed;
			}
			Assert.True(totals[(false, 0)] < totals[(false, 1)]);
			Assert.True(totals[(true, 0)] > totals[(true, 1)]);
		}
	}

	[SimFact]
	public void Compare_fresh_and_wounded_boss_starts()
	{
		foreach (var hero in Content.Heroes)
		foreach (var hp in new[] { 8, hero.Hp })
		foreach (var door in new[] { 0, 1 })
		{
			var run = Run.Start(Content, 1, startAt: 1, hero: hero, door: door);
			var boss = Fight.Start(Content, run.StageBoss!, run.Loadout with { Hp = hp }, run.Scale);
			var script = new List<string>();
			var result = FightBot.Play(boss, script: script);
			output.WriteLine($"{hero.Id}/{hp}/{boss.Tableau.Id} {result.Status} {result.TurnsPlayed}t -{result.HpLost}HP {string.Join(";", script.TakeWhile(a => !a.StartsWith("keyname:Space")))}");
		}
	}
}
