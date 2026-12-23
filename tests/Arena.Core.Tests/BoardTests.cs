using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>The board's rules (docs/design/board.md): the stage's scale, cells, quirks and the crumbling edge.</summary>
public class BoardTests
{
	[Fact]
	public void A_stage_scale_grows_the_enemies_hp_and_damage_and_marks_them()
	{
		var fight = Make([".......", "...B...", ".......", ".......", "...H...", ".......", "...K..."], new Scale(300, 150, 2));

		var brute = fight.At(3, 1);
		Assert.Equal(30_000, brute.Hp);
		Assert.Equal(10, brute.Damage);
		Assert.Equal(2, brute.Stage);
		Assert.Equal(1, fight.At(3, 6).Hp);
		fight.EndTurn();
		Assert.Equal(50, fight.Hp);
	}

	[Fact]
	public void A_slowed_enemy_takes_no_step_for_one_phase()
	{
		var fight = Make(["...B...", ".......", ".......", ".......", ".......", ".......", "...H..."]);
		var brute = fight.At(3, 0);
		brute.Slowed = true;

		fight.EndTurn();
		Assert.Equal(new Cell(3, 0), brute.Cell);
		Assert.False(brute.Slowed);

		fight.EndTurn();
		Assert.Equal(new Cell(3, 2), brute.Cell);
	}

	[Fact]
	public void An_enemy_pushed_into_a_hole_falls_and_scores_its_remaining_hp_as_a_figure()
	{
		var fight = Make([".......", ".......", "..._...", "...M...", "...H...", ".......", "......."]);

		var events = fight.CastAt(ShoveSlot, 3, 3);

		Assert.Empty(fight.Enemies);
		Assert.Contains(new UnitFell(1, new Cell(3, 2)), events);
		var fall = events.Hits().Single(h => h.Kind == HitKind.Fall);
		Assert.Equal(9_990, fall.Damage);
		Assert.Equal(10_000, fall.Total);
		Assert.Contains(events.OfType<MultRaised>(), m => m.Source == Figure.Fall);
		Assert.Equal(2, fight.TurnMult);
		Assert.Equal(FightStatus.Won, fight.Status);
	}

	[Fact]
	public void A_powder_carrier_that_falls_does_not_explode()
	{
		var fight = Make([".......", ".......", "..._...", "...P...", "...H...", ".......", "...M..."]);

		var events = fight.CastAt(ShoveSlot, 3, 3);

		Assert.Empty(events.OfType<Exploded>());
		Assert.Single(events.OfType<UnitFell>());
	}

	[Fact]
	public void A_heavy_enemy_does_not_fall_the_hole_stops_it_like_a_wall()
	{
		var fight = Make([".......", ".......", "..._...", "...Y...", "...H...", ".......", "......."]);

		var events = fight.CastAt(ShoveSlot, 3, 3);

		Assert.Equal(new Cell(3, 3), fight.At(3, 3).Cell);
		Assert.Single(events.OfType<Impact>());
		Assert.Empty(events.OfType<UnitFell>());
	}

	[Fact]
	public void A_flier_pushed_over_a_hole_passes_it()
	{
		var fight = Make([".......", ".......", "..._...", "...V...", "...H...", ".......", "......."]);

		fight.CastAt(ShoveSlot, 3, 3);

		Assert.NotNull(fight.UnitAt(new Cell(3, 1)));
	}

	[Fact]
	public void The_hero_cannot_walk_onto_a_hole_and_sight_crosses_it()
	{
		var fight = Make([".......", "...L...", ".......", "_______", "...H...", ".......", "......."]);

		Assert.DoesNotContain(fight.ReachableCells().Keys, c => fight.IsHole(c));
		fight.EndTurn();
		Assert.Equal(55, fight.Hp);
	}

	[Fact]
	public void A_walker_goes_around_holes_never_into_them()
	{
		var fight = Make(["...B...", "_______", ".......", "...H...", ".......", ".......", "......."]);

		fight.EndTurn();

		Assert.Equal(new Cell(3, 0), fight.Enemies.Single().Cell);
		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void A_collision_against_a_crate_breaks_it()
	{
		var fight = Make([".......", "...X...", ".......", "...M...", "...H...", ".......", "......."]);

		var events = fight.CastAt(ShoveSlot, 3, 3);

		Assert.Single(events.OfType<Impact>());
		Assert.Contains(new CellChanged(new Cell(3, 1), Terrain.Floor), events);
		Assert.Empty(fight.Crates);
		Assert.DoesNotContain(new Cell(3, 1), fight.Rocks);
	}

	[Fact]
	public void A_crate_blocks_sight_until_an_explosion_breaks_it()
	{
		var fight = Make(["..#L#..", ".......", "..KX...", "..H....", ".......", ".......", "......."]);
		Assert.Equal(0, fight.Danger(new Cell(3, 4)));

		var events = fight.CastAt(StrikeSlot, 2, 2);

		Assert.Contains(new CellChanged(new Cell(3, 2), Terrain.Floor), events);
		Assert.Empty(fight.Crates);
		Assert.Equal(5, fight.Danger(new Cell(3, 4)));
	}

	[Fact]
	public void A_carapace_reduces_hits_until_a_collision_opens_it_for_the_turn()
	{
		var fight = Make([".......", ".......", "...#...", "...S...", "...H...", ".......", "......."]);

		var first = fight.CastAt(StrikeSlot, 3, 3).Hits().Single();
		Assert.Equal((Protection.Shell, 5L), (first.Protection, first.Damage));
		var shove = fight.CastAt(ShoveSlot, 3, 3).Hits();
		Assert.Equal(Protection.Shell, shove[0].Protection);
		Assert.Equal(Protection.None, shove.Single(h => h.Kind == HitKind.Impact).Protection);
		Assert.Equal(Protection.None, fight.CastAt(StrikeSlot, 3, 3).Hits().Single().Protection);

		fight.EndTurn();
		Assert.Equal(Protection.Shell, fight.CastAt(StrikeSlot, 3, 3).Hits().Single().Protection);
	}

	[Fact]
	public void A_charger_in_line_runs_next_to_the_hero_and_strikes()
	{
		var fight = Make(["...T...", ".......", ".......", ".......", ".......", "...H...", "......."]);

		fight.EndTurn();

		Assert.Equal(new Cell(3, 4), fight.Enemies.Single().Cell);
		Assert.Equal(52, fight.Hp);
	}

	[Fact]
	public void A_charger_falls_into_a_hole_on_its_way()
	{
		var fight = Make(["...T...", ".......", "..._...", ".......", ".......", "...H...", "......."]);

		var events = fight.EndTurn();

		Assert.Contains(new UnitFell(1, new Cell(3, 2)), events);
		Assert.Equal(60, fight.Hp);
		Assert.Equal(FightStatus.Won, fight.Status);
	}

	[Fact]
	public void A_charger_out_of_line_walks_into_line_and_waits()
	{
		var fight = Make(["T......", ".......", ".......", ".......", ".......", "...H...", "......."]);

		fight.EndTurn();
		fight.EndTurn();

		var bull = fight.Enemies.Single();
		Assert.True(bull.Cell.X == 3 || bull.Cell.Y == 5);
		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void A_rock_between_stops_a_charge()
	{
		var fight = Make(["...T...", ".......", "...#...", ".......", ".......", "...H...", "......."]);

		fight.EndTurn();

		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void The_edge_crumbles_side_by_side_and_slides_heavy_units_toward_the_centre()
	{
		var fight = Make(new TableauDef("test", ["Y..M.K.", ".......", ".......", "...B...", ".......", ".......", "...H..."], Boss: true, Crumble: true), Scale.One);
		Assert.Equal(7, fight.Cracks.Count);
		Assert.All(fight.Cracks, c => Assert.Equal(0, c.Y));

		var events = fight.EndTurn();

		Assert.Contains(events.OfType<UnitFell>(), f => f.Cell == new Cell(3, 0));
		Assert.Contains(events.OfType<UnitFell>(), f => f.Cell == new Cell(5, 0));
		Assert.Empty(events.OfType<Exploded>());
		Assert.Equal(7, fight.Holes.Count);
		Assert.Equal(new Cell(0, 1), fight.UnitAt(new Cell(0, 1))!.Cell);
		var right = Enumerable.Range(1, 6).Select(y => new Cell(6, y)).ToArray();
		Assert.Equal(right, Assert.Single(events.OfType<Cracked>()).Cells.OrderBy(c => c.Y));
		Assert.Equal(right, fight.Cracks.OrderBy(c => c.Y));
	}

	[Fact]
	public void The_turn_remembers_where_the_hero_stood_when_it_began()
	{
		var fight = Make([".......", "...M...", ".......", ".......", ".......", ".......", "...H..."]);

		fight.Move(new Cell(3, 4));
		Assert.Equal(new Cell(3, 6), fight.TurnStartCell);
		fight.EndTurn();
		Assert.Equal(new Cell(3, 4), fight.TurnStartCell);
	}

	[Fact]
	public void A_spell_from_the_back_opens_a_carapace_too()
	{
		var fight = Make([".......", ".......", "...H...", "...S...", ".......", ".......", "......."]);
		fight.At(3, 3).Facing = Direction.Down;

		Assert.Equal(Protection.None, fight.CastAt(StrikeSlot, 3, 3).Hits().Single().Protection);
		Assert.True(fight.At(3, 3).Open);
	}

	[Theory]
	[InlineData(".......", true)]
	[InlineData("...M...", false)]
	public void The_hero_slides_off_a_collapsing_cell_only_when_the_way_is_free(string inward, bool free)
	{
		var fight = Make(new TableauDef("test", ["...H...", inward, ".......", ".......", ".......", ".......", "...M..."],
			Boss: true, Crumble: true), Scale.One);
		var start = fight.Hero;

		fight.EndTurn();

		Assert.Equal(free ? new Cell(3, 1) : start, fight.Hero);
		Assert.Equal(free, fight.IsHole(start));
		Assert.Equal(!free, fight.Cracks.Contains(start));
	}
}
