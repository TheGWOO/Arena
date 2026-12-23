using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Xunit.Abstractions;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class TrialBounceTests(ITestOutputHelper output)
{
	static readonly DirectorySource Files = DirectorySource.FindRepositoryContent();
	static readonly GameContent Trial = GameContent.Load(new TrialSource(Files, "bounce"));
	static readonly GameContent Reference = GameContent.Load(Files);
	static readonly Cell D2 = new(3, 1);
	static readonly Cell C5 = new(2, 4);

	static Fight Opening(GameContent content, string hero)
	{
		var run = Run.Start(content, 1, hero: content.Heroes.Single(h => h.Id == hero));
		Assert.True(run.Grant("flair"));
		return run.Fight;
	}

	[Theory]
	[InlineData("bretteur", false)]
	[InlineData("rodeur", true)]
	public void Sharing_the_marked_shot_leaves_the_unmarked_return_to_Silence(string hero, bool free)
	{
		Assert.Empty(Trial.Problems);
		Assert.Equal(Reference.Rules with { SharedRicochet = true }, Trial.Rules);
		foreach (var content in new[] { Reference, Trial })
		{
			var direct = Opening(content, hero);
			var marked = direct.Clone();
			var shot = direct.Cast(2, D2);
			Assert.Equal(free, shot.OfType<Ricochet>().Any());
			Assert.Equal(3, direct.ActionPoints);
			marked.Cast(3, D2);
			var preview = marked.Preview(2, D2);
			var events = marked.Cast(2, D2);
			Assert.Equal(2, marked.ActionPoints);
			Assert.Equal(preview.Ricochet, events.OfType<Ricochet>().SingleOrDefault());
			if (free || content == Trial)
			{
				Assert.Equal(new Ricochet(D2, C5, false), preview.Ricochet);
				Assert.Equal(marked.Bar[2].Base, events.Hits()[1].Base);
			}
			else
				Assert.Null(preview.Ricochet);
		}
	}

	[Fact]
	public void A_return_leaves_the_crossing_in_hand()
	{
		var fight = Opening(Trial, "bretteur");
		fight.Cast(3, D2);
		Assert.Single(fight.Cast(2, D2).OfType<Ricochet>());
		Assert.False(fight.RicochetReady);
		fight.Move(new Cell(2, 5));
		var landing = new Cell(2, 3);
		Assert.True(fight.Preview(0, landing).Crossing);
		fight.Cast(0, landing);
		Assert.Equal(landing, fight.Hero);
		Assert.False(fight.TraitReady);
	}

	[Fact]
	public void Crossing_first_leaves_a_marked_hit_and_only_one_return()
	{
		var hero = Trial.Heroes.Single(h => h.Id == "bretteur");
		var layout = new TableauDef("close", [".......", ".......", ".......", "HM..MM.", ".......", ".......", "......."]);
		var bar = new[] { Strike, Throw with { Uses = 2 }, Trial.Spells["flair"] };
		var f = Fight.Start(Trial, layout, new Loadout(hero, bar, [], hero.Hp));
		f.CastAt(0, 2, 3);
		Assert.False(f.TraitReady);
		var at = new Cell(4, 3);
		f.Cast(2, at);
		Assert.Equal(new Ricochet(at, new Cell(5, 3), false), Assert.Single(f.Cast(1, at).OfType<Ricochet>()));
		Assert.Null(f.Clone().Preview(1, at).Ricochet);
		Assert.Empty(f.Cast(1, at).OfType<Ricochet>());
		f.EndTurn();
		Assert.True(f.RicochetReady);
		Assert.True(f.TraitReady);
	}

	[Fact]
	public void Silence_cannot_add_a_marked_return_after_a_free_one()
	{
		var hero = Trial.Heroes.Single(h => h.Id == "rodeur");
		var kit = new Loadout(hero, [Throw with { Uses = 2, RangeMax = 5 }, Trial.Spells["flair"]], [], hero.Hp);
		var f = Fight.Start(Trial, Trial.Tableau("s1a"), kit);
		Assert.Single(f.Cast(0, D2).OfType<Ricochet>());
		f.Cast(1, D2);
		Assert.Null(f.Preview(0, D2).Ricochet);
		Assert.Empty(f.Cast(0, D2).OfType<Ricochet>());
	}

	[Fact]
	public void A_pull_that_makes_prey_can_set_up_a_close_shot_for_Le_Masque()
	{
		var run = Run.Start(Trial, 1, hero: Trial.Heroes.Single(h => h.Id == "bretteur"));
		Assert.True(run.Grant("harpon"));
		var f = run.Fight;
		Assert.Empty(f.Cast(3, D2).OfType<Ricochet>());
		var pulled = new Cell(3, 3);
		Assert.True(f.UnitAt(pulled)!.Prey);
		Assert.Equal(new Ricochet(pulled, C5, false), Assert.Single(f.Cast(2, pulled).OfType<Ricochet>()));
	}

	[Fact]
	public void A_mark_without_a_return_path_never_spends_the_shot()
	{
		var f = Opening(Trial, "bretteur");
		f.Cast(3, C5);
		Assert.Empty(f.Cast(2, C5).OfType<Ricochet>());
		Assert.True(f.RicochetReady);
		Assert.False(f.CanRicochet(Pierce));
		Assert.False(f.CanRicochet(Throw with { Delay = true }));
		Assert.False(f.CanRicochet(Strike));
	}

	[SimFact]
	public void Compare_replanned_fights_with_the_same_mark_and_no_relics()
	{
		foreach (var hero in Trial.Heroes)
		foreach (var content in new[] { Reference, Trial })
		foreach (var room in content.Tableaux)
		{
			var source = content.Run.Variations.SelectMany(group => group.Alternatives.SelectMany(group.Boards.Zip))
				.FirstOrDefault(b => b.Second == room.Id).First ?? room.Id;
			var stage = content.Run.Stages.Single(s => s.Steps.Any(doors => doors.Contains(source)));
			var kit = new Loadout(hero, hero.Bar.Append("flair").Select(id => content.Spells[id]).ToList(), [], hero.Hp);
			var f = Fight.Start(content, room, kit, new Scale(stage.HpPercent, stage.DamagePercent));
			var log = new List<FightEvent>();
			var result = FightBot.Play(f, log: log);
			var opening = log.TakeWhile(e => e is not TurnEnded).ToList();
			var bounce = opening.OfType<Ricochet>().SingleOrDefault() is { Missed: false };
			var actions = opening.OfType<SpellCast>().Select(s => $"{s.Spell.Id}{s.Target}");
			output.WriteLine($"pair {hero.Id} {content.Rules.SharedRicochet} {room.Id} {result.Status} " +
				$"{result.TurnsPlayed} {result.HpLost} {bounce} {string.Join(" ", actions)}");
		}
	}
}
