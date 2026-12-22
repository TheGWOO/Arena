using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>The phase 4 pool's verbs and rules (docs/design/pool.md).</summary>
public class PoolTests
{
	static SpellDef Spell(string id, SpellEffect effect, int @base = 0, int amount = 0, int min = 0, int max = 0,
		Aim aim = Aim.Cell, int mult = 0, SpellStatus status = SpellStatus.None, bool delay = false, Area area = Area.Cell, int uses = 1) =>
		new(id, id, 1, uses, min, max, Pattern.Any, false, aim, area, @base, effect, amount, false, [], "", Mult: mult,
			Status: status, Delay: delay);

	static readonly SpellDef Detonate = Spell("detonate", SpellEffect.Detonate);
	static readonly SpellDef Burst = Spell("burst", SpellEffect.Burst, min: 1, max: 4, aim: Aim.Rock);
	static readonly SpellDef Drain = Spell("drain", SpellEffect.Drain, @base: 10, amount: 4, min: 1, max: 1, aim: Aim.Unit);
	static readonly SpellDef Rage = Spell("rage", SpellEffect.Rage, amount: 8, mult: 2);
	static readonly SpellDef Mark = Spell("mark", SpellEffect.None, min: 1, max: 6, aim: Aim.Unit, status: SpellStatus.Prey, uses: 2);
	static readonly SpellDef Slow = Spell("slow", SpellEffect.None, @base: 5, min: 1, max: 4, aim: Aim.Unit, status: SpellStatus.Slowed);
	static readonly SpellDef Hunt = Spell("hunt", SpellEffect.None, @base: 10, min: 1, max: 7, aim: Aim.Prey);
	static readonly SpellDef Knell = Spell("knell", SpellEffect.None, @base: 10, min: 1, max: 4, delay: true, area: Area.Cross);
	static readonly SpellDef Rewind = Spell("rewind", SpellEffect.Rewind);
	static readonly SpellDef Firecracker = Spell("firecracker", SpellEffect.Burst, min: 1, max: 4, aim: Aim.Empty);

	// After the test bar, so its slots keep their numbers.
	static readonly SpellDef[] Extra = [Detonate, Burst, Drain, Rage, Mark, Slow, Hunt, Knell, Rewind, Firecracker];
	const int DetonateSlot = 16, BurstSlot = 17, DrainSlot = 18, RageSlot = 19, MarkSlot = 20, SlowSlot = 21, HuntSlot = 22,
		KnellSlot = 23, RewindSlot = 24, FirecrackerSlot = 25;

	static RelicEffect Kind(EffectKind kind, int amount = 0) => Rule(kind, amount);

	static Fight MakePool(string[] layout, params RelicDef[] relics)
	{
		var content = TestFights.Content();
		var loadout = new Loadout(content.Heroes[0], [.. All, .. Extra], relics, 60);
		return Fight.Start(content, new TableauDef("pool", layout), loadout);
	}

	[Fact]
	public void Detonating_explodes_every_bomb_now_in_the_order_laid()
	{
		var fight = MakePool(["......M", ".O.....", ".......", "...H...", ".......", ".....O.", "......."]);

		var events = fight.CastAt(DetonateSlot, 3, 3);

		Assert.Equal(2, events.OfType<Exploded>().Count());
		Assert.True(events.OfType<Exploded>().First().UnitId < events.OfType<Exploded>().Last().UnitId);
		// Neither bomb reaches the enemy.
		Assert.Equal(1L, fight.TurnMult);
		Assert.DoesNotContain(fight.Units, u => u.Def.Id == GameContent.BombId);
	}

	[Fact]
	public void Detonating_needs_a_bomb()
	{
		var fight = MakePool([".......", ".......", ".......", "...H...", ".......", ".......", "...M..."]);

		Assert.False(fight.CanCast(DetonateSlot));
	}

	[Fact]
	public void A_burst_aims_at_a_rock_and_turns_it_into_an_explosion()
	{
		var fight = MakePool([".......", ".......", "..M....", "..#H...", ".......", ".......", "......."]);

		Assert.Equal([new Cell(2, 3)], fight.CastTargets(BurstSlot));
		var events = fight.CastAt(BurstSlot, 2, 3);

		Assert.False(fight.IsRock(new Cell(2, 3)));
		Assert.Single(events.OfType<RockBurst>());
		var hit = Assert.Single(events.Hits());
		Assert.Equal((HitKind.Explosion, 20L, 2L), (hit.Kind, hit.Base, hit.Mult));
		Assert.Equal(52, fight.Hp);
	}

	[Fact]
	public void A_burst_on_an_empty_cell_explodes_there()
	{
		var fight = MakePool([".......", ".......", "..M....", "...H...", ".......", ".......", "......."]);

		Assert.DoesNotContain(new Cell(2, 2), fight.CastTargets(FirecrackerSlot));
		var events = fight.CastAt(FirecrackerSlot, 1, 2);

		Assert.Empty(events.OfType<RockBurst>());
		var hit = Assert.Single(events.Hits());
		Assert.Equal((HitKind.Explosion, 20L, 2L), (hit.Kind, hit.Base, hit.Mult));
		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void A_crate_is_no_rock_to_burst()
	{
		var fight = MakePool([".......", ".......", "..M....", "..XH#..", ".......", ".......", "......."]);

		Assert.Equal([new Cell(4, 3)], fight.CastTargets(BurstSlot));
	}

	[Fact]
	public void A_drain_heals_the_hero_for_each_enemy_it_hits()
	{
		var fight = MakePool([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);
		fight.CastAt(BleedSlot, 3, 3);

		fight.CastAt(DrainSlot, 3, 2);

		Assert.Equal(58, fight.Hp);
	}

	[Fact]
	public void Rage_pays_hp_for_the_turn_mult()
	{
		var fight = MakePool([".......", ".......", "...M...", "...H...", ".......", ".......", "......."]);

		fight.CastAt(RageSlot, 3, 3);
		var hit = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.Equal((52, 3L), (fight.Hp, hit.Mult));
	}

	[Fact]
	public void Rage_is_never_cast_with_too_few_hp()
	{
		var content = TestFights.Content();
		var loadout = new Loadout(content.Heroes[0], [.. All, .. Extra], [], 8);
		var fight = Fight.Start(content, new TableauDef("pool", [".......", ".......", "...M...", "...H...", ".......", ".......", "......."]), loadout);

		Assert.False(fight.CanCast(RageSlot));
	}

	[Fact]
	public void The_blast_rule_pushes_an_explosions_orthogonal_neighbours_away()
	{
		var fight = MakePool([".......", ".......", "...M...", ".......", "...H...", ".......", "......."],
			Relic(Rule(EffectKind.BlastPush, 1)));
		fight.CastAt(BombSlot, 3, 3);

		fight.CastAt(StrikeSlot, 3, 3);

		Assert.NotNull(fight.UnitAt(new Cell(3, 1)));
	}

	[Fact]
	public void The_safe_rule_keeps_explosions_off_the_hero()
	{
		var fight = MakePool([".......", ".......", "...M...", ".......", "...H...", ".......", "......."],
			Relic(Rule(EffectKind.BlastSafe, 0)));
		fight.CastAt(BombSlot, 3, 3);

		fight.CastAt(StrikeSlot, 3, 3);

		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void The_recoil_rule_pushes_what_a_ranged_strike_hits()
	{
		var fight = MakePool(["...M...", ".......", "...M...", ".......", "...H...", ".......", "......."],
			Relic(Rule(EffectKind.RangedPush, 1)));

		var events = fight.CastAt(ThrowSlot, 3, 2);

		Assert.NotNull(fight.UnitAt(new Cell(3, 1)));
		Assert.Empty(events.OfType<Impact>());
		var melee = MakePool([".......", ".......", "...M...", "...H...", ".......", ".......", "......."],
			Relic(Rule(EffectKind.RangedPush, 1)));
		melee.CastAt(StrikeSlot, 3, 2);
		Assert.NotNull(melee.UnitAt(new Cell(3, 2)));
	}

	[Fact]
	public void A_number_can_scale_with_the_enemies_next_to_the_hero()
	{
		var fight = MakePool([".......", ".......", "...M...", "..MHM..", ".......", ".......", "......."],
			Relic(Number(EffectKind.Mult, 1, Per.AdjacentEnemies)));

		Assert.Equal(4L, fight.CastAt(StrikeSlot, 3, 2).Hits()[0].Mult);
	}

	[Fact]
	public void The_new_effects_form_their_figures_on_the_sheet()
	{
		Assert.Equal([Figure.Explosion], Detonate.Figures);
		Assert.Equal([Figure.Explosion], Burst.Figures);
		Assert.Equal([Figure.Dos], Drain.Figures);
	}

	static readonly string[] Two = ["...M...", ".......", ".......", "...H...", ".......", ".......", "...M..."];

	[Fact]
	public void Marking_makes_one_prey_and_its_spell_hits_get_the_prey_mult()
	{
		var fight = MakePool(Two);

		var events = fight.CastAt(MarkSlot, 3, 0);
		fight.CastAt(MarkSlot, 3, 6);

		Assert.Equal(SpellStatus.Prey, Assert.Single(events.OfType<StatusApplied>()).Status);
		Assert.Equal([fight.At(3, 6)], fight.Units.Where(u => u.Prey));
		Assert.Empty(events.Hits());
		Assert.Equal(2L, fight.CastAt(ThrowSlot, 3, 6).Hits()[0].Mult);
	}

	[Fact]
	public void A_relic_reads_the_prey_tag()
	{
		var fight = MakePool(Two, Relic(Number(EffectKind.Mult, 3, Per.None, "proie")));
		fight.CastAt(MarkSlot, 3, 0);

		Assert.Equal(5L, fight.CastAt(ThrowSlot, 3, 0).Hits()[0].Mult);
	}

	[Fact]
	public void A_spell_aimed_at_the_prey_targets_it_alone()
	{
		var fight = MakePool(Two);
		Assert.Empty(fight.CastTargets(HuntSlot));

		fight.CastAt(MarkSlot, 3, 6);

		Assert.Equal([new Cell(3, 6)], fight.CastTargets(HuntSlot));
	}

	[Fact]
	public void An_exposed_prey_is_struck_from_its_back_and_its_guard_never_blocks()
	{
		var fight = MakePool([".......", ".......", "...G...", "...H...", ".......", ".......", "......."], Relic(Kind(EffectKind.PreyExposed)));
		fight.CastAt(MarkSlot, 3, 2);

		var hit = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.Equal([Figure.Dos], hit.Figures);
		Assert.Equal(Protection.None, hit.Protection);
	}

	[Fact]
	public void The_prey_killed_fires_its_trigger_and_the_mark_can_pass_on()
	{
		var fight = MakePool([".......", ".......", "...W...", "...H...", ".......", ".M.....", "......M"],
			Relic(On(TriggerEvent.KilledPrey, TriggerAction.GainAp, 2), Kind(EffectKind.PreyPasses)));
		fight.CastAt(MarkSlot, 3, 2);
		var ap = fight.ActionPoints;

		fight.CastAt(StrikeSlot, 3, 2);

		Assert.Equal(ap - 1 + 2, fight.ActionPoints);
		Assert.True(fight.At(1, 5).Prey);
	}

	[Fact]
	public void A_slowed_enemy_stays_put_for_one_enemy_phase()
	{
		var fight = MakePool(["...B...", ".......", ".......", "...H...", ".......", ".......", "......."]);
		fight.CastAt(SlowSlot, 3, 0);

		fight.EndTurn();
		Assert.NotNull(fight.UnitAt(new Cell(3, 0)));
		Assert.False(fight.At(3, 0).Slowed);
		fight.EndTurn();
		Assert.Null(fight.UnitAt(new Cell(3, 0)));
	}

	[Fact]
	public void A_delayed_spell_lands_at_the_start_of_the_next_turn_in_its_mult()
	{
		var fight = MakePool(["...M...", ".......", "...M...", "...H...", ".......", ".......", "......."],
			Relic(Number(EffectKind.Base, 5, Per.None, "delayed")));

		var cast = fight.CastAt(KnellSlot, 3, 1);
		Assert.Empty(cast.Hits());
		Assert.Single(fight.Clone().Delayed);

		var events = fight.EndTurn();
		var hits = events.Hits().Where(h => h.HeroTurn).ToList();

		Assert.Single(events.OfType<DelayedLanded>());
		Assert.Equal(2, hits.Count);
		Assert.All(hits, h => Assert.Equal(15L, h.Base));
		Assert.Equal(30L, fight.TurnTotal);
		Assert.Empty(fight.Delayed);
	}

	[Fact]
	public void Rewinding_leaps_back_to_where_the_turn_began()
	{
		var fight = MakePool(Two, Relic(On(TriggerEvent.Teleported, TriggerAction.GainMp)));
		Assert.False(fight.CanCast(RewindSlot));
		fight.Move(new Cell(5, 3));

		fight.CastAt(RewindSlot, 5, 3);

		Assert.Equal(new Cell(3, 3), fight.Hero);
		Assert.Equal(2, fight.MovementPoints);
	}

	[Fact]
	public void Part_of_the_mult_and_the_unspent_ap_can_carry_to_the_next_turn()
	{
		var fight = MakePool(Two, Relic(Kind(EffectKind.MultCarry, 70), Kind(EffectKind.ApCarry, 2)));
		fight.CastAt(RageSlot, 3, 3);

		var carried = Assert.Single(fight.EndTurn().OfType<Carried>());

		Assert.Equal((2L, 2), (carried.Mult, carried.Ap));
		Assert.Equal((2L, 8), (fight.TurnMult, fight.ActionPoints));
	}

	[Fact]
	public void A_heros_trait_acts_as_a_relic_without_a_slot()
	{
		var content = TestFights.Content();
		var trait = new RelicDef("hunter", "Instinct", "", [], [Number(EffectKind.Mult, 2, Per.None, "proie")]);
		var hero = content.Heroes[0] with { Trait = trait };
		var fight = Fight.Start(content, new TableauDef("pool", Two), new Loadout(hero, [.. All, .. Extra], [], 60));
		fight.CastAt(MarkSlot, 3, 0);

		Assert.Equal(4L, fight.CastAt(ThrowSlot, 3, 0).Hits()[0].Mult);
		Assert.Empty(fight.Loadout.Relics);
	}
}
