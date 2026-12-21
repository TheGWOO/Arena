using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>The phase 4 pool's verbs and rules (docs/design/pool.md).</summary>
public class PoolTests
{
	static SpellDef Spell(string id, SpellEffect effect, int @base = 0, int amount = 0, int min = 0, int max = 0,
		Aim aim = Aim.Cell, int mult = 0) =>
		new(id, id, 1, 1, min, max, Pattern.Any, false, aim, Area.Cell, @base, effect, amount, false, [], "", Mult: mult);

	static readonly SpellDef Detonate = Spell("detonate", SpellEffect.Detonate);
	static readonly SpellDef Burst = Spell("burst", SpellEffect.Burst, min: 1, max: 4, aim: Aim.Rock);
	static readonly SpellDef Drain = Spell("drain", SpellEffect.Drain, @base: 10, amount: 4, min: 1, max: 1, aim: Aim.Unit);
	static readonly SpellDef Rage = Spell("rage", SpellEffect.Rage, amount: 8, mult: 2);

	// After the test bar, so its slots keep their numbers.
	static readonly SpellDef[] Extra = [Detonate, Burst, Drain, Rage];
	const int DetonateSlot = 16, BurstSlot = 17, DrainSlot = 18, RageSlot = 19;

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
		Assert.Equal(3L, fight.TurnMult);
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
}
