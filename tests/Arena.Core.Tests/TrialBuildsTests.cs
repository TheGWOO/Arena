using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class TrialBuildsTests
{
	static readonly DirectorySource Files = DirectorySource.FindRepositoryContent();
	static readonly GameContent Trial = GameContent.Load(new TrialSource(Files, "builds"));
	static readonly GameContent Original = GameContent.Load(Files);

	[Fact]
	public void Only_the_trial_catalogue_replaces_the_two_pieces()
	{
		Assert.Empty(Trial.Problems);
		Assert.Equal(Original.Relics.Keys, Trial.Relics.Keys);
		Assert.Equal(EffectKind.Base, Original.Relics["belier"].Effects.Single().Kind);
		Assert.Equal(EffectKind.Times, Original.Relics["fauve"].Effects.Single().Kind);
		Assert.Equal(EffectKind.ImpactMark, Trial.Relics["belier"].Effects.Single().Kind);
		Assert.Equal(EffectKind.PreyBlast, Trial.Relics["fauve"].Effects.Single().Kind);
	}

	[Theory]
	[InlineData(false, false, false, 54)]
	[InlineData(false, true, false, 66)]
	[InlineData(false, false, true, 54)]
	[InlineData(false, true, true, 146)]
	[InlineData(true, true, true, 54)]
	public void Pull_one_enemy_beside_another_then_steal_its_mark(bool original, bool iron, bool fire, int total)
	{
		var run = Run.Start(original ? Original : Trial, 1);
		run.Grant("harpon");
		if (iron) run.Grant("belier");
		if (fire) run.Grant("fauve");
		var f = run.Fight;
		f.CastAt(3, 3, 1);
		f.Move(new Cell(3, 4));
		var marker = f.Preview(1, new Cell(2, 4)).ImpactMark;
		Assert.Equal(iron && !original ? "belier" : null, marker?.RelicId);
		var shove = f.CastAt(1, 2, 4);
		Assert.Single(shove.OfType<Impact>());
		Assert.Equal(marker, shove.OfType<StatusApplied>().SingleOrDefault());
		Assert.Equal(iron && !original, f.At(2, 4).Prey);
		Assert.Equal(!iron || original, f.At(3, 3).Prey);
		Assert.Empty(shove.OfType<Exploded>());
		f.Move(new Cell(4, 4));
		var preview = f.Preview(2, new Cell(2, 4));
		Assert.Equal(2, f.Enemies.Count());
		var events = f.CastAt(2, 2, 4);
		Assert.Equal(total, f.TurnTotal);
		Assert.Equal(0, f.ActionPoints);
		Assert.Equal(60, f.Hp);
		Assert.Equal(0, preview.SelfDamage);
		Assert.Equal(events.OfType<Exploded>().Select(e => e.Cell), preview.BlastCentres);
		Assert.Equal(!original && iron && fire, f.Status == FightStatus.Won);
	}

	[Fact]
	public void A_close_finish_costs_health_even_when_crossing_the_victim()
	{
		var run = Run.Start(Trial, 1);
		foreach (var id in new[] { "harpon", "belier", "fauve" })
			run.Grant(id);
		var f = run.Fight;
		f.CastAt(3, 3, 1);
		f.Move(new Cell(3, 4));
		f.CastAt(1, 2, 4);
		var preview = f.Preview(0, new Cell(1, 4));
		Assert.True(preview.Crossing);
		Assert.Equal(8, preview.SelfDamage);
		f.CastAt(0, 1, 4);
		Assert.Equal(52, f.Hp);
		Assert.Equal(1, f.ActionPoints);
		Assert.Equal(FightStatus.Won, f.Status);
	}

	static Fight Scene(string row, params string[] pieces) => Make(
		[".......", ".......", ".......", row, ".......", ".......", "......."],
		pieces.Select(id => Trial.Relics[id]).ToArray());

	[Fact]
	public void A_lethal_impact_primes_the_victim_and_each_transfer_spends_one_body()
	{
		var f = Scene(".H.WWWM", "belier", "fauve", "meute");
		// Isolate a collision. A hit from the shove itself would kill the first victim too soon.
		var kit = f.Loadout with { Bar = [Shove with { Base = 0, RangeMax = 2 }] };
		f = Fight.Start(TestFights.Content(), f.Tableau, kit);
		var preview = f.Preview(0, new Cell(3, 3));
		var events = f.CastAt(0, 3, 3);
		Assert.Equal("belier", events.OfType<StatusApplied>().First().RelicId);
		Assert.Equal([new Cell(3, 3), new(4, 3), new(5, 3)], preview.BlastCentres);
		Assert.Equal(preview.BlastCentres, events.OfType<Exploded>().Select(e => e.Cell));
		Assert.All(events.OfType<Exploded>(), e => Assert.Equal("fauve", Assert.IsType<PreyExploded>(e).RelicId));
		Assert.True(Assert.Single(f.Enemies).Prey);
		Assert.Single(events.OfType<SpellCast>());
	}

	[Fact]
	public void Fragmentation_can_move_the_mark_again_without_needing_meute()
	{
		var f = Scene(".H.WM#.", "belier", "fauve", "fragmentation");
		var kit = f.Loadout with { Bar = [Shove with { Base = 0, RangeMax = 2 }] };
		f = Fight.Start(TestFights.Content(), f.Tableau, kit);
		var events = f.CastAt(0, 3, 3);
		Assert.Equal(2, events.OfType<Impact>().Count());
		Assert.Equal(2, events.OfType<StatusApplied>().Count(s => s.RelicId == "belier"));
		Assert.True(Assert.Single(f.Enemies).Prey);
		Assert.Single(events.OfType<Exploded>());
	}

	[Fact]
	public void An_unblocked_push_a_fall_and_a_rolling_barrel_cannot_steal_the_mark()
	{
		foreach (var row in new[] { ".HM...M", ".HM_..M", ".HKM..M" })
		{
			var f = Scene(row, "belier", "fauve");
			var events = f.CastAt(ShoveSlot, 2, 3);
			Assert.Empty(events.OfType<StatusApplied>());
			Assert.Empty(events.OfType<PreyExploded>());
		}
	}

	[Fact]
	public void A_marked_powder_carrier_explodes_once_even_with_just_the_blast_piece()
	{
		var f = Scene(".HPM...", "fauve");
		var mark = Strike with { Status = SpellStatus.Prey, Base = 1 };
		var kit = f.Loadout with { Bar = [mark, Strike with { Base = 40 }] };
		f = Fight.Start(TestFights.Content(), f.Tableau, kit);
		f.CastAt(0, 2, 3);
		var events = f.CastAt(1, 2, 3);
		Assert.IsType<Exploded>(Assert.Single(events.OfType<Exploded>()));
		Assert.Equal(52, f.Hp);
	}

	[Fact]
	public void The_last_prey_can_take_the_hero_with_it_or_fall_silently()
	{
		var f = Scene(".HM_...", "fauve");
		var kit = f.Loadout with { Hp = 8, Bar = [Strike with { Status = SpellStatus.Prey }, Strike with { Base = 10000 }, Shove] };
		f = Fight.Start(TestFights.Content(), f.Tableau, kit);
		f.CastAt(0, 2, 3);
		var fall = f.Clone();
		Assert.Empty(fall.CastAt(2, 2, 3).OfType<Exploded>());
		Assert.Equal(FightStatus.Won, fall.Status);
		Assert.Equal(8, f.Preview(1, new Cell(2, 3)).SelfDamage);
		Assert.Equal("fauve", Assert.Single(f.CastAt(1, 2, 3).OfType<PreyExploded>()).RelicId);
		Assert.Equal(FightStatus.Lost, f.Status);
	}

	[Fact]
	public void Silence_can_lose_the_ricochet_to_a_kill_but_still_blast_the_second_enemy()
	{
		var run = Run.Start(Trial, 1, hero: Trial.Heroes.Single(h => h.Id == "rodeur"));
		foreach (var id in new[] { "bourrade", "belier", "fauve" })
			Assert.True(run.Grant(id));
		var f = run.Fight;
		f.CastAt(1, 3, 1);
		f.Move(new Cell(3, 4));
		f.CastAt(3, 2, 4);
		f.Move(new Cell(4, 4));
		var preview = f.Preview(2, new Cell(2, 4));
		Assert.True(preview.Ricochet?.Missed);
		var events = f.CastAt(2, 2, 4);
		Assert.True(Assert.Single(events.OfType<Ricochet>()).Missed);
		Assert.Equal(146, f.TurnTotal);
		Assert.Equal(50, f.Hp);
		Assert.Equal(FightStatus.Won, f.Status);
	}

	[Fact]
	public void The_shop_recognises_a_collision_source_without_shortcutting_a_prey_only_shot()
	{
		var run = Run.Start(Trial, 1);
		var hunt = new Offer(Trial.Spells["hallali"], null);
		var fire = new Offer(null, Trial.Relics["fauve"]);
		Assert.Equal(Requirement.Prey, run.MissingRequirement(fire));
		foreach (var id in new[] { "belier", "feinte", "moulinet", "rempart" })
			Assert.True(run.Grant(id));
		Assert.Equal(Requirement.None, run.MissingRequirement(fire));
		Assert.Equal(Requirement.None, run.MissingRequirement(hunt));
		Assert.Equal(Requirement.Prey, run.MissingRequirement(hunt, 1));
		run.Grant("recul");
		Assert.Equal(Requirement.None, run.MissingRequirement(hunt, 1));
	}

	[Theory]
	[InlineData("bretteur")]
	[InlineData("rodeur")]
	public void Either_hero_can_build_toward_the_combo_on_the_first_risky_door(string hero)
	{
		var run = Run.Start(Trial, 22, hero: Trial.Heroes.Single(h => h.Id == hero));
		Assert.True(run.Grant("belier"));
		run.Win();
		run.Skip();
		run.Leave();
		run.ChooseDoor(1);
		run.Win();
		Assert.Equal(["fauve", "fragmentation", "vampire"], run.Offers.Select(o => o.Id));
		run.Choose(0);
		Assert.Equal(["belier", "fauve"], run.Relics.Select(r => r.Id));
	}
}
