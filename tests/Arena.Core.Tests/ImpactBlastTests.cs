using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.SignatureTests;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class ImpactBlastTests
{
	const string Chain = "reaction_en_chaine";

	[Fact]
	public void The_original_double_multiplier_does_not_create_new_centres()
	{
		var setup = ShippedFight("boss2", "bretteur", ["ombre", "rempart", "petard"], "elan", "fragmentation");
		var old = Relic(Number(EffectKind.Times, 2, Per.None, "explosion"));
		var kit = setup.Loadout with { Relics = [.. setup.Loadout.Relics, old] };
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());
		var f = Fight.Start(content, setup.Tableau, kit, setup.Scale);
		f.CastAt(3, 3, 3);
		f.CastAt(4, 4, 2);
		f.Move(new Cell(2, 5));
		Assert.Equal([new Cell(2, 2), new(2, 3)], f.Preview(5, new Cell(2, 2)).BlastCentres);
		f.CastAt(5, 2, 2);
		Assert.Equal(255, f.TurnTotal);
	}

	[Theory]
	[InlineData(true, true, true, true, 405)]
	[InlineData(false, true, true, true, 135)]
	[InlineData(true, false, true, true, 235)]
	[InlineData(true, true, false, true, 100)]
	[InlineData(true, true, true, false, 135)]
	public void The_scarab_chain_depends_on_where_the_player_places_the_rock(
		bool chain, bool momentum, bool fragments, bool rock, int damage)
	{
		var relics = new List<string>();
		if (chain)
			relics.Add(Chain);
		if (momentum)
			relics.Add("elan");
		if (fragments)
			relics.Add("fragmentation");
		var f = ShippedFight("boss2", "bretteur", ["ombre", "rempart", "petard"], relics.ToArray());
		f.CastAt(3, 3, 3);
		if (rock)
			f.CastAt(4, 4, 2);
		f.Move(new Cell(2, 5));
		var preview = f.Preview(5, new Cell(2, 2));
		var events = f.CastAt(5, 2, 2);
		Assert.Equal(damage, f.TurnTotal);
		Assert.Equal(0, preview.SelfDamage);
		Assert.Equal(60, f.Hp);
		Assert.Equal(1, f.UsesThisTurn(5));
		Assert.Single(events.OfType<SpellCast>());
		if (damage != 405)
			return;
		Assert.Equal([new Cell(2, 2), new(2, 3), new(4, 2), new(4, 3), new(1, 2)], preview.BlastCentres);
		Assert.Equal([new Cell(4, 2), new(1, 2)], events.OfType<RockBurst>().Select(e => e.Cell));
		Assert.Equal("corbeau", Assert.Single(f.Enemies).Def.Id);
		Assert.Equal(1, f.ActionPoints);
	}

	[Theory]
	[InlineData(true, 230, 8)]
	[InlineData(false, 50, 0)]
	public void Two_crates_can_reverse_the_shot_against_the_golem_without_any_barrel(bool chain, int damage, int self)
	{
		var f = ShippedFight("s3a", "rodeur", ["hallali"], chain ? ["recul", "fragmentation", Chain] : ["recul", "fragmentation"]);
		f.Move(new Cell(3, 4));
		f.CastAt(1, 3, 2);
		f.Move(new Cell(1, 4));
		var preview = f.Preview(3, new Cell(3, 3));
		var events = f.CastAt(3, 3, 3);
		Assert.Equal(damage, f.TurnTotal);
		Assert.Equal(self, preview.SelfDamage);
		Assert.Equal(50 - self, f.Hp);
		Assert.Equal(chain ? 2 : 0, events.OfType<RockBurst>().Count());
		Assert.Equal(chain ? 0 : 1, f.Crates.Count);
	}

	[Fact]
	public void The_impact_still_spends_the_obstacle_if_the_collision_kills_the_enemy()
	{
		var content = TestFights.Content();
		var table = new TableauDef("test", [".......", ".......", ".......", ".HW#M..", ".......", ".......", "......."]);
		var relic = Relic(Rule(EffectKind.ImpactBlast, 0), On(TriggerEvent.Killed, TriggerAction.PlaceRock));
		var kit = new Loadout(content.Heroes[0], [Shove with { Base = 0 }], [relic], 60);
		var f = Fight.Start(content, table, kit);
		var events = f.CastAt(0, 2, 3);
		Assert.Equal(new Cell(3, 3), Assert.Single(events.OfType<RockBurst>()).Cell);
		Assert.Equal([new Cell(2, 3)], f.Rocks);
		Assert.Equal(9_940, f.At(4, 3).Hp);
	}

	[Fact]
	public void A_blast_alone_breaks_only_the_crate_and_does_not_trigger_the_rare()
	{
		var f = Make([".......", ".......", "..#....", ".HKX..M", ".......", ".......", "......."],
			Relic(Rule(EffectKind.ImpactBlast, 0)));
		var events = f.CastAt(StrikeSlot, 2, 3);
		Assert.Empty(events.OfType<RockBurst>());
		Assert.Single(events.OfType<Exploded>());
		Assert.Equal([new Cell(2, 2)], f.Rocks);
		Assert.Empty(f.Crates);
	}

	[Fact]
	public void A_wall_edge_does_not_supply_ammunition()
	{
		var f = Make([".......", ".......", ".......", ".....HM", ".......", ".......", "......."],
			Relic(Rule(EffectKind.ImpactBlast, 0)));
		var events = f.CastAt(ShoveSlot, 6, 3);
		Assert.Single(events.OfType<Impact>());
		Assert.Empty(events.OfType<RockBurst>());
	}
}
