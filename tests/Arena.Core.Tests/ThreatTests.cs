using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class ThreatTests
{
	[Fact]
	public void The_whole_board_matches_real_strikes_without_consuming_the_fight()
	{
		var fight = Make(["..L....", ".......", ".#.....", "..H.B..", ".......", ".......", "......."]);
		var start = fight.Hero;
		var version = fight.Version;
		var map = fight.Threats();
		Assert.Equal(12, map[start].Loss);
		Assert.Equal(new[] { fight.At(2, 0).Id, fight.At(4, 3).Id }, map[start].Attackers);
		Assert.False(map[start].Environment);
		Assert.Contains(map.Keys, c => c.Manhattan(start) > fight.MovementPoints);
		for (int y = 0; y < fight.Size; y++)
		{
			for (int x = 0; x < fight.Size; x++)
			{
				var cell = new Cell(x, y);
				Assert.Equal(fight.Danger(cell), map.GetValueOrDefault(cell)?.Loss ?? 0);
			}
		}
		foreach (var cell in fight.ReachableCells().Keys)
		{
			var trial = fight.Clone();
			trial.Move(cell);
			var strikes = trial.EndTurn().OfType<EnemyStruck>().Select(e => e.UnitId);
			var predicted = map.GetValueOrDefault(cell);
			Assert.Equal(strikes, predicted?.Attackers ?? []);
			Assert.Equal(fight.Hp - trial.Hp, predicted?.Loss ?? 0);
		}
		Assert.Equal(start, fight.Hero);
		Assert.Equal(version, fight.Version);
		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void A_fuse_does_not_get_an_initiative_number_or_hide_a_real_strike()
	{
		var fight = Make([".......", ".......", ".......", ".OH.B..", ".......", ".......", "......."]);
		var map = fight.Threats();
		var blast = map[new Cell(0, 3)];
		Assert.True(blast.Environment);
		Assert.Empty(blast.Attackers);
		Assert.Equal(8, blast.Loss);
		var both = map[fight.Hero];
		Assert.Equal(15, both.Loss);
		Assert.True(both.Environment);
		Assert.Equal(fight.At(4, 3).Id, Assert.Single(both.Attackers));
		Assert.Equal(1, fight.At(4, 3).Order);
		Assert.DoesNotContain(new Cell(1, 3), map.Keys);
	}

	[Fact]
	public void A_lethal_hit_stops_the_forecast_before_the_next_enemy()
	{
		var content = TestFights.Content();
		var layout = new TableauDef("few-hp", [".......", ".......", ".......", ".BHB...", ".......", ".......", "......."]);
		var fight = Fight.Start(content, layout, new Loadout(content.Heroes[0], All, [], 1), Scale.One);
		var threat = fight.Threats()[fight.Hero];
		Assert.Equal(1, threat.Loss);
		Assert.Equal(fight.At(1, 3).Id, Assert.Single(threat.Attackers));
		Assert.False(threat.Environment);
	}
}
