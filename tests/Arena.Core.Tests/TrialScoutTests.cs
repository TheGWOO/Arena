using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

public class TrialScoutTests
{
	static readonly DirectorySource Source = DirectorySource.FindRepositoryContent();
	static readonly GameContent Convoy = GameContent.Load(new TrialSource(Source, "convoy"));
	static readonly Cell D1 = new(3, 0), B3 = new(1, 2), F3 = new(5, 2), D6 = new(3, 5), D7 = new(3, 6);

	[Theory]
	[InlineData(0, 8)]
	[InlineData(3, 10)]
	public void A_single_scout_or_a_single_shooter_is_the_only_kill_that_stops_the_volley(int index, int hit)
	{
		foreach (var hero in Convoy.Heroes)
		{
			var run = Run.Start(Convoy, 1, startAt: index, hero: hero);
			// Compare the same gestures at lethal damage. The second stage needs the forge's +6 Base.
			var kit = run.Loadout;
			if (index == 3)
			{
				var bar = kit.Bar.ToArray();
				bar[2] = Run.Upgraded(bar[2], new SpellUpgrade(2, UpgradeKind.Base, 6));
				kit = kit with { Bar = bar };
			}
			var start = Fight.Start(Convoy, run.Fight.Tableau, kit, run.Scale);
			var shooters = index == 0 ? 2 : 1;
			Assert.Equal(shooters * hit, start.Danger(D7));
			Assert.Equal(shooters, start.Threats()[D7].Attackers.Length);
			// Both heroes can reach cover. Only Silence can still get there after advancing.
			var cover = new Cell(index == 0 ? 5 : 1, 6);
			Assert.Contains(cover, start.ReachableCells().Keys);
			Assert.Equal(0, start.Danger(cover));
			Assert.False(start.HasLineOfSight(D1, cover));
			foreach (var target in new[] { D1, B3, F3 })
			{
				var f = start.Clone();
				var archer = f.UnitAt(F3)!;
				Assert.NotNull(f.SpotterOf(archer));
				Assert.Null(f.SpotterOf(f.UnitAt(D1)!));
				f.Move(D6);
				f.Cast(2, target);
				var forecast = f.DangerAfterCast(2, target);
				f.Cast(2, target);
				Assert.Null(f.UnitAt(target));
				Assert.Equal(forecast, f.Danger(D6));
				if (target == D1)
					Assert.Equal(index == 0 ? null : f.UnitAt(B3), f.SpotterOf(archer));
				var expected = target == (index == 0 ? D1 : F3) ? 0 : hit;
				Assert.Equal(expected, f.Threats().GetValueOrDefault(D7)?.Loss ?? 0);
				if (hero.Id == "bretteur")
					Assert.All(f.ReachableCells().Keys, cell => Assert.True(f.Danger(cell) >= expected));
				else
					Assert.Contains(cover, f.ReachableCells().Keys);
				f.Move(D7);
				var hp = f.Hp;
				f.EndTurn();
				Assert.Equal(expected, hp - f.Hp);
			}
		}
	}

	[Theory]
	[InlineData("..L....", true)]  // Moving to D2 frees the scout's sight line.
	[InlineData(".L.....", false)] // Moving to C2 cuts that same line.
	public void A_candidate_shot_vacates_the_old_cell_and_blocks_the_new_one(string second, bool strikes)
	{
		var board = new TableauDef("line", ["..V....", second, ".#.....", ".......", ".......", ".......", "...H..."], 100);
		var f = Fight.Start(Convoy, board, Run.Start(Convoy, 1).Loadout);
		f.At(2, 0).Slowed = true;
		var archer = f.Enemies.Single(u => u.Def.Attack == Attack.Ranged);
		Assert.Equal(!strikes, f.SpotterOf(archer) is not null);
		Assert.Equal(strikes, f.Reach(archer).Contains(D7));
		Assert.Equal(strikes, f.Threats().ContainsKey(D7));
		Assert.Equal(strikes, f.EndTurn().OfType<EnemyStruck>().Any(e => e.UnitId == archer.Id));
	}

	[Theory]
	[InlineData(".L....V", "..#....", ".......")] // The scout can see, but the shooter cannot.
	[InlineData(".......", ".......", "...L..V")] // Minimum range still applies at contact.
	public void The_scout_does_not_replace_the_shooters_own_requirements(string third, string fifth, string sixth)
	{
		var board = new TableauDef("range", [".......", ".......", third, ".......", fifth, sixth, "...H..."], 100);
		var f = Fight.Start(Convoy, board, Run.Start(Convoy, 1).Loadout);
		f.Enemies.Single(u => u.Def.AllyRange > 0).Slowed = true;
		var archer = f.Enemies.Single(u => u.Def.Attack == Attack.Ranged);
		archer.Slowed = true;
		Assert.NotNull(f.SpotterOf(archer));
		Assert.DoesNotContain(D7, f.Reach(archer));
		Assert.Empty(f.EndTurn().OfType<EnemyStruck>());
	}

	[Fact]
	public void Two_clear_scouts_cannot_extend_a_shot_past_six_cells()
	{
		var board = new TableauDef("limit", [".L.....", "......V", ".......", "V......", ".......", ".......", "...H..."]);
		var f = Fight.Start(Convoy, board, Run.Start(Convoy, 1).Loadout);
		var shooter = f.At(1, 0);
		Assert.True(f.HasLineOfSight(shooter.Cell, D7));
		Assert.True(f.HasLineOfSight(f.At(6, 1).Cell, D7));
		Assert.True(f.HasLineOfSight(f.At(0, 3).Cell, D7));
		Assert.NotNull(f.SpotterOf(shooter));
		Assert.DoesNotContain(D7, f.Reach(shooter));
		Assert.Empty(f.EndTurn().OfType<EnemyStruck>());
	}

	[Fact]
	public void The_forecast_accounts_for_the_scout_walking_behind_its_own_shooter()
	{
		var f = Run.Start(Convoy, 1, hero: Convoy.Heroes.Single(h => h.Id == "rodeur")).Fight;
		var landing = new Cell(5, 4);
		var right = f.UnitAt(F3)!.Id;
		Assert.Equal([right], f.Threats()[landing].Attackers);
		f.Move(landing);
		Assert.NotNull(f.SpotterOf(f.UnitAt(B3)!));
		Assert.Contains(landing, f.Reach(f.UnitAt(B3)!));
		Assert.Equal(right, Assert.Single(f.EndTurn().OfType<EnemyStruck>()).UnitId);
	}

	[Theory]
	[InlineData(""" "object": true, "ally_range": 1 """)]
	[InlineData(""" "ally_range": -1 """)]
	[InlineData(""" "ally_range": 11 """)]
	public void Reject_invalid_spotters(string fields)
	{
		var files = ContentTests.FilesWith(GameContent.EnemiesFile, $$"""
			{ "enemies": [ { "id": "dummy", "name": "M", "glyph": "M", "hp": 40, {{fields}} } ] }
			""");
		Assert.Contains(GameContent.Load(new MemorySource(files)).Problems, p => p.Field == "ally_range");
	}
}
