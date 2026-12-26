using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Game.Lab;
using static Arena.Core.Tests.TestFights;
using static Arena.Game.Lab.CombatInspection;

namespace Arena.Core.Tests;

public class CombatInspectionTests
{
	[Fact]
	public void The_last_cast_keeps_dead_units_and_distinguishes_objects_damage_and_hp_removed()
	{
		var f = Make([".......", ".......", ".......", ".HKW...", ".......", ".......", "......M"]);
		var view = new CombatInspection(f);
		view.Remember(new Before(f), f.CastAt(StrikeSlot, 2, 3), false);
		Assert.Equal(40, f.TurnTotal);
		Assert.Equal(52, f.Hp);
		Assert.Single(f.Units);
		view.Remember(new Before(f), f.EndTurn(), true);
		var rows = view.Read(Page.Cast, false).ToList();
		Assert.Contains(rows, r => r.Value.Contains("40 dégâts") && r.Value.Contains("10 PV retirés"));
		Assert.Contains(rows, r => r.Value.Contains("keg (objet)") && r.Value.Contains("10 × 1 = 10"));
		Assert.Contains(rows, r => r.Label.Contains("Explosion") && r.Value.Contains("weak") && r.Value.Contains("20 × 2 = 40"));
		Assert.Contains(rows, r => r.Label == "Héros touché" && r.Value.Contains("52 PV"));
	}

	[Fact]
	public void The_hit_shows_the_actual_steps_in_order_and_the_net_base_after_rounding()
	{
		var bonuses = Relic(Number(EffectKind.Times, 3), Number(EffectKind.Mult, 1), Number(EffectKind.Base, 5));
		var f = Make([".......", ".......", ".......", ".HG....", ".......", ".......", "......."], bonuses);
		var view = new CombatInspection(f);
		view.Remember(new Before(f), f.CastAt(StrikeSlot, 2, 3), false);
		var rows = view.Read(Page.Cast, false).ToList();
		Assert.Equal(48, f.TurnTotal);
		Assert.Contains(rows, r => r.Value.Contains("8 × 6 = 48"));
		Assert.Contains(rows, r => r.Label == "Base du coup" && r.Value.Contains("+5 = 15"));
		Assert.Matches(@"\+1 = 2.*×3 = 6", rows.Single(r => r.Label == "Mult du coup").Value);
		Assert.Contains(rows, r => r.Label == "Garde" && r.Value.Contains("Base nette 8"));
		Assert.Contains(view.Read(Page.State, false), r => r.Label.Contains("C4") && r.Value.Contains("garde usée"));
	}

	[Fact]
	public void A_forecast_uses_initiative_and_fuses_without_consuming_the_real_turn_or_replacing_the_cast()
	{
		var f = Make([".......", ".......", ".......", ".H.B...", ".......", ".......", "......."]);
		var view = new CombatInspection(f);
		view.Remember(new Before(f), f.CastAt(BombSlot, 2, 3), false);
		var before = (f.Version, f.Hp, f.Turn, f.ActionPoints);
		var preview = view.Read(Page.Forecast, false).ToList();
		Assert.Equal(before, (f.Version, f.Hp, f.Turn, f.ActionPoints));
		Assert.Equal(1, f.At(2, 3).Fuse);
		Assert.Equal(10_000, f.At(3, 3).Hp);
		Assert.DoesNotContain(view.Read(Page.Transition, false), r => r.Ink == Ink.Hit);
		view.Remember(new Before(f), f.EndTurn(), true);
		Assert.Equal(45, f.Hp);
		Assert.Equal(9960, f.At(2, 3).Hp);
		Assert.Equal(preview, view.Read(Page.Transition, false));
		Assert.Contains(preview, r => r.Label == "1. brute" && r.Value.Contains("Attaque"));
		Assert.DoesNotContain(view.Read(Page.Cast, false), r => r.Ink == Ink.Hit);
	}
}
