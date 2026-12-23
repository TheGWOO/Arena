using Arena.Core.Content;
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
	public void A_figure_raises_the_mult_for_the_later_hits_of_the_cast()
	{
		var fight = Make([".......", "...H...", "...M...", "...M...", ".......", ".......", "......."]);
		fight.At(3, 2).Facing = Direction.Down;
		fight.At(3, 3).Facing = Direction.Down;

		var hits = fight.CastAt(PierceSlot, 3, 2).Hits();

		Assert.Equal([2L, 3L], hits.Select(h => h.Mult));
	}

	[Fact]
	public void The_first_frontal_hit_reduces_base_and_spends_only_this_turns_guard()
	{
		var fight = Make([".......", ".......", "...G...", "...H...", ".......", ".......", "......."]);

		var target = new Cell(3, 2);
		var preview = fight.Preview(StrikeSlot, target);
		Assert.Equal(5, preview.Base);
		Assert.Equal(Protection.Guard, Assert.Single(preview.Hits).Protection);
		Assert.True(fight.At(3, 2).GuardReady);
		var hit = Assert.Single(fight.Cast(StrikeSlot, target).Hits());
		Assert.Equal((Protection.Guard, 5L), (hit.Protection, hit.Damage));
		Assert.False(fight.Clone().At(3, 2).GuardReady);
		var next = Assert.Single(fight.Cast(StrikeSlot, target).Hits());
		Assert.Equal((Protection.None, 10L), (next.Protection, next.Damage));
		fight.EndTurn();
		Assert.True(fight.At(3, 2).GuardReady);
	}

	[Fact]
	public void Each_shield_reduces_the_boosted_base_once_rounding_in_the_heros_favour()
	{
		var fight = Make([".......", "...G...", "...G...", "...H...", ".......", ".......", "......."],
			Relic(Number(EffectKind.Base, 1)));
		fight.CastAt(StrikeSlot, 3, 2);
		var hits = fight.CastAt(PierceSlot, 3, 2).Hits();
		Assert.Equal([Protection.None, Protection.Guard], hits.Select(h => h.Protection));
		Assert.Equal([11L, 6L], hits.Select(h => h.Base));
		Assert.All(fight.Enemies, enemy => Assert.False(enemy.GuardReady));
	}

	[Fact]
	public void Every_facing_has_one_shield_lane_and_an_entire_back_half_plane()
	{
		var fight = Make([".......", ".......", ".......", "...G...", "...H...", ".......", "......."]);
		var guard = fight.At(3, 3);
		foreach (var facing in Directions.All)
		{
			guard.Facing = facing;
			var front = facing.Offset();
			var right = new Cell(-front.Y, front.X);
			for (int i = 1; i <= 3; i++)
			{
				Assert.Equal(AttackSide.Front, guard.SideFrom(guard.Cell + front * i));
				foreach (var j in new[] { -3, -1, 1, 3 })
				{
					var flank = guard.Cell + right * j;
					Assert.Equal(AttackSide.Flank, guard.SideFrom(flank));
					Assert.Equal(AttackSide.Flank, guard.SideFrom(flank + front * i));
					Assert.Equal(AttackSide.Back, guard.SideFrom(flank - front * i));
				}
			}
		}
	}

	[Theory]
	[InlineData("bretteur")]
	[InlineData("rodeur")]
	public void The_first_boss_can_be_hurt_without_moving_or_flanked_for_one_step(string hero)
	{
		var f = SignatureTests.ShippedFight("boss1", hero);
		var boss = new Cell(3, 2);
		var flank = f.Clone();
		Assert.Equal(6, f.Cast(2, boss).Hits().Single().Damage);
		Assert.Equal(12, f.Cast(2, boss).Hits().Single().Damage);
		flank.Move(new Cell(4, 6));
		Assert.Equal(12, flank.Cast(2, boss).Hits().Single().Damage);
		Assert.True(flank.At(3, 2).GuardReady);
		Assert.Equal(12, flank.Cast(2, boss).Hits().Single().Damage);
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
	public void A_push_stopped_by_a_unit_is_a_collision_that_raises_the_mult_and_hits_both()
	{
		var fight = Make([".......", ".......", "...M...", "...M...", "...H...", ".......", "......."]);

		var hits = fight.CastAt(ShoveSlot, 3, 3).Hits();

		Assert.Equal((HitKind.Spell, 1L), (hits[0].Kind, hits[0].Mult));
		var collisions = hits.Where(h => h.Kind == HitKind.Impact).ToList();
		Assert.Equal(2, collisions.Count);
		Assert.All(collisions, h => Assert.Equal((5L, 2L), (h.Base, h.Mult)));
		Assert.Equal([Figure.Collision], collisions[0].Figures);
		Assert.Equal(2L, fight.TurnMult);
	}

	[Fact]
	public void The_turn_mult_carries_to_the_next_casts_and_resets_at_the_next_turn()
	{
		var fight = Make([".......", "...H...", "...M...", ".......", ".......", ".......", "......."]);
		fight.At(3, 2).Facing = Direction.Down;

		var first = fight.CastAt(StrikeSlot, 3, 2).Hits()[0];
		var second = fight.CastAt(StrikeSlot, 3, 2).Hits()[0];
		var total = fight.TurnTotal;
		fight.EndTurn();

		Assert.Equal((2L, 3L), (first.Mult, second.Mult));
		Assert.Equal(20 + 30, total);
		Assert.Equal((1L, 0L, 50L), (fight.TurnMult, fight.TurnTotal, fight.BestTurn));
	}

	[Fact]
	public void A_spell_without_a_limit_is_cast_as_long_as_the_ap_last()
	{
		var fight = Make([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);

		for (var i = 0; i < 3; i++)
			fight.CastAt(JabSlot, 3, 2);

		Assert.Equal(0, fight.ActionPoints);
		Assert.False(fight.CanCast(JabSlot));
	}

	[Fact]
	public void A_spell_that_turns_its_target_leaves_its_back_to_the_hero()
	{
		var fight = Make([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);

		fight.CastAt(BashSlot, 3, 2);
		fight.Move(new Cell(3, 2));
		var hit = fight.CastAt(StrikeSlot, 3, 1).Hits()[0];

		Assert.Equal(Direction.Up, fight.At(3, 1).Facing);
		Assert.Equal([Figure.Dos], hit.Figures);
	}

	[Fact]
	public void A_feint_turns_a_unit_at_range_without_hitting_it()
	{
		var fight = Make([".......", "...M...", ".......", "...H...", ".......", ".......", "......."]);

		var events = fight.CastAt(FeintSlot, 3, 1);

		Assert.Empty(events.Hits());
		Assert.True(fight.IsBehind(fight.At(3, 1)));
	}

	[Fact]
	public void An_area_spell_can_aim_at_an_empty_cell_and_hits_what_its_area_covers()
	{
		var fight = Make([".......", ".......", "..M....", ".......", "...H...", ".......", "......."]);

		Assert.Contains(new Cell(2, 3), fight.CastTargets(BurstSlot));
		var hit = Assert.Single(fight.CastAt(BurstSlot, 2, 3).Hits());

		Assert.Equal(new Cell(2, 2), hit.Cell);
	}

	[Fact]
	public void A_diagonal_spell_aims_only_on_the_diagonals()
	{
		var fight = Make([".......", ".M.....", ".......", "...H...", "...M...", ".......", "......."]);

		var targets = fight.CastTargets(BoltSlot);

		Assert.Equal([new Cell(1, 1)], targets);
	}

	[Fact]
	public void The_range_shows_every_cell_in_reach_and_whether_the_sight_gets_there()
	{
		var fight = Make([".......", ".......", ".......", "...M...", "...H...", ".......", "......."]);

		var range = fight.RangeCells(ThrowSlot).ToDictionary(r => r.Cell, r => r.Sight);

		Assert.True(range[new Cell(5, 4)]);
		Assert.False(range[new Cell(3, 1)]);
		Assert.False(range.ContainsKey(new Cell(3, 3)));
	}

	[Fact]
	public void A_cell_checked_alone_is_a_target_exactly_when_the_targets_hold_it()
	{
		var fight = Make(["..M....", ".#..K..", "...M...", "M..H.#.", "....M..", ".#.....", "......M"]);

		for (var slot = 0; slot < fight.Bar.Count; slot++)
		{
			var targets = fight.CastTargets(slot);
			for (var y = -1; y <= fight.Size; y++)
			{
				for (var x = -1; x <= fight.Size; x++)
					Assert.Equal(targets.Contains(new Cell(x, y)), fight.CanCastAt(slot, new Cell(x, y)));
			}
		}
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
	public void A_placed_bomb_explodes_when_struck_raises_the_mult_and_hurts_its_neighbours_and_the_hero()
	{
		var fight = Make([".......", ".......", "..M....", ".......", "...H...", ".......", "......."]);

		fight.CastAt(BombSlot, 3, 3);
		Assert.Contains(fight.Units, u => u.IsObject);
		var events = fight.CastAt(StrikeSlot, 3, 3);

		Assert.Single(events.OfType<Exploded>());
		Assert.Contains(events.Hits(), h => h.Kind == HitKind.Explosion && h.Cell == new Cell(2, 2) && h.Mult == 2);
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
		var content = TestFights.Content();
		var room = new TableauDef("test", [".......", ".......", "...M...", ".......", "...H...", ".......", "......."]);
		Fight Start(int hp) => Fight.Start(content, room, new Loadout(content.Heroes[0], All, [], hp));

		var safe = Start(7);
		safe.Cast(BleedSlot, safe.Hero);
		Assert.Equal((1, 8, 1), (safe.Hp, safe.ActionPoints, safe.UsesThisTurn(BleedSlot)));

		var lethal = Start(6);
		Assert.False(lethal.CanCast(BleedSlot));
		Assert.Throws<InvalidOperationException>(() => lethal.Cast(BleedSlot, lethal.Hero));
		Assert.Equal((6, 6, 0), (lethal.Hp, lethal.ActionPoints, lethal.UsesThisTurn(BleedSlot)));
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
