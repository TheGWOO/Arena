using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class SignatureTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());
	static readonly HeroDef Mask = Shipped.Heroes.Single(h => h.Id == "bretteur");
	static readonly HeroDef Silence = Shipped.Heroes.Single(h => h.Id == "rodeur");

	// Worked examples in signature-plays.md and chain-reactions.md use the real boards at their stage scale.
	internal static Fight ShippedFight(string board, string heroId, string[]? extra = null, params string[] relics)
	{
		var hero = Shipped.Heroes.Single(h => h.Id == heroId);
		var stage = Shipped.Run.Stages.Single(s => s.Steps.Any(doors => doors.Contains(board)));
		var bar = hero.Bar.Concat(extra ?? []).Select(id => Shipped.Spells[id]).ToList();
		var loadout = new Loadout(hero, bar, relics.Select(id => Shipped.Relics[id]).ToList(), hero.Hp);
		return Fight.Start(Shipped, Shipped.Tableau(board), loadout, new Scale(stage.HpPercent, stage.DamagePercent));
	}

	static readonly SpellDef Mark = Throw with
	{
		Base = 0, RangeMin = 1, RangeMax = 6, Uses = 2, LineOfSight = false, Status = SpellStatus.Prey,
	};

	// Smaller tests pin a single rule independently of the shipped enemy stats.
	static Fight Scene(HeroDef hero, string[] layout, params RelicDef[] relics)
	{
		var bar = new[] { Strike, Throw with { Uses = 2 }, Mark };
		return Fight.Start(TestFights.Content(), new TableauDef("test", layout), new Loadout(hero, bar, relics, hero.Hp));
	}

	[Fact]
	public void The_traits_read_the_attack_even_after_a_forge_upgrade()
	{
		Assert.True(Mask.Supports(Strike with { Effect = SpellEffect.Drain }));
		Assert.False(Mask.Supports(Shove));
		Assert.False(Mask.Supports(Whirl));
		Assert.True(Silence.Supports(Throw));
		Assert.False(Silence.Supports(Strike));
		Assert.False(Silence.Supports(Burst));
		Assert.False(Silence.Supports(Mark));
		Assert.True(Mask.Supports(Strike with { Base = 12 }));
		Assert.False(Silence.Supports(Throw with { Delay = true }));
	}

	[Fact]
	public void A_range_trade_can_leave_no_ranged_strike_even_with_a_mark()
	{
		var shot = Throw with { RangeMin = 1, RangeMax = 2 };
		var kit = new Loadout(Silence, [shot, Mark], [Relic(StatTrade(Stat.Range, -1))], 50);
		var fight = Fight.Start(Shipped, Shipped.Tableau("s1a"), kit);
		Assert.Equal(1, fight.Bar[0].RangeMax);
		Assert.False(fight.CanRicochet(fight.Bar[0]));
		Assert.False(kit.CanUseSignature(fight.Rules));
	}

	[Fact]
	public void A_long_shot_works_without_a_mark_but_a_prey_only_spell_does_not()
	{
		var rules = Rules();
		var preyOnly = Throw with { Aim = Aim.Prey };
		Assert.True(Mask.CanUseSignature([Strike], rules));
		Assert.False(Mask.CanUseSignature([Shove, Throw], rules));
		Assert.True(Silence.CanUseSignature([Throw], rules));
		Assert.False(Silence.CanUseSignature([Throw with { RangeMax = 3 }], rules));
		Assert.True(Silence.CanUseSignature([Throw with { RangeMax = 3 }], rules, 1));
		Assert.True(Silence.CanUseSignature([Bolt], rules));
		Assert.False(Silence.CanUseSignature([Mark], rules));
		Assert.False(Silence.CanUseSignature([preyOnly], rules));
		Assert.True(Silence.CanUseSignature([preyOnly, Mark], rules));
		Assert.True(Silence.CanUseSignature([Hook with { Base = 4, Status = SpellStatus.Prey }], rules));
	}

	[Fact]
	public void The_two_aims_of_a_crossing_score_from_the_same_cell()
	{
		var f = ShippedFight("s1a", "bretteur");
		var brute = new Cell(2, 4);
		var landing = new Cell(2, 3);
		f.Move(new Cell(2, 5));

		Assert.Contains(brute, f.CastTargets(0));
		Assert.Contains(landing, f.CastTargets(0));
		Assert.Contains((landing, true), f.RangeCells(0));
		Assert.Equal(brute, f.CrossingTarget(0, landing));
		Assert.Null(f.CrossingTarget(1, landing));
		Assert.Equal([brute], f.AreaOf(0, landing));
		var order = FightIntent.TryCreate(f, 0, landing)!;
		Assert.Equal(brute, order.Crossing);
		Assert.Null(FightIntent.TryCreate(f, 0, brute)!.Crossing);
		var preview = f.Preview(0, landing);
		Assert.True(preview.Crossing);
		Assert.Equal(landing, preview.HeroTo);
		Assert.Equal(brute, Assert.Single(preview.Hits).Cell);
		Assert.Equal(AttackSide.Front, preview.Hits[0].Side);
		Assert.Null(f.Preview(0, brute).HeroTo);
		Assert.True(f.TraitReady);

		var cast = f.Cast(0, landing);
		Assert.False(order.CanPlay(f));
		Assert.Equal(AttackSide.Back, Assert.Single(f.Preview(0, brute).Hits).Side);
		Assert.Equal(brute, Assert.Single(cast.OfType<SpellCast>()).Target);
		Assert.Equal(8, Assert.Single(cast.Hits()).Damage);
		Assert.True(Assert.Single(cast.OfType<HeroMoved>()).Crossing);
		Assert.Equal(landing, f.Hero);
		Assert.Equal((4, 1), (f.ActionPoints, f.MovementPoints));
		Assert.False(f.CanUndo);
		Assert.False(f.Clone().TraitReady);
		Assert.False(f.CanCastAt(0, new Cell(2, 5)));
		Assert.Equal(16, Assert.Single(f.Cast(0, brute).Hits()).Damage);
		Assert.Equal(24, Assert.Single(f.Cast(0, brute).Hits()).Damage);
		Assert.Null(f.UnitAt(brute));
		f.EndTurn();
		Assert.True(f.TraitReady);
	}

	[Theory]
	[InlineData(".HM#...")]
	[InlineData(".HMX...")]
	[InlineData(".HM_...")]
	[InlineData(".HMM...")]
	[InlineData(".HK....")]
	[InlineData(".HO....")]
	public void An_object_or_a_blocked_landing_leaves_the_ordinary_aim(string row)
	{
		var f = Scene(Mask, [".......", ".......", ".......", row, ".......", ".......", "......."]);
		Assert.Equal([new Cell(2, 3)], f.CastTargets(0));
		Assert.False(f.CanCastAt(0, new Cell(3, 3)));
		Assert.Throws<InvalidOperationException>(() => f.CastAt(0, 3, 3));
		f.CastAt(0, 2, 3);
		Assert.True(f.TraitReady);
	}

	[Theory]
	[InlineData(".HG....", true)]
	[InlineData(".HW....", false)]
	public void A_guarded_hit_or_a_kill_still_crosses_without_a_teleport(string row, bool guarded)
	{
		var f = Scene(Mask, [".......", ".......", ".......", row, ".......", ".......", "......."],
			Relic(On(TriggerEvent.Teleported, TriggerAction.GainMp)));
		var events = f.CastAt(0, 3, 3);
		Assert.Equal(guarded ? Protection.Guard : Protection.None, Assert.Single(events.Hits()).Protection);
		Assert.Equal(guarded, f.UnitAt(new Cell(2, 3)) is not null);
		Assert.Empty(events.OfType<Gained>());
		Assert.Equal(new Cell(3, 3), f.Hero);
	}

	[Fact]
	public void Breaking_the_opening_crate_makes_an_exit_but_staying_can_kill_the_thrower()
	{
		var f = ShippedFight("s1a", "bretteur");
		f.Move(new Cell(3, 4));
		var exit = new Cell(1, 4);
		Assert.False(f.CanCastAt(0, exit));
		Assert.Contains(f.CastAt(1, 2, 4).Hits(), h => h.Kind == HitKind.Impact);
		Assert.True(f.CanCastAt(0, exit));
		var through = f.Clone();
		var crossing = Assert.Single(through.Cast(0, exit).Hits());
		Assert.Equal(exit, through.Hero);
		Assert.Equal(crossing.Damage, Assert.Single(f.CastAt(0, 2, 4).Hits()).Damage);
		f.CastAt(2, 3, 1);
		Assert.Null(f.UnitAt(new Cell(3, 1)));
		Assert.Equal(new Cell(2, 4), Assert.Single(f.Enemies).Cell);
	}

	[Fact]
	public void Silence_can_ricochet_on_the_opening_board_without_pulling_or_spending_a_mark()
	{
		var f = ShippedFight("s1a", "rodeur");
		var far = new Cell(3, 1);
		var near = new Cell(2, 4);
		var preview = f.Preview(2, far);
		Assert.Equal(new Ricochet(far, near, false), preview.Ricochet);
		Assert.Equal(AttackSide.Back, preview.Hits[1].Side);
		Assert.Equal(3, preview.RemainingAp);
		Assert.True(f.TraitReady);
		var events = f.Cast(2, far);
		Assert.Equal(preview.Ricochet, Assert.Single(events.OfType<Ricochet>()));
		Assert.Equal([12L, 6L], events.Hits().Select(hit => hit.Base));
		Assert.Equal([12L, 12L], events.Hits().Select(hit => hit.Damage));
		Assert.Empty(events.OfType<UnitMoved>());
		Assert.Empty(events.OfType<StatusApplied>());
		Assert.All(f.Enemies, enemy => Assert.False(enemy.Prey));
		Assert.Equal((3, 4, 24L), (f.ActionPoints, f.MovementPoints, f.TurnTotal));
		Assert.False(f.TraitReady);
		Assert.Empty(f.Cast(2, far).OfType<Ricochet>());
	}

	[Fact]
	public void Marking_at_range_keeps_the_full_base_on_a_distant_return_even_after_a_kill()
	{
		var f = Scene(Silence, [".......", ".......", "...W...", ".......", "..M....", ".......", "...H..."]);
		f.CastAt(2, 3, 2);
		var events = f.CastAt(1, 3, 2);
		Assert.Single(events.OfType<UnitDefeated>());
		Assert.Equal(new Cell(2, 4), Assert.Single(events.OfType<Ricochet>()).To);
		Assert.Equal([10L, 10L], events.Hits().Select(hit => hit.Base));
		Assert.False(f.At(2, 4).Prey);
	}

	[Fact]
	public void Only_a_visible_back_is_eligible_for_the_long_shot_and_ties_use_reading_order()
	{
		string[] layout = [".......", ".......", "...M...", ".......", "..M.M..", ".......", "...H..."];
		var at = new Cell(3, 2);
		var open = Scene(Silence, layout);
		Assert.Equal(new Cell(2, 4), open.Preview(1, at).Ricochet!.To);
		layout[3] = "..#....";
		Assert.Equal(new Cell(4, 4), Scene(Silence, layout).Preview(1, at).Ricochet!.To);
		layout[3] = "..#.#..";
		var blocked = Scene(Silence, layout);
		Assert.Empty(blocked.Cast(1, at).OfType<Ricochet>());
		Assert.True(blocked.TraitReady);
		var flank = Scene(Silence, [".......", ".......", ".......", "..MM...", ".......", ".......", "...H..."]);
		Assert.Empty(flank.CastAt(1, 2, 3).OfType<Ricochet>());
		Assert.True(flank.TraitReady);
	}

	[Fact]
	public void A_close_shot_needs_prey_and_a_long_shot_never_turns_a_barrel_into_a_free_bounce()
	{
		var f = Scene(Silence, [".......", ".......", ".......", "...M...", "..M....", ".......", "...H..."]);
		Assert.Empty(f.CastAt(1, 3, 3).OfType<Ricochet>());
		Assert.True(f.TraitReady);
		f.CastAt(2, 3, 3);
		Assert.Single(f.CastAt(1, 3, 3).OfType<Ricochet>());
		var barrel = Scene(Silence, [".......", ".......", "...K...", ".......", "..M....", ".......", "...H..."]);
		Assert.Empty(barrel.CastAt(1, 3, 2).OfType<Ricochet>());
		Assert.True(barrel.TraitReady);
		var mask = ShippedFight("s1a", "bretteur");
		Assert.Empty(mask.CastAt(2, 3, 1).OfType<Ricochet>());
	}

	[Fact]
	public void The_mark_applies_to_one_hit_the_rebound_raises_the_turn()
	{
		var f = ShippedFight("s1a", "rodeur");
		var mark = f.CastAt(1, 3, 1);
		Assert.Empty(mark.OfType<Ricochet>());
		Assert.Equal(4, Assert.Single(mark.Hits()).Damage);
		var target = new Cell(3, 3);
		Assert.Null(FightIntent.TryCreate(f, 2, new Cell(3, 1)));
		var order = FightIntent.TryCreate(f, 2, target)!;
		var preview = f.Preview(2, target);
		Assert.Equal(AttackSide.Front, preview.Hits[0].Side);
		Assert.Equal(AttackSide.Back, preview.Hits[1].Side);
		Assert.NotEqual(AttackSide.Back, f.At(2, 4).SideFrom(f.Hero));
		Assert.Equal(4, f.ActionPoints);
		Assert.True(order.CanPlay(f));
		Assert.True(preview.Hits[0].Prey);
		Assert.False(preview.Hits[1].Prey);
		Assert.True(f.TraitReady);

		var events = f.Cast(order.Slot!.Value, order.Target);
		Assert.False(order.CanPlay(f));
		Assert.Equal(preview.RemainingAp, f.ActionPoints);
		Assert.Equal(new Ricochet(target, new Cell(2, 4), false), preview.Ricochet);
		Assert.Equal(preview.Ricochet, Assert.Single(events.OfType<Ricochet>()));
		Assert.Equal([24L, 24L], events.Hits().Select(h => h.Damage));
		Assert.True(events.Hits()[0].Prey);
		Assert.Equal([Figure.Dos], events.Hits()[1].Figures);
		Assert.Equal(2, f.TurnMult);
		Assert.Equal((1, 4, 1), (f.ActionPoints, f.MovementPoints, f.UsesThisTurn(2)));
		Assert.Equal([5L, 22L], f.Enemies.Select(e => e.Hp));
		Assert.False(f.TraitReady);
	}

	[Fact]
	public void A_fatal_hit_bounces_to_the_first_enemy_even_before_a_barrel_in_reading_order()
	{
		var f = Scene(Silence, [".......", ".......", "..KM...", ".H.WM..", ".......", ".......", "......."],
			Relic(Number(EffectKind.Base, 3, Per.Distance, HitTag.Ranged), On(TriggerEvent.Cast, TriggerAction.GainMp)));
		f.CastAt(2, 3, 3);
		var events = f.CastAt(1, 3, 3);
		Assert.Single(events.OfType<UnitDefeated>());
		Assert.Single(events.OfType<Gained>());
		Assert.Equal(new Cell(3, 2), Assert.Single(events.OfType<Ricochet>()).To);
		Assert.Equal([16L, 13L], events.Hits().Select(h => h.Base));
		Assert.True(f.At(2, 2).IsObject);
	}

	[Theory]
	[InlineData(".H.GM..", Protection.Guard, true)]
	[InlineData(".H.SM..", Protection.Shell, true)]
	[InlineData(".H.M...", Protection.None, false)]
	public void A_reduced_hit_still_bounces_if_it_has_a_neighbour(string row, Protection protection, bool bounces)
	{
		var f = Scene(Silence, [".......", ".......", ".......", row, ".......", ".......", "......."]);
		f.CastAt(2, 3, 3);
		var events = f.CastAt(1, 3, 3);
		Assert.Equal(protection, events.Hits()[0].Protection);
		Assert.Equal(bounces, events.OfType<Ricochet>().Any());
		Assert.Equal(!bounces, f.TraitReady);
	}

	[Fact]
	public void The_prey_marks_a_single_bounce_per_turn_and_does_not_copy_the_mark()
	{
		var f = Scene(Silence, [".......", ".......", ".......", ".H.MM..", ".......", ".......", "......."]);
		f.CastAt(2, 3, 3);
		Assert.Single(f.CastAt(1, 3, 3).OfType<Ricochet>());
		Assert.Empty(f.CastAt(1, 3, 3).OfType<Ricochet>());
		Assert.False(f.At(4, 3).Prey);
		f.EndTurn();
		Assert.Single(f.CastAt(1, 3, 3).OfType<Ricochet>());
	}

	[Fact]
	public void A_moved_neighbour_is_not_retargeted_even_if_another_is_available()
	{
		var f = Scene(Silence, [".......", ".......", ".......", ".H.MM..", "...M...", ".......", "......."],
			Relic(Rule(EffectKind.RangedPush, 1), On(TriggerEvent.Collided, TriggerAction.PushOn)));
		f.CastAt(2, 3, 3);
		var preview = f.Preview(1, new Cell(3, 3));
		var events = f.CastAt(1, 3, 3);
		Assert.True(Assert.Single(events.OfType<Ricochet>()).Missed);
		Assert.Equal(preview.Ricochet, Assert.Single(events.OfType<Ricochet>()));
		Assert.Single(events.Hits(), h => h.Kind == HitKind.Spell);
		Assert.False(f.TraitReady);
	}

	[Fact]
	public void The_second_push_uses_the_original_impact_and_the_vertical_tie_break()
	{
		var f = ShippedFight("s1a", "rodeur", ["rempart"], "recul");
		f.CastAt(3, 2, 5);
		f.CastAt(1, 3, 1);
		var events = f.CastAt(2, 3, 3);
		Assert.Equal(new Cell(3, 3), Assert.Single(events.OfType<Ricochet>()).From);
		Assert.Equal([24L, 24L, 15L], events.Hits().Select(h => h.Damage));
		Assert.Equal(5, f.At(3, 2).Hp);
		Assert.Equal(7, f.At(2, 4).Hp);
	}

	[Fact]
	public void A_rebound_into_a_barrel_forecasts_the_heros_exposure_even_when_the_prey_dies()
	{
		var f = Scene(Silence, [".......", ".......", ".......", ".HKW...", ".......", ".......", "......."]);
		f.CastAt(2, 3, 3);
		var preview = f.Preview(1, new Cell(3, 3));
		Assert.Equal(8, preview.SelfDamage);
		Assert.Equal([new Cell(2, 3)], preview.BlastCentres);
		Assert.Equal(50, f.Hp);
		f.CastAt(1, 3, 3);
		Assert.Equal(42, f.Hp);
	}

	[Fact]
	public void A_secondary_shot_can_roll_a_barrel_from_the_preys_cell()
	{
		var f = Scene(Silence, [".......", ".......", "...K...", ".H.M...", ".......", ".......", "......."],
			Relic(Rule(EffectKind.RangedPush, 1)));
		f.CastAt(2, 3, 3);
		var preview = f.Preview(1, new Cell(3, 3));
		Assert.Equal([new Cell(3, 1)], preview.BlastCentres);
		var events = f.CastAt(1, 3, 3);
		Assert.Equal(new Cell(3, 1), Assert.Single(events.OfType<Exploded>()).Cell);
		Assert.Equal([new Cell(4, 3), new(3, 1)], events.OfType<UnitMoved>().Select(e => e.To));
	}

	[Theory]
	[InlineData("..G....")]
	[InlineData("..S....")]
	public void The_rebound_can_get_behind_a_guard_or_an_unopened_shell(string row)
	{
		var f = Scene(Silence, [".......", ".......", ".......", "...M...", row, ".......", "...H..."]);
		f.CastAt(2, 3, 3);
		var hit = f.CastAt(1, 3, 3).Hits()[1];
		Assert.Equal(Protection.None, hit.Protection);
		Assert.Equal([Figure.Dos], hit.Figures);
		Assert.Equal(20, hit.Damage);
	}

	[Fact]
	public void A_ranged_push_rolls_a_barrel_before_the_hit_but_a_fall_defuses_it()
	{
		var f = Scene(Silence, [".......", ".......", ".......", ".H.K_M.", ".......", ".......", "......."],
			Relic(Rule(EffectKind.RangedPush, 1)));
		var events = f.CastAt(1, 3, 3);
		Assert.Empty(events.OfType<Exploded>());
		Assert.Single(events.OfType<UnitFell>());
	}

	[SimFact]
	public void Two_shots_can_link_three_blasts_and_a_collision_on_the_scarab()
	{
		var f = ShippedFight("boss2", "rodeur", [], "recul", "elan");
		f.Move(new Cell(2, 6));
		var preview = f.Preview(2, new Cell(3, 5));
		Assert.Equal(new Cell(3, 3), Assert.Single(preview.Pushes).To);
		Assert.Equal(0, preview.SelfDamage);
		var first = f.CastAt(2, 3, 5);
		Assert.Equal(preview.BlastCentres, first.OfType<Exploded>().Select(e => e.Cell));
		Assert.Equal(f.At(3, 2).MaxHp - 180, f.At(3, 2).Hp);
		f.CastAt(2, 3, 2);
		Assert.Equal(f.At(3, 1).MaxHp - 253, f.At(3, 1).Hp);
		Assert.Equal(f.At(3, 0).MaxHp - 25, f.At(3, 0).Hp);
		Assert.Equal(50, f.Hp);
		Assert.Equal(253 + 25, f.TurnTotal);
	}

	[Fact]
	public void Hitting_only_an_object_does_not_inflate_the_score_or_set_a_record()
	{
		var f = Scene(Silence, [".......", ".......", ".......", ".H.K.M.", ".......", ".......", "......."]);
		var hit = Assert.Single(f.CastAt(1, 3, 3).Hits());
		Assert.Equal(10, hit.Damage);
		Assert.Equal(0, hit.Total);
		Assert.Equal(0, f.TurnTotal);
		Assert.Equal(0, f.BestTurn);
	}
}
