using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class CombatTests
{
	[Fact]
	public void A_barrel_rolls_before_the_hit_and_explodes_where_the_preview_put_it()
	{
		var fight = Make([".......", ".......", ".......", ".HK.M..", ".......", ".......", "......."]);
		var preview = fight.Preview(BashSlot, new Cell(2, 3));
		Assert.Equal(new Cell(3, 3), Assert.Single(preview.BlastCentres));
		Assert.Equal(new Cell(3, 3), Assert.Single(preview.Pushes).To);
		Assert.True(fight.At(2, 3).IsObject);

		var events = fight.CastAt(BashSlot, 2, 3);
		Assert.Equal(preview.BlastCentres, events.OfType<Exploded>().Select(e => e.Cell));
		Assert.Equal(60, fight.Hp);
		Assert.Equal(9_960, fight.At(4, 3).Hp);
		// The barrel also took a hit. Only the blast against the enemy scores.
		Assert.Equal(40, fight.TurnTotal);
		Assert.Equal(2, fight.TurnMult);
	}

	[Fact]
	public void A_fused_bomb_still_detonates_in_place_when_struck()
	{
		var fight = Make([".......", ".......", ".......", ".HO.M..", ".......", ".......", "......."]);
		var events = fight.CastAt(BashSlot, 2, 3);

		Assert.Empty(events.OfType<UnitMoved>());
		Assert.Equal(new Cell(2, 3), Assert.Single(events.OfType<Exploded>()).Cell);
		Assert.Equal(52, fight.Hp);
		Assert.Equal(10_000, fight.At(4, 3).Hp);
	}

	[Fact]
	public void A_collision_breaks_the_barrel_once_and_the_hero_in_the_blast_is_still_hurt()
	{
		var fight = Make([".......", ".......", ".......", ".HKM...", ".......", ".......", "......."]);
		var events = fight.CastAt(BashSlot, 2, 3);

		Assert.Single(events.OfType<Impact>());
		Assert.Equal(new Cell(2, 3), Assert.Single(events.OfType<Exploded>()).Cell);
		Assert.DoesNotContain(events.Hits(), h => h.Kind == HitKind.Spell);
		Assert.Equal(52, fight.Hp);
		Assert.Equal(9_930, fight.At(3, 3).Hp);
	}

	[Fact]
	public void A_hole_swallows_a_rolling_barrel_without_a_hit_or_blast()
	{
		var fight = Make([".......", ".......", ".......", ".HK_M..", ".......", ".......", "......."]);
		Assert.Empty(fight.Preview(ShoveSlot, new Cell(2, 3)).BlastCentres);
		var events = fight.CastAt(ShoveSlot, 2, 3);

		Assert.Single(events.OfType<UnitFell>());
		Assert.Empty(events.Hits());
		Assert.Empty(events.OfType<Exploded>());
		Assert.Equal(1, fight.TurnMult);
	}

	[Fact]
	public void A_blast_with_no_enemy_still_hurts_and_breaks_a_crate_without_reward()
	{
		var fight = Make([".......", ".......", "..#....", ".HKX..M", ".......", ".......", "......."],
			Relic(On(TriggerEvent.Exploded, TriggerAction.GainAp), Rule(EffectKind.ImpactBlast, 0)));
		var events = fight.CastAt(StrikeSlot, 2, 3);

		Assert.Single(events.OfType<Exploded>());
		Assert.Empty(events.OfType<RockBurst>());
		Assert.Equal([new Cell(2, 2)], fight.Rocks);
		Assert.Empty(events.OfType<MultRaised>());
		Assert.Empty(events.OfType<Gained>());
		Assert.Empty(fight.Crates);
		Assert.Equal(52, fight.Hp);
	}

	[Fact]
	public void Only_the_blast_reaching_enemies_triggers_relics_and_it_does_so_once()
	{
		var bonus = Number(EffectKind.Base, 0, Per.None, HitTag.Explosion) with { Grow = new Growth(GrowOn.Event, TriggerEvent.Exploded, 3) };
		var fight = Make([".......", ".......", "....M..", ".HKKM..", ".......", ".......", "......."],
			Relic(bonus, On(TriggerEvent.Exploded, TriggerAction.GainAp)));

		var events = fight.CastAt(StrikeSlot, 2, 3);

		Assert.Equal(2, events.OfType<Exploded>().Count());
		Assert.Single(events.OfType<Gained>());
		Assert.Single(events.OfType<Grew>());
		Assert.Equal(2, fight.TurnMult);
		Assert.Equal(9_954, fight.At(4, 2).Hp);
		Assert.Equal(9_954, fight.At(4, 3).Hp);
	}

	[Fact]
	public void A_swap_predicts_the_phase_with_the_enemy_at_the_old_hero_position()
	{
		var fight = Make([".......", "...L...", ".......", ".......", ".......", "..BH...", "......."]);
		var target = new Cell(3, 1);
		Assert.Equal(12, fight.Danger(fight.Hero));
		Assert.Equal(0, fight.Danger(target));

		var version = fight.Version;
		var enemy = fight.UnitAt(target);
		Assert.NotNull(enemy);
		var preview = fight.Preview(SwapSlot, target);
		var loss = preview.LandingDanger;
		Assert.Equal(fight.DangerAfterCast(SwapSlot, target), loss);
		Assert.Equal(fight.ActionPoints - Swap.Cost, preview.RemainingAp);

		Assert.Equal(5, loss);
		Assert.Equal(version, fight.Version);
		Assert.Equal(6, fight.ActionPoints);
		Assert.Equal(new Cell(3, 5), fight.Hero);
		fight.Cast(SwapSlot, target);
		Assert.Equal(target, fight.Hero);
		Assert.Same(enemy, fight.UnitAt(new Cell(3, 5)));
		fight.EndTurn();
		Assert.Equal(60 - loss, fight.Hp);
	}

	[Fact]
	public void The_last_kill_leaves_no_enemy_phase_to_predict()
	{
		var fight = Make([".......", ".......", ".......", ".OHW...", ".......", ".......", "......."]);
		Assert.Equal(8, fight.Danger(fight.Hero));
		Assert.Equal(0, fight.DangerAfterCast(StrikeSlot, new Cell(3, 3)));
		Assert.Equal(FightStatus.Playing, fight.Status);

		fight.CastAt(StrikeSlot, 3, 3);
		Assert.Equal((FightStatus.Won, 60), (fight.Status, fight.Hp));
		Assert.True(fight.At(1, 3).IsObject);
	}

	[Fact]
	public void An_order_is_for_this_fight_and_this_position_only()
	{
		var fight = Make([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);
		var cast = FightIntent.TryCreate(fight, StrikeSlot, new Cell(3, 2))!;
		var walk = FightIntent.TryCreate(fight, null, new Cell(4, 3))!;
		Assert.True(cast.CanPlay(fight));
		Assert.True(walk.CanPlay(fight));
		Assert.False(cast.CanPlay(fight.Clone()));
		Assert.Equal((6, 3), (fight.ActionPoints, fight.MovementPoints));

		fight.Move(walk.Target);
		fight.Undo();
		Assert.False(walk.CanPlay(fight));
		Assert.False(cast.CanPlay(fight));
		var fresh = FightIntent.TryCreate(fight, StrikeSlot, cast.Target)!;
		fight.EndTurn();
		Assert.False(fresh.CanPlay(fight));
	}

	[Fact]
	public void A_new_order_accounts_for_charges_and_points_already_spent()
	{
		var fight = Make([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);
		var target = new Cell(3, 2);
		fight.Cast(StrikeSlot, target);
		fight.Cast(StrikeSlot, target);
		Assert.False(fight.CanCast(StrikeSlot));
		Assert.Equal(4, fight.ActionPoints);
		Assert.Null(FightIntent.TryCreate(fight, StrikeSlot, target));
		Assert.NotNull(FightIntent.TryCreate(fight, JabSlot, target));
		fight.Cast(BleedSlot, fight.Hero);
		for (int i = 0; i < 3; i++)
			fight.Cast(JabSlot, target);
		Assert.False(fight.CanCast(JabSlot));
		Assert.Equal(0, fight.ActionPoints);
		Assert.Null(FightIntent.TryCreate(fight, JabSlot, target));
		Assert.NotNull(FightIntent.TryCreate(fight, null, new Cell(4, 3)));
	}

	[Fact]
	public void A_vacated_target_cannot_turn_a_cast_into_a_walk()
	{
		var fight = Make([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);
		var target = new Cell(3, 2);
		fight.Cast(BashSlot, target);
		Assert.Null(FightIntent.TryCreate(fight, StrikeSlot, target));
		Assert.NotNull(FightIntent.TryCreate(fight, null, target));
		Assert.Null(FightIntent.TryCreate(fight, BashSlot, new Cell(3, 1)));
		Assert.Null(FightIntent.TryCreate(fight, null, new Cell(6, 6)));
	}
}
