using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class RempartTests
{
	[Fact]
	public void Beside_the_s3h_crate_a_second_wall_cannot_seal_a_one_or_two_cell_pocket()
	{
		var fight = Make(["H......", ".X.....", ".GY....", "_....._", "..._...", ".......", "......."]);
		fight.CastAt(WallSlot, 1, 0);
		fight.EndTurn();

		foreach (var cell in new Cell[] { new(0, 1), new(0, 2) })
		{
			Assert.True(fight.IsFree(cell));
			Assert.DoesNotContain(cell, fight.CastTargets(WallSlot));
			Assert.False(fight.CanCastAt(WallSlot, cell));
			Assert.Null(FightIntent.TryCreate(fight, WallSlot, cell));
			Assert.Throws<InvalidOperationException>(() => fight.Cast(WallSlot, cell));
			Assert.True(fight.CanCastAt(BombSlot, cell));
			Assert.True(fight.CanCastAt(BlinkSlot, cell));
		}
		Assert.Equal(6, fight.ActionPoints);
		Assert.Equal(2, fight.Rocks.Count);
		Assert.True(fight.ReachableCells().ContainsKey(new Cell(0, 2)));

		// Breaking B2 opens a detour around A3.
		fight.CastAt(BombSlot, 0, 1);
		fight.CastAt(StrikeSlot, 0, 1);
		Assert.Empty(fight.Crates);
		Assert.True(fight.CanCastAt(WallSlot, new Cell(0, 2)));
		Assert.False(fight.CanCastAt(WallSlot, new Cell(0, 1)));
	}

	[Fact]
	public void Even_one_enemy_across_a_bridge_must_keep_a_route()
	{
		var fight = Make(["H..Y...", "G_.....", "._.....", "._.....", "._.....", "._.....", "._....."]);
		Assert.False(fight.CanCastAt(WallSlot, new Cell(1, 0)));
	}

	[Theory]
	[InlineData("H..V...", "._.....")] // A flier crosses the holes.
	[InlineData("H..G...", ".K.....")] // An object can be destroyed.
	[InlineData("H..G...", ".Y.....")] // Another enemy can move.
	[InlineData("H..G...", ".......")] // The detour can exceed the remaining MP.
	public void A_long_or_temporarily_blocked_detour_is_enough(string row, string detour)
	{
		var fight = Make([row, detour, "._.....", "._.....", "._.....", "._.....", "._....."]);
		Assert.Contains(new Cell(1, 0), fight.CastTargets(WallSlot));
	}

	[Fact]
	public void A_separate_island_does_not_forbid_walls_elsewhere()
	{
		var fight = Make(["H..#..Y", "...#...", "...#...", "...#...", "...#...", "...#...", "G..#..."]);
		Assert.True(fight.CanCastAt(WallSlot, new Cell(0, 1)));
	}

	[Fact]
	public void A_kill_in_the_doorway_still_pays_out_but_does_not_wall_the_hero_in()
	{
		var fight = Make(["HW..G..", "X......", ".......", ".......", ".......", ".......", "......."],
			Relic(On(TriggerEvent.Killed, TriggerAction.PlaceRock), On(TriggerEvent.Killed, TriggerAction.GainAp)));

		var events = fight.CastAt(StrikeSlot, 1, 0);

		Assert.Empty(events.OfType<Placed>());
		Assert.Equal(6, fight.ActionPoints);
		Assert.True(fight.ReachableCells().ContainsKey(new Cell(1, 0)));
	}
}
