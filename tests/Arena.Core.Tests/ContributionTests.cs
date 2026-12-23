using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class ContributionTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	// Layout C in docs/research/relics-and-surprises.md. Put Fauve first to challenge automatic ordering.
	static Fight Hunt(string? remove = null)
	{
		var hero = Shipped.Heroes.Single(h => h.Id == "rodeur");
		var spells = hero.Bar.Append("flair").Select(id => Shipped.Spells[id]).ToList();
		string[] ids = ["fauve", "piste", "meute", "tableau_de_chasse", "trophee"];
		var relics = ids.Where(id => id != remove).Select(id => Shipped.Relics[id]).ToList();
		var room = new TableauDef("C", [".......", "..K.K#.", ".#VS...", "....K..", "_....._", "...K...", "...H..."], HpPercent: 40);
		var fight = Fight.Start(Shipped, room, new Loadout(hero, spells, relics, hero.Hp), new Scale(400));
		Assert.Equal(32, fight.At(2, 2).Hp);
		Assert.Equal(352, fight.At(3, 2).Hp);
		var mark = Assert.Single(fight.CastAt(3, 2, 2).OfType<StatusApplied>());
		Assert.Null(mark.RelicId);
		Assert.Null(mark.PassedFrom);
		return fight;
	}

	[Theory]
	[InlineData(null, 108, 66, 4)]
	[InlineData("piste", 36, 30, 4)]
	[InlineData("fauve", 60, 36, 4)]
	[InlineData("meute", 108, 6, 4)]
	[InlineData("tableau_de_chasse", 108, 54, 4)]
	[InlineData("trophee", 108, 66, 2)]
	public void Each_relic_can_change_the_two_hits_or_the_next_action(string? remove, long direct, long bounce, int ap)
	{
		var fight = Hunt(remove);
		var hits = fight.CastAt(2, 2, 2).Hits();
		Assert.Equal([direct, bounce], hits.Select(h => h.Damage));
		Assert.Equal((352 - bounce, ap, 1L), (fight.At(3, 2).Hp, fight.ActionPoints, fight.TurnMult));
		Assert.Equal(ap >= 3, fight.CanCastAt(2, new Cell(3, 2)));
		if (remove is not null)
			Assert.DoesNotContain(hits.SelectMany(h => h.Contributions), step => step.RelicId == remove);
	}

	[Fact]
	public void The_new_stack_belongs_only_to_the_bounce_and_prey_follows_multiplication()
	{
		var fight = Hunt();
		var preview = fight.Preview(2, new Cell(2, 2));
		Assert.Equal(9, preview.FirstMult);
		Assert.Empty(fight.Stacks);
		var events = fight.CastAt(2, 2, 2);
		Assert.True(events is [SpellCast, Hit, UnitDefeated, StatusApplied, Grew, Gained, Ricochet, Hit]);
		var hits = events.Hits();
		Assert.Equal([
			new Contribution("piste", HitBonus.Mult, 3, 4, 0),
			new Contribution("fauve", HitBonus.Times, 2, 8, 0),
			new Contribution(null, HitBonus.Prey, 1, 9, 0),
		], hits[0].Contributions);
		var mark = Assert.Single(events.OfType<StatusApplied>());
		Assert.Equal(("meute", hits[0].Cell, hits[1].UnitId), (mark.RelicId, mark.PassedFrom, mark.UnitId));
		Assert.Equal(new Grew("tableau_de_chasse", 1), Assert.Single(events.OfType<Grew>()));
		Assert.Equal(new Gained(HeroStat.Ap, 2) { RelicId = "trophee", Balance = 4 }, Assert.Single(events.OfType<Gained>()));
		Assert.Equal([
			new Contribution("piste", HitBonus.Mult, 3, 4, 0),
			new Contribution("tableau_de_chasse", HitBonus.Mult, 1, 5, 1),
			new Contribution("fauve", HitBonus.Times, 2, 10, 0),
			new Contribution(null, HitBonus.Prey, 1, 11, 0),
		], hits[1].Contributions);
		Assert.Equal((6L, Protection.Shell, false), (hits[1].Base, hits[1].Protection, hits[1].OpenedShell));
	}

	[Fact]
	public void The_mask_lights_only_effective_bonuses_and_reports_opening_a_shell_once()
	{
		var fight = SignatureTests.ShippedFight("boss2", "bretteur", ["petard"], "meche_courte", "couronne", "poudriere", "dague");
		var hits = fight.CastAt(3, 3, 3).Hits().Where(h => h.Cell == new Cell(3, 2)).ToList();
		Assert.Equal([true, false, false], hits.Select(h => h.OpenedShell));
		Assert.Equal([43L, 46, 49], hits.Select(h => h.Base));
		Assert.All(hits, h => Assert.Equal(["meche_courte", "poudriere"], h.Contributions.Select(c => c.RelicId)));
		Assert.Equal([1, 2, 3], hits.Select(h => h.Contributions.Last().Stacks));
	}

	[Fact]
	public void A_shared_blast_keeps_its_first_calculation_and_healing_reports_only_what_fit()
	{
		var content = TestFights.Content();
		var loadout = new Loadout(content.Heroes[0], All,
			[Shipped.Relics["ossuaire"], Shipped.Relics["vampire"], Shipped.Relics["pyromane"]], 59,
			Stacks: new Dictionary<string, int> { ["ossuaire"] = 1 });
		var room = new TableauDef("test", [".......", ".......", "..W.M..", "...K...", "...H...", ".......", "......."]);
		var fight = Fight.Start(content, room, loadout);
		var events = fight.CastAt(StrikeSlot, 3, 3);
		Assert.Equal(60, fight.Hp);
		var hits = events.Hits().Where(h => h.Kind == HitKind.Explosion).ToList();
		Assert.Equal([22L, 22], hits.Select(h => h.Base));
		Assert.All(hits, hit => Assert.Equal(1, Assert.Single(hit.Contributions).Stacks));
		Assert.Equal(new Grew("ossuaire", 2), Assert.Single(events.OfType<Grew>()));
		Assert.Equal(new Gained(HeroStat.Hp, 1) { RelicId = "vampire", Balance = 60 }, Assert.Single(events.OfType<Gained>()));
		Assert.Equal("pyromane", Assert.Single(events.OfType<BlastBlocked>()).RelicId);
	}

	[Fact]
	public void A_stopped_push_names_its_extensions_the_wall_and_the_returning_blast()
	{
		var f = Make([".......", ".......", ".......", ".HM#...", ".......", ".......", "......."],
			Shipped.Relics["elan"], Shipped.Relics["reaction_en_chaine"], Shipped.Relics["mur_porteur"], Shipped.Relics["masse_critique"]);
		var events = f.CastAt(ShoveSlot, 2, 3);
		Assert.Equal(["elan"], Assert.Single(events.OfType<Impact>()).PushSources);
		Assert.Equal("mur_porteur", events.OfType<MultRaised>().First().RelicId);
		var impact = Assert.Single(events.Hits(), h => h.Kind == HitKind.Impact);
		Assert.Equal((45L, 6L), (impact.Base, impact.Mult));
		Assert.Equal("masse_critique", Assert.Single(impact.Contributions).RelicId);
		Assert.Equal("reaction_en_chaine", Assert.Single(events.OfType<RockBurst>()).RelicId);
	}

	[Fact]
	public void Runic_damage_names_placement_activation_turn_bonus_and_local_multiplier()
	{
		var f = Make([".......", ".......", ".......", "..MH...", ".......", ".......", "......."],
			Shipped.Relics["runes"], Shipped.Relics["sol_vivant"], Shipped.Relics["tellurique"]);
		var area = f.CastAt(WhirlSlot, 3, 3);
		Assert.True(f.IsRune(new Cell(3, 2)));
		var placements = area.OfType<Placed>().ToArray();
		Assert.Equal(f.Runes.Count, placements.Length);
		Assert.True(f.Runes.ToHashSet().SetEquals(placements.Select(p => p.Cell)));
		Assert.All(placements, p => Assert.Equal((Placement.Rune, "runes"), (p.What, p.RelicId)));
		f.Move(new Cell(2, 4));
		var events = f.CastAt(ShoveSlot, 2, 3);
		Assert.Equal("runes", Assert.Single(events.OfType<RuneTriggered>()).RelicId);
		Assert.Equal("sol_vivant", Assert.Single(events.OfType<MultRaised>()).RelicId);
		Assert.False(f.IsRune(new Cell(2, 2)));
		var rune = Assert.Single(events.Hits(), h => h.Kind == HitKind.Rune);
		Assert.Equal(new Contribution("tellurique", HitBonus.Times, 2, 4, 0), Assert.Single(rune.Contributions));
	}

	[Fact]
	public void Recoil_and_push_bonus_are_separate_from_a_collision_echo()
	{
		var f = Make([".......", ".......", ".......", ".H.MM..", ".......", ".......", "......."],
			Shipped.Relics["recul"], Shipped.Relics["elan"], Shipped.Relics["quilles"]);
		var events = f.CastAt(ThrowSlot, 3, 3);
		Assert.Equal(["recul", "elan"], Assert.Single(events.OfType<Impact>()).PushSources);
		var echo = Assert.Single(events.OfType<UnitMoved>());
		Assert.Equal(["quilles"], echo.PushSources);
		Assert.Equal(1, echo.From.Manhattan(echo.To));
		Assert.NotNull(f.UnitAt(new Cell(5, 3)));
	}

	[Fact]
	public void Full_carry_already_covers_half_carry_and_resource_spells_are_distinct()
	{
		var f = Make([".......", ".......", ".......", ".HM#...", ".......", ".......", "......."],
			Shipped.Relics["remanence"], Shipped.Relics["eternite"], Shipped.Relics["sablier"]);
		var ap = Assert.Single(f.CastAt(BleedSlot, 1, 3).OfType<Gained>());
		Assert.Equal((8, 2), (ap.Balance, ap.Amount));
		Assert.Null(ap.RelicId);
		f.CastAt(ShoveSlot, 2, 3);
		var carried = Assert.Single(f.EndTurn().OfType<Carried>());
		Assert.Equal(["eternite"], carried.MultSources);
		Assert.Equal(["sablier"], carried.ApSources);
	}
}
