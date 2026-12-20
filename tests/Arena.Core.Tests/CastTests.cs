using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class CastTests
{
	[Fact]
	public void A_hit_from_the_front_deals_its_base()
	{
		// The dummy faces down, toward the hero below it.
		var fight = Make(
			".......",
			".......",
			"...M...",
			"...H...",
			".......",
			".......",
			".......");

		var hit = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.Equal((10L, 1L, 10L), (hit.Base, hit.Mult, hit.Damage));
		Assert.Empty(hit.Figures);
	}

	[Fact]
	public void A_hit_from_behind_forms_dos_and_doubles()
	{
		var fight = Make(
			".......",
			"...H...",
			"...M...",
			".......",
			".......",
			".......",
			".......");

		var hit = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.Equal([Figure.Dos], hit.Figures);
		Assert.Equal((2L, 20L), (hit.Mult, hit.Damage));
	}

	[Fact]
	public void A_push_into_the_wall_makes_an_impact_by_cells_not_travelled()
	{
		// Pushed right by 2, the dummy moves 1 and stops on the edge: 1 cell lost.
		var fight = Make(
			".......",
			".......",
			"....HM.",
			".......",
			".......",
			".......",
			".......");

		var events = fight.CastAt(ShoveSlot, 5, 2);
		var hits = events.Hits();

		Assert.Equal(new Cell(6, 2), fight.UnitById(1)!.Cell);
		var impact = Assert.Single(events.OfType<Impact>());
		Assert.Equal((1, (int?)null), (impact.CellsLost, impact.OtherId));
		Assert.Equal(HitKind.Impact, hits[1].Kind);
		Assert.Equal([Figure.Mur], hits[1].Figures);
		Assert.Equal((20L, 2L, 40L), (hits[1].Base, hits[1].Mult, hits[1].Damage));
	}

	[Fact]
	public void The_chain_keeps_each_figure_for_the_rest_of_the_cast()
	{
		// From behind (dos: Mult 2), then into a unit with 2 cells lost (mur: Mult 3), dealt to both.
		var fight = Make(
			".......",
			"...H...",
			"...M...",
			"...M...",
			".......",
			".......",
			".......");

		var hits = fight.CastAt(ShoveSlot, 3, 2).Hits();

		Assert.Equal([20L, 120L, 120L], hits.Select(h => h.Damage));
		Assert.Equal([20L, 140L, 260L], hits.Select(h => h.CastTotal));
	}

	[Fact]
	public void Without_the_chain_a_figure_counts_for_its_own_hit_only()
	{
		var fight = Make(
			false,
			".......",
			"...H...",
			"...M...",
			"...M...",
			".......",
			".......",
			".......");

		var hits = fight.CastAt(ShoveSlot, 3, 2).Hits();

		Assert.Equal([20L, 80L, 80L], hits.Select(h => h.Damage));
	}

	[Fact]
	public void A_line_hits_every_unit_in_reach_and_the_chain_grows_along_it()
	{
		// Both dummies face down, away from the hero above them: dos twice.
		var fight = Make(
			"...H...",
			"...M...",
			"...M...",
			".......",
			".......",
			".......",
			".......");

		var hits = fight.CastAt(PierceSlot, 3, 3).Hits();

		Assert.Equal([2L, 3L], hits.Select(h => h.Mult));
		Assert.Equal(50L, hits[^1].CastTotal);
	}

	[Fact]
	public void A_rock_stops_a_line()
	{
		var fight = Make(
			"...H...",
			"...#...",
			"...M...",
			".......",
			".......",
			".......",
			".......");

		Assert.Empty(fight.CastTargets(PierceSlot));
	}

	[Fact]
	public void A_charge_dashes_to_the_unit_and_hits_it()
	{
		var fight = Make(
			"...M...",
			".......",
			".......",
			"...H...",
			".......",
			".......",
			".......");

		var events = fight.CastAt(RushSlot, 3, 0);

		Assert.Equal(new Cell(3, 1), fight.Hero);
		Assert.Single(events.Hits());
	}

	[Fact]
	public void A_leap_jumps_over_a_unit_and_lands_behind_it()
	{
		var fight = Make(
			".......",
			".......",
			".......",
			"...H...",
			"...F...",
			".......",
			".......");

		fight.CastAt(LeapSlot, 3, 5);

		Assert.Equal(new Cell(3, 5), fight.Hero);
		Assert.True(fight.IsBehind(fight.At(3, 4)));
	}

	[Fact]
	public void A_guard_blocks_spell_hits_from_its_front_but_not_impacts()
	{
		// The shield-bearer faces the hero below it.
		var fight = Make(
			".......",
			"...S...",
			"...H...",
			".......",
			".......",
			".......",
			".......");

		var hits = fight.CastAt(ShoveSlot, 3, 1).Hits();

		Assert.True(hits[0].Blocked);
		Assert.Equal(0L, hits[0].Damage);
		Assert.Equal(HitKind.Impact, hits[1].Kind);
		Assert.True(hits[1].Damage > 0);
	}

	[Fact]
	public void A_keg_that_dies_explodes_with_the_chain_on_its_neighbours_and_the_hero()
	{
		var fight = Make(
			".......",
			"...H...",
			"...K...",
			"..M.M..",
			".......",
			".......",
			".......");

		var events = fight.CastAt(StrikeSlot, 3, 2);

		Assert.Single(events.OfType<Exploded>());
		var blast = events.Hits().Where(h => h.Kind == HitKind.Explosion).ToList();
		Assert.Equal(2, blast.Count);
		Assert.All(blast, h => Assert.Equal(80L, h.Damage)); // 40 Base × the cast's Mult 2 (dos)
		Assert.Equal(50, fight.Hp);
	}

	[Fact]
	public void Each_spell_is_cast_once_per_turn_and_costs_its_ap()
	{
		var fight = Make(
			".......",
			"...M...",
			"...H...",
			".......",
			".......",
			".......",
			".......");

		fight.CastAt(StrikeSlot, 3, 1);

		Assert.Equal(5, fight.ActionPoints);
		Assert.False(fight.CanCast(StrikeSlot));
		Assert.Throws<InvalidOperationException>(() => fight.CastAt(StrikeSlot, 3, 1));
	}

	[Fact]
	public void Moves_can_be_undone_until_a_spell_is_cast()
	{
		var fight = Make(
			".......",
			"...M...",
			".......",
			"...H...",
			".......",
			".......",
			".......");

		fight.Move(new Cell(3, 2));
		fight.Undo();
		Assert.Equal((new Cell(3, 3), 3), (fight.Hero, fight.MovementPoints));

		fight.Move(new Cell(3, 2));
		fight.CastAt(StrikeSlot, 3, 1);
		Assert.False(fight.CanUndo);
	}

	[Fact]
	public void A_preview_shows_figures_and_pushes_but_changes_nothing()
	{
		var fight = Make(
			".......",
			"...H...",
			"...M...",
			"...M...",
			".......",
			".......",
			".......");

		var preview = fight.Preview(ShoveSlot, new Cell(3, 2));

		Assert.Equal((10L, 2L), (preview.Base, preview.FirstMult));
		Assert.Equal([Figure.Dos], preview.Hits[0].Figures);
		Assert.Single(preview.Impacts);
		Assert.Equal(20_000L, fight.TotalHp);
		Assert.Equal(6, fight.ActionPoints);
	}

	[Fact]
	public void Killing_the_last_enemy_wins_the_fight()
	{
		var fight = Make(
			".......",
			"...W...",
			"...H...",
			".......",
			".......",
			".......",
			".......");

		var events = fight.CastAt(StrikeSlot, 3, 1);

		Assert.Equal(FightStatus.Won, fight.Status);
		Assert.IsType<FightEnded>(events[^1]);
	}
}
