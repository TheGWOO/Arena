using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>The core's verbs (docs/design/mechanics.md §3): strike, displace, teleport, place, change.</summary>
public class CastTests
{
	[Fact]
	public void A_hit_from_the_front_deals_its_base()
	{
		var fight = Make([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);

		var hit = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.Equal((10L, 1L, 10L), (hit.Base, hit.Mult, hit.Damage));
		Assert.Empty(hit.Figures);
	}

	[Fact]
	public void A_hit_from_behind_forms_dos()
	{
		var fight = Make([".......", "...H...", "...M...", ".......", ".......", ".......", "......."]);
		fight.At(3, 2).Facing = Direction.Down;

		var hit = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.Equal([Figure.Dos], hit.Figures);
		Assert.Equal((2L, 20L), (hit.Mult, hit.Damage));
	}

	[Fact]
	public void The_chain_carries_a_figure_to_the_later_hits_of_the_cast()
	{
		var fight = Make([".......", "...H...", "...M...", "...M...", ".......", ".......", "......."]);
		fight.At(3, 2).Facing = Direction.Down;
		fight.At(3, 3).Facing = Direction.Down;

		var hits = fight.CastAt(PierceSlot, 3, 2).Hits();

		Assert.Equal([2L, 3L], hits.Select(h => h.Mult));
	}

	[Fact]
	public void A_guard_takes_nothing_from_the_front()
	{
		var fight = Make([".......", ".......", "...G...", "...H...", ".......", ".......", "......."]);

		var hit = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.True(hit.Blocked);
		Assert.Equal(0L, hit.Damage);
	}

	[Fact]
	public void A_spell_can_be_cast_as_many_times_a_turn_as_its_uses()
	{
		var fight = Make([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);

		fight.CastAt(StrikeSlot, 3, 2);
		fight.CastAt(StrikeSlot, 3, 2);

		Assert.False(fight.CanCast(StrikeSlot));
		Assert.Equal(4, fight.ActionPoints);
	}

	[Fact]
	public void A_push_stopped_by_a_unit_is_a_small_flat_collision_for_both()
	{
		var fight = Make([".......", ".......", "...M...", "...M...", "...H...", ".......", "......."]);

		var hits = fight.CastAt(ShoveSlot, 3, 3).Hits();

		Assert.Equal(HitKind.Spell, hits[0].Kind);
		var collisions = hits.Where(h => h.Kind == HitKind.Impact).ToList();
		Assert.Equal(2, collisions.Count);
		Assert.All(collisions, h => Assert.Equal((5L, 1L), (h.Base, h.Mult)));
		Assert.All(collisions, h => Assert.Empty(h.Figures));
	}

	[Fact]
	public void A_push_moves_the_unit_away_from_the_hero()
	{
		var fight = Make([".......", ".......", ".......", "...M...", "...H...", ".......", "......."]);

		fight.CastAt(ShoveSlot, 3, 3);

		Assert.NotNull(fight.UnitAt(new Cell(3, 1)));
	}

	[Fact]
	public void A_pull_brings_the_unit_next_to_the_hero_without_a_collision()
	{
		var fight = Make([".......", "...M...", ".......", ".......", "...H...", ".......", "......."]);

		var events = fight.CastAt(HookSlot, 3, 1);

		Assert.NotNull(fight.UnitAt(new Cell(3, 3)));
		Assert.Empty(events.OfType<Impact>());
	}

	[Fact]
	public void A_teleport_puts_the_hero_on_the_cell()
	{
		var fight = Make([".......", ".......", "...M...", ".......", "...H...", ".......", "......."]);

		fight.CastAt(BlinkSlot, 5, 3);

		Assert.Equal(new Cell(5, 3), fight.Hero);
	}

	[Fact]
	public void A_swap_exchanges_the_hero_and_the_unit()
	{
		var fight = Make([".......", "...M...", ".......", "...H...", ".......", ".......", "......."]);

		fight.CastAt(SwapSlot, 3, 1);

		Assert.Equal(new Cell(3, 1), fight.Hero);
		Assert.NotNull(fight.UnitAt(new Cell(3, 3)));
	}

	[Fact]
	public void A_placed_bomb_explodes_when_struck_and_hurts_its_neighbours_and_the_hero()
	{
		var fight = Make([".......", ".......", "..M....", ".......", "...H...", ".......", "......."]);

		fight.CastAt(BombSlot, 3, 3);
		Assert.Contains(fight.Units, u => u.IsObject);
		var events = fight.CastAt(StrikeSlot, 3, 3);

		Assert.Single(events.OfType<Exploded>());
		Assert.Contains(events.Hits(), h => h.Kind == HitKind.Explosion && h.Cell == new Cell(2, 2));
		Assert.Equal(52, fight.Hp);
	}

	[Fact]
	public void A_placed_rock_blocks_the_line_of_sight()
	{
		var fight = Make(["...M...", ".......", ".......", ".......", "...H...", ".......", "......."]);
		Assert.Contains(new Cell(3, 0), fight.CastTargets(ThrowSlot));

		fight.CastAt(WallSlot, 3, 2);

		Assert.DoesNotContain(new Cell(3, 0), fight.CastTargets(ThrowSlot));
	}

	[Fact]
	public void Bleeding_pays_hp_for_two_ap_but_never_the_last_hp()
	{
		var fight = Make([".......", ".......", "...M...", ".......", "...H...", ".......", "......."]);

		fight.CastAt(BleedSlot, 3, 4);

		Assert.Equal((54, 8), (fight.Hp, fight.ActionPoints));
	}

	[Fact]
	public void The_fight_is_won_when_only_objects_are_left()
	{
		var fight = Make([".......", ".......", "...W...", "...H...", "K......", ".......", "......."]);

		fight.CastAt(StrikeSlot, 3, 2);

		Assert.Equal(FightStatus.Won, fight.Status);
	}

	[Fact]
	public void A_preview_shows_the_geometry_but_changes_nothing()
	{
		var fight = Make([".......", ".......", "...M...", "...M...", "...H...", ".......", "......."]);

		var preview = fight.Preview(ShoveSlot, new Cell(3, 3));

		Assert.Single(preview.Impacts);
		Assert.Equal(10_000, fight.At(3, 3).Hp);
		Assert.Equal(6, fight.ActionPoints);
	}
}
