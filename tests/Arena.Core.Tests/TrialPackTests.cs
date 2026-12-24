using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

public class TrialPackTests(ITestOutputHelper output)
{
	static readonly DirectorySource Source = DirectorySource.FindRepositoryContent();
	static readonly GameContent Pack = GameContent.Load(new TrialSource(Source, "pack"));
	static readonly Cell D4 = new(3, 3), B5 = new(1, 4), B7 = new(1, 6);

	static Fight Start(HeroDef hero, int room) => Run.Start(Pack, 1, startAt: room, hero: hero).Fight;

	static void ThrowTwice(Fight f, Cell target)
	{
		var slot = f.Bar.ToList().FindIndex(s => s.Id == "javelot");
		f.Cast(slot, target);
		var forecast = f.DangerAfterCast(slot, target);
		f.Cast(slot, target);
		Assert.Null(f.UnitAt(target));
		Assert.Equal(forecast, f.Danger(f.Hero));
	}

	[Fact]
	public void The_same_opening_reverses_target_priority_when_the_allies_change()
	{
		Assert.Empty(Pack.Problems);
		Assert.All(GameContent.Load(Source).Enemies.Values, e => Assert.Equal(0, e.AllySteps));
		foreach (var hero in Pack.Heroes)
		{
			var brutes = Start(hero, 0);
			var dogs = Start(hero, 1);
			Assert.Equal(brutes.Hero, dogs.Hero);
			Assert.Equal(brutes.Enemies.Select(u => u.Cell), dogs.Enemies.Select(u => u.Cell));
			foreach (var f in new[] { brutes, dogs })
			{
				var leader = f.UnitAt(D4)!;
				var ally = f.UnitAt(B5)!;
				Assert.Null(f.LeaderOf(leader));
				Assert.Same(leader, f.LeaderOf(ally));
				Assert.Contains(f.Hero, f.Reach(ally));
				Assert.Equal(2, f.Threats()[f.Hero].Attackers.Length);

				var spare = f.Clone();
				ThrowTwice(spare, B5);
				ThrowTwice(f, D4);
				Assert.Equal(f.ActionPoints, spare.ActionPoints);
				Assert.Null(f.LeaderOf(ally));
				Assert.Equal(f == dogs, f.Reach(ally).Contains(f.Hero));
				var blow = f.DamageOf(ally);
				Assert.Equal(f == dogs ? 2 * blow : 0, f.Danger(f.Hero));
				Assert.Equal(blow, spare.Danger(spare.Hero));
				if (f == dogs)
				{
					Assert.All(f.ReachableCells().Keys, c => Assert.True(f.Danger(c) > 0));
					spare.Move(B7);
					Assert.Equal(0, spare.Danger(B7));
				}
				foreach (var trial in new[] { f, spare })
				{
					var expected = trial.Hp - trial.Danger(trial.Hero);
					trial.EndTurn();
					Assert.Equal(expected, trial.Hp);
				}
			}
		}
	}

	[Fact]
	public void A_leader_dying_on_a_rune_ends_the_order_before_its_allies_walk()
	{
		var hero = Pack.Heroes[0];
		var kit = new Loadout(hero, [Pack.Spells["javelot"], Pack.Spells["tourbillon"]], [Pack.Relics["runes"]], hero.Hp);
		var room = new TableauDef("rune", [".......", ".......", "...G...", "B.....B", "...H...", ".......", "......."], 50);
		var f = Fight.Start(Pack, room, kit);
		var leader = f.UnitAt(new Cell(3, 2))!;
		f.Cast(0, leader.Cell);
		f.Cast(1, f.Hero);
		Assert.Equal(0, f.Danger(f.Hero));
		Assert.Contains(leader, f.Enemies);
		var events = f.EndTurn();
		Assert.Equal(leader.Id, Assert.Single(events.OfType<UnitDefeated>()).UnitId);
		Assert.DoesNotContain(events, e => e is EnemyStruck);
	}

	[Fact]
	public void A_slowed_ally_only_gets_the_bonus_back_after_its_missed_walk()
	{
		var run = Run.Start(Pack, 1);
		Assert.True(run.Grant("entrave"));
		var f = run.Fight;
		var ally = f.UnitAt(B5)!;
		f.Cast(f.Bar.ToList().FindIndex(s => s.Id == "entrave"), B5);
		Assert.Equal(0, f.StepsOf(ally));
		Assert.Null(f.LeaderOf(ally));
		f.EndTurn();
		Assert.Equal(B5, ally.Cell);
		Assert.Equal(ally.Def.Steps + 1, f.StepsOf(ally));
	}

	[Theory]
	[InlineData(""" "object": true, "ally_steps": 1 """)]
	[InlineData(""" "ally_steps": -1 """)]
	public void Reject_invalid_orders(string fields)
	{
		var files = ContentTests.FilesWith(GameContent.EnemiesFile, $$"""
			{ "enemies": [ { "id": "dummy", "name": "M", "glyph": "M", "hp": 40, {{fields}} } ] }
			""");
		Assert.Contains(GameContent.Load(new MemorySource(files)).Problems, p => p.Field == "ally_steps");
	}

	[SimFact]
	public void Let_the_planner_finish_after_each_opening()
	{
		foreach (var hero in Pack.Heroes)
		foreach (var room in new[] { 0, 1 })
		foreach (var target in new Cell?[] { null, D4, B5 })
		{
			var f = Start(hero, room);
			if (target is { } cell)
				ThrowTwice(f, cell);
			var rest = new List<string>();
			var result = FightBot.Play(f, script: rest);
			output.WriteLine($"{hero.Id} {f.Tableau.Id} {target?.ToString() ?? "free"} " +
				$"{result.Status} in {result.TurnsPlayed} turns, loss {result.HpLost} HP, {string.Join(";", rest)}");
		}
	}
}
