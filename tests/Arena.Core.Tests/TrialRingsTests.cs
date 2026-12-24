using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

public class TrialRingsTests(ITestOutputHelper output)
{
	static readonly DirectorySource Source = DirectorySource.FindRepositoryContent();
	static readonly GameContent Trial = GameContent.Load(new TrialSource(Source, "rings"));
	static readonly Cell E5 = new(4, 4), E6 = new(4, 5), D1 = new(3, 0), D2 = new(3, 1);
	const int Javelot = 2;

	static Fight Start(string heroId, TableauDef? room = null, params string[] relics)
	{
		var hero = Trial.Heroes.Single(h => h.Id == heroId);
		var bar = hero.Bar.Select(id => Trial.Spells[id]).ToList();
		var kit = new Loadout(hero, bar, relics.Select(id => Trial.Relics[id]).ToList(), hero.Hp);
		var stage = Trial.Run.Stages[0];
		return Fight.Start(Trial, room ?? Trial.Tableau("s1a"), kit, new Scale(stage.HpPercent, stage.DamagePercent));
	}

	[Theory]
	[InlineData("bretteur")]
	[InlineData("rodeur")]
	public void The_entrance_and_the_piece_are_two_distinct_aims_for_one_paid_spell(string hero)
	{
		Assert.Empty(Trial.Problems);
		var room = Trial.Tableau("s1a");
		var control = GameContent.Load(new TrialSource(Source, "tactics")).Tableau("s1a");
		Assert.Equal(room.Layout.ToArray(), control.Layout);
		var walkOnly = Start(hero, control);
		var f = Start(hero);
		var planned = new RingShot(E6, D1, D2, 2);
		Assert.Equal(planned, f.ThroughRing(Javelot, E6, E5));
		Assert.Null(f.ThroughRing(Javelot, E6));
		Assert.Equal(walkOnly.WalkPath(D1), f.WalkPath(D1));
		walkOnly.Move(E5);
		f.Move(E5);
		Assert.False(walkOnly.CanCastAt(Javelot, E6));
		Assert.False(f.CanCastAt(1, E6));
		Assert.Contains(E6, f.AimOptions(Javelot).Targets);
		Assert.Equal([D2], f.AreaOf(Javelot, E6));
		var order = FightIntent.TryCreate(f, Javelot, E6);
		Assert.NotNull(order);
		var direct = f.Preview(Javelot, D2);
		Assert.Null(direct.ThroughRing);
		Assert.NotEqual(AttackSide.Back, direct.Hits[0].Side);
		var preview = f.Preview(Javelot, E6);
		Assert.Equal(planned, preview.ThroughRing);
		Assert.Equal(AttackSide.Back, Assert.Single(preview.Hits).Side);
		Assert.Null(preview.Ricochet);
		Assert.True(order.CanPlay(f));
		var before = (f.MovementPoints, f.ActionPoints);
		var events = f.Cast(Javelot, E6);
		Assert.False(order.CanPlay(f));
		Assert.Equal(planned, Assert.Single(events.OfType<RingShot>()));
		Assert.Equal(Direction.Down, Assert.Single(events.OfType<SpellCast>()).Direction);
		Assert.Equal(D2, Assert.Single(events.OfType<Hit>()).Cell);
		Assert.Equal((E5, before.MovementPoints, before.ActionPoints - f.Bar[Javelot].Cost, 1),
			(f.Hero, f.MovementPoints, f.ActionPoints, f.UsesThisTurn(Javelot)));
		Assert.True(f.TraitReady);
	}

	[Fact]
	public void Range_bonuses_and_recoil_follow_the_real_legs_of_the_throw()
	{
		var f = Start("rodeur", Trial.Tableau("s1a") with { HpPercent = 200 }, "tir_tendu", "recul");
		f.Move(E5);
		var preview = f.Preview(Javelot, E6);
		Assert.Equal(f.Bar[Javelot].Base + 6, preview.Base);
		Assert.Equal(new Cell(3, 2), Assert.Single(preview.Pushes).To);
		Assert.Null(preview.Ricochet);
		var applied = Assert.Single(f.Cast(Javelot, E6).OfType<UnitMoved>());
		Assert.Equal((D2, preview.Pushes[0].To), (applied.From, applied.To));
	}

	[Fact]
	public void A_placement_closes_the_entrance_and_invalidates_the_prepared_shot()
	{
		var run = Arena.Core.Runs.Run.Start(Trial, 1);
		Assert.True(run.Grant("rempart"));
		var f = run.Fight;
		f.Move(E5);
		var order = FightIntent.TryCreate(f, Javelot, E6);
		Assert.NotNull(order);
		f.Cast(3, E6);
		Assert.False(order.CanPlay(f));
		Assert.False(f.PassageOpen);
		Assert.DoesNotContain(E6, f.AimOptions(Javelot).Targets);
		Assert.Throws<InvalidOperationException>(() => f.Cast(Javelot, E6));
	}

	[Fact]
	public void The_first_piece_beyond_the_exit_stops_the_ray_and_the_gap_costs_no_range()
	{
		var room = Trial.Tableau("s1a") with
		{
			Layout = ["@....LB", ".......", ".......", ".......", ".......", ".......", "H@....."],
			Passage = (new Cell(0, 0), new Cell(1, 6)),
		};
		var entry = new Cell(1, 6);
		var shortRange = Start("bretteur", room);
		Assert.False(shortRange.CanCastAt(Javelot, entry));
		var extended = Start("bretteur", room, "longue_vue");
		Assert.Equal(new Cell(5, 0), Assert.Single(extended.Cast(Javelot, entry).OfType<Hit>()).Cell);
	}

	[Theory]
	[InlineData("H#@....", "@B.....")]
	[InlineData("H.@....", "@#B....")]
	[InlineData("HB@....", "@L.....")]
	[InlineData("@H.@..B", ".......")]
	[InlineData("H.@....", "@...B..")]
	public void A_blocked_leg_or_a_ray_returning_through_the_hero_has_no_shot(string first, string last)
	{
		var ends = (first + last).Select((c, i) => (c, i)).Where(p => p.c == '@')
			.Select(p => new Cell(p.i % 7, p.i < 7 ? 0 : 6)).ToArray();
		var room = Trial.Tableau("s1a") with
		{
			Layout = [first, ".......", ".......", ".......", ".......", ".......", last],
			Passage = (ends[0], ends[1]),
		};
		var f = Start("bretteur", room);
		foreach (var entry in ends)
		{
			Assert.Null(f.ThroughRing(Javelot, entry));
			Assert.DoesNotContain(entry, f.CastTargets(Javelot));
			Assert.Throws<InvalidOperationException>(() => f.Cast(Javelot, entry));
		}
	}

	[Theory]
	[InlineData("javelot", ".......")]
	[InlineData("harpon", "@..@...")]
	[InlineData("unknown", "@..@...")]
	public void A_passage_spell_needs_a_pair_and_a_direct_ranged_attack(string spell, string first)
	{
		var source = new MemorySource(new Dictionary<string, string>
		{
			[GameContent.TableauxFile] = $$"""
				{ "tableaux": [{ "id":"bad", "passage_spell":"{{spell}}",
				"layout":["{{first}}","...L...",".......",".......",".XB....",".......","...H..."] }] }
				""",
			[GameContent.SpellsFile] = Source.Read(GameContent.SpellsFile)!,
		});
		Assert.Contains(GameContent.Load(source).Problems, p => p.Record == "bad" && p.Field == "passage_spell");
	}

	[SimFact]
	public void Compare_the_same_portals_with_and_without_shooting()
	{
		foreach (var room in Trial.Tableaux.Where(r => r.PassageSpell is not null))
		foreach (var hero in Trial.Heroes)
		foreach (var board in new[] { room with { PassageSpell = null }, room })
		{
			var script = new List<string>();
			var events = new List<FightEvent>();
			var result = FightBot.Play(Start(hero.Id, board), script: script, log: events);
			output.WriteLine($"{room.Id} {hero.Id} {board.PassageSpell ?? "walk"} " +
				$"{result.Status} in {result.TurnsPlayed} turns, loss {result.HpLost} HP, " +
				$"{events.OfType<RingShot>().Count()} shots via rings, {string.Join(";", script)}");
		}
	}
}
