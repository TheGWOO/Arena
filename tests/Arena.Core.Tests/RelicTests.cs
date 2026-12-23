using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>The three shapes of modifier (docs/design/mechanics.md §4): numbers, triggers, rules.</summary>
public class RelicTests
{
	static readonly string[] Pair = [".......", ".......", "...M...", "...M...", "...H...", ".......", "......."];

	[Fact]
	public void A_number_adds_to_hits_with_its_tags_only()
	{
		var fight = Make(Pair, Relic(Number(EffectKind.Base, 8, Per.None, HitTag.Melee)));

		var hit = fight.CastAt(StrikeSlot, 3, 3).Hits()[0];
		var thrown = Make(["...M...", ".......", ".......", ".......", "...H...", ".......", "......."],
			Relic(Number(EffectKind.Base, 8, Per.None, HitTag.Melee))).CastAt(ThrowSlot, 3, 0).Hits()[0];

		Assert.Equal((18L, 10L), (hit.Base, thrown.Base));
	}

	[Fact]
	public void Each_hit_must_match_all_the_tags_of_a_bonus()
	{
		var bonus = Relic(Number(EffectKind.Base, 7, tags: HitTag.Spell | HitTag.Line | HitTag.Area | HitTag.Ranged));
		var pierce = Make(Pair, bonus).CastAt(PierceSlot, 3, 3).Hits();
		Assert.Equal([17L, 17L], pierce.Select(h => h.Base));

		// Ranged area, but no line. A spell's line of sight alone is not the line area.
		var burst = Make(Pair, bonus).CastAt(BurstSlot, 2, 3).Hits();
		Assert.Equal(10, Assert.Single(burst).Base);
	}

	[Fact]
	public void A_number_can_scale_with_distance()
	{
		var fight = Make(["...M...", ".......", ".......", ".......", "...H...", ".......", "......."],
			Relic(Number(EffectKind.Base, 3, Per.Distance, HitTag.Ranged)));

		Assert.Equal(22L, fight.CastAt(ThrowSlot, 3, 0).Hits()[0].Base);
	}

	[Fact]
	public void A_number_can_scale_with_missing_hp()
	{
		var fight = Make(Pair, Relic(Number(EffectKind.Mult, 1, Per.MissingHp)));
		fight.CastAt(BleedSlot, 3, 4);
		Assert.Equal(1L, fight.CastAt(StrikeSlot, 3, 3).Hits()[0].Mult);
		fight.CastAt(BleedSlot, 3, 4);
		Assert.Equal(2L, fight.CastAt(StrikeSlot, 3, 3).Hits()[0].Mult);
	}

	[Fact]
	public void A_stat_trade_changes_the_hero()
	{
		var fight = Make(Pair, Relic(StatTrade(Stat.ActionPoints, 1), StatTrade(Stat.MaxHp, -10)));

		Assert.Equal((7, 50, 50), (fight.ActionPoints, fight.MaxHp, fight.Hp));
	}

	[Theory]
	[InlineData(false, 1)]
	[InlineData(true, 2)]
	public void A_collision_previews_its_own_raise_apart_from_other_modifiers(bool wall, int expected)
	{
		var onCast = On(TriggerEvent.Cast, TriggerAction.AddMult, 3);
		var fight = Make(Pair, wall ? Relic(onCast, Rule(EffectKind.CollisionFigure, 15)) : Relic(onCast));
		var preview = fight.Preview(ShoveSlot, new Cell(3, 3));
		Assert.Equal(expected, preview.FigureGain(Figure.Collision));
		var events = fight.CastAt(ShoveSlot, 3, 3);
		Assert.Equal(expected, events.OfType<MultRaised>().Single(m => m.Source == Figure.Collision).By);
	}

	[Fact]
	public void The_collision_figure_rule_turns_collisions_into_multiplied_hits()
	{
		var fight = Make(Pair, Relic(Rule(EffectKind.CollisionFigure, 15)));

		var collision = fight.CastAt(ShoveSlot, 3, 3).Hits().First(h => h.Kind == HitKind.Impact);

		Assert.Equal((30L, 3L), (collision.Base, collision.Mult));
		Assert.Equal([Figure.Collision], collision.Figures);
	}

	[Fact]
	public void A_kill_can_give_ap_and_leave_a_rock()
	{
		var fight = Make([".......", ".......", "...W...", "...H...", "M......", ".......", "......."],
			Relic(On(TriggerEvent.Killed, TriggerAction.GainAp, 2), On(TriggerEvent.Killed, TriggerAction.PlaceRock)));
		var target = new Cell(3, 2);
		var before = fight.ActionPoints;
		var preview = fight.Preview(StrikeSlot, target);
		Assert.Equal(before, fight.ActionPoints);
		Assert.NotNull(fight.UnitAt(target));
		Assert.Equal(before - Strike.Cost + 2, preview.RemainingAp);

		fight.Cast(StrikeSlot, target);

		Assert.Equal(preview.RemainingAp, fight.ActionPoints);
		Assert.True(fight.IsRock(new Cell(3, 2)));
	}

	[Fact]
	public void A_fall_counts_as_a_kill_but_cannot_leave_a_rock_in_the_hole()
	{
		var fight = Make([".......", ".......", ".......", ".HM_..M", ".......", ".......", "......."],
			Relic(On(TriggerEvent.Killed, TriggerAction.GainAp, 2), On(TriggerEvent.Killed, TriggerAction.PlaceRock)));
		var hole = new Cell(3, 3);
		var ap = fight.ActionPoints;
		var events = fight.CastAt(ShoveSlot, 2, 3);

		Assert.Equal(ap - Shove.Cost + 2, fight.ActionPoints);
		Assert.True(fight.IsHole(hole));
		Assert.False(fight.IsRock(hole));
		Assert.Empty(events.OfType<Placed>());
		Assert.True(fight.HasLineOfSight(fight.Hero, new Cell(6, 3)));
	}

	[Fact]
	public void A_teleport_can_give_mp()
	{
		var fight = Make(Pair, Relic(On(TriggerEvent.Teleported, TriggerAction.GainMp)));

		fight.CastAt(BlinkSlot, 5, 4);

		Assert.Equal(new Cell(5, 4), fight.Hero);
		Assert.Equal(4, fight.MovementPoints);
	}

	[Fact]
	public void A_times_mult_multiplies_the_hits_with_its_tags()
	{
		var fight = Make([".......", "...H...", "...M...", ".......", ".......", ".......", "......."],
			Relic(Number(EffectKind.Times, 2, Per.None, HitTag.Back)));
		fight.At(3, 2).Facing = Direction.Down;

		Assert.Equal(4L, fight.CastAt(StrikeSlot, 3, 2).Hits()[0].Mult);
	}

	[Fact]
	public void A_trigger_can_raise_the_turns_mult_on_each_cast()
	{
		var relic = Relic(On(TriggerEvent.Cast, TriggerAction.AddMult)) with { Id = "cadence" };
		var fight = Make(Pair, relic);

		var first = fight.CastAt(StrikeSlot, 3, 3);
		Assert.Equal(relic.Id, Assert.Single(first.OfType<MultRaised>()).RelicId);
		var second = fight.CastAt(StrikeSlot, 3, 3).Hits()[0];

		Assert.Equal(3L, second.Mult);
	}

	[Fact]
	public void A_kill_from_behind_can_refund_ap()
	{
		var fight = Make([".......", "...H...", "...W...", ".......", ".......", ".......", "...M..."],
			Relic(On(TriggerEvent.KilledFromBehind, TriggerAction.GainAp, 2)));
		fight.At(3, 2).Facing = Direction.Down;

		fight.CastAt(StrikeSlot, 3, 2);

		Assert.Equal(7, fight.ActionPoints);
	}

	[Fact]
	public void A_pushed_unit_can_turn_its_back_to_the_hero()
	{
		var fight = Make([".......", ".......", ".......", "...M...", "...H...", ".......", "......."],
			Relic(Rule(EffectKind.PushTurns, 1)));

		fight.CastAt(ShoveSlot, 3, 3);

		Assert.True(fight.IsBehind(fight.At(3, 1)));
	}

	[Fact]
	public void Range_can_be_a_stat()
	{
		var fight = Make(["...M...", ".......", ".......", ".......", ".......", ".......", "...H..."],
			Relic(StatTrade(Stat.Range, 2)));

		Assert.Contains(new Cell(3, 0), fight.CastTargets(ThrowSlot));
	}

	[Fact]
	public void A_kill_can_heal_the_hero()
	{
		var fight = Make([".......", ".......", "...W...", "...H...", "M......", ".......", "......."],
			Relic(On(TriggerEvent.Killed, TriggerAction.Heal, 3)));
		fight.CastAt(BleedSlot, 3, 3);

		fight.CastAt(StrikeSlot, 3, 2);

		Assert.Equal(57, fight.Hp);
	}
}
