using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

public class ExplorationTests
{
	static readonly DirectorySource Source = DirectorySource.FindRepositoryContent();

	[Fact]
	public void The_menu_keeps_the_two_candidates_separate_from_the_controls()
	{
		var errors = new List<ContentError>();
		var samples = GameContent.ReadTrials(Source, errors);
		Assert.Empty(errors);
		Assert.Equal(["draft", "last", "convoy"], samples.Select(s => s.Id));
		var reference = GameContent.Load(Source);
		foreach (var start in samples)
		{
			var content = GameContent.LoadTrial(Source, start.Catalogue, errors);
			content.CheckStart(start, errors);
			Assert.Empty(errors);
			Assert.Equal(reference.Rules, content.Rules);
			Assert.DoesNotContain(content.Tableaux, t => t.Passage is not null || t.PassageSpell is not null);
			Assert.True(content.Enemies["poudrier"].Has(Quirk.Explodes));
			var last = start.Id is "last" or "draft";
			Assert.Equal(start.Id == "draft", content.Spells.ContainsKey("etau"));
			Assert.Equal(start.Id == "draft", content.Spells.ContainsKey("appat"));
			Assert.Equal(last ? 0 : 2, content.Enemies["corbeau"].AllyRange);
			Assert.Equal(last, content.Relics["belier"].Effects.Any(e => e.Kind == EffectKind.ImpactMark));
			Assert.Equal(last, content.Relics["fauve"].Effects.Any(e => e.Kind == EffectKind.PreyBlast));
			Assert.Equal(!last, content.Run.Stages.Any(s => s.Interception is not null));
		}
	}

	[Fact]
	public void Ordinary_draws_keep_the_starter_bars_and_group_both_swaps()
	{
		var errors = new List<ContentError>();
		var start = GameContent.ReadTrials(Source, errors).Single(s => s.Id == "draft");
		var game = GameContent.LoadTrial(Source, start.Catalogue, errors);
		Assert.Empty(errors);
		Assert.Equal(0, start.StartAt);
		Assert.Empty(start.Kit);
		Assert.Equal(9, game.Run.Steps.Count);
		Assert.Equal("echange", game.Shop.ActionOf(game.Spells["appat"]));
		Assert.Equal("etau", game.Shop.ActionOf(game.Spells["etau"]));
		foreach (var pair in GameContent.Load(Source).Shop.SharedActions)
			Assert.Equal(pair.Value, game.Shop.SharedActions[pair.Key]);
		foreach (var hero in game.Heroes)
		{
			var run = Start("draft", hero.Id);
			Assert.Empty(run.Relics);
			Assert.Equal(hero.Bar, run.Fight.Bar.Select(s => s.Id));
		}
	}

	[Theory]
	[InlineData("bretteur", "etau", 2)]
	[InlineData("rodeur", "appat", 0)]
	public void The_optional_free_draws_move_the_same_enemy_differently(string hero, string spell, int index)
	{
		var run = Start("draft", hero);
		run.Win();
		Assert.Equal(spell, run.Offers[index].Id);
		run.Choose(index);
		run.Leave();
		run.ChooseDoor(0);
		var fight = run.Fight;
		var enemy = fight.UnitAt(new Cell(4, 5))!;
		var start = fight.Hero;
		var centre = new Cell(3, 5);
		var swap = spell == "appat";
		if (!swap)
			fight.Move(new Cell(1, 5));
		var target = swap ? enemy.Cell : centre;
		var preview = fight.Preview(3, target);
		if (swap)
			Assert.Equal(target, preview.HeroTo);
		else
			Assert.Equal(centre, Assert.Single(preview.Pushes).To);
		Assert.Equal(new Cell(4, 5), enemy.Cell);
		fight.Cast(3, target);
		Assert.Equal(swap ? start : centre, enemy.Cell);
		Assert.Equal(swap, enemy.Prey);
		Assert.Equal(swap ? target : new Cell(1, 5), fight.Hero);
	}

	static Run Start(string id, string heroId)
	{
		var errors = new List<ContentError>();
		var start = GameContent.ReadTrials(Source, errors).Single(s => s.Id == id);
		var content = GameContent.LoadTrial(Source, start.Catalogue, errors);
		var hero = content.Heroes.Single(h => h.Id == heroId);
		Assert.Empty(errors);
		Assert.Equal(heroId == "rodeur" ? EffectKind.Ricochet : EffectKind.Crossing, hero.Signature);
		var run = Run.Start(content, start.SeedFor(hero), start.StartAt, hero);
		foreach (var item in start.Extras(hero))
			Assert.True(run.Grant(item));
		return run;
	}

	// Match the unmarked shot on the two formations without spending the player's turn.
	static void CheckGroup(Fight fight, string expectedAlly)
	{
		var f = fight.Clone();
		var leader = new Cell(3, 3);
		var flank = new Cell(1, 4);
		var ally = f.UnitAt(flank)!;
		Assert.Equal(expectedAlly, ally.Def.Id);
		Assert.NotNull(f.LeaderOf(ally));
		Assert.Same(f.UnitAt(leader), f.LeaderOf(ally));
		f.Move(new Cell(4, 6));
		var shot = f.Cast(f.Bar.ToList().FindIndex(s => s.Id == "javelot"), leader);
		if (f.Loadout.Hero.Id == "rodeur")
			Assert.Equal(new Ricochet(leader, flank, false), Assert.Single(shot.OfType<Ricochet>()));
		else
			Assert.Empty(shot.OfType<Ricochet>());
	}

	[Theory]
	[InlineData("rodeur")]
	[InlineData("bretteur")]
	public void The_convoy_follows_the_scout_with_an_affordable_blast(string hero)
	{
		var run = Start("convoy", hero);
		Assert.Equal(6, run.FightCount);
		Assert.Equal(16, run.Fight.Danger(run.Fight.Hero));
		Assert.Empty(run.Relics);
		Assert.Equal(run.Hero.Bar, run.Bar.Select(s => s.Id));
		FinishRoom(run);
		run.Skip();
		var index = run.Cards.ToList().FindIndex(o => o?.Id == "petard");
		Assert.True(index >= 0 && run.CanBuy(index));
		run.Buy(index);
		run.Leave();
		Assert.NotNull(run.InterceptionAhead());
	}

	static void FinishRoom(Run run)
	{
		// A narrow search plays the lead-in. Only the player's gestures below are under test.
		Assert.Equal(FightStatus.Won, FightBot.Play(run.Fight, width: 3).Status);
		run.FinishFight();
	}

	static Run LastDoor(string hero, string? pick, int door)
	{
		var run = Start("last", hero);
		Assert.Equal(9, run.FightCount);
		Assert.Equal("coque", run.Fight.Tableau.Id);
		Assert.Equal(6, run.Bar.Count);
		Assert.Equal(4, run.Relics.Count);
		FinishRoom(run);
		Assert.Equal(["fauve", "mise_a_nu", "trophee"], run.Offers.Select(o => o.Id));
		Assert.All(run.Offers, o => Assert.False(run.NeedsReplace(o)));
		if (pick is null)
			run.Skip();
		else
			run.Choose(run.Offers.ToList().FindIndex(o => o.Id == pick));
		run.Leave();
		Assert.Equal("goulet", run.Fight.Tableau.Id);
		Assert.Equal("s2h", run.NextDoors[1].Id);
		Assert.Equal("rempart", run.StageBoss!.Id);
		FinishRoom(run);
		run.Skip();
		run.Leave();
		run.ChooseDoor(door);
		return run;
	}

	[Theory]
	[InlineData("rodeur")]
	[InlineData("bretteur")]
	public void The_last_place_keeps_the_relic_choice_and_the_dangerous_path(string hero)
	{
		CheckGroup(LastDoor(hero, null, 0).Fight, "chien");
		var pull = hero == "rodeur" ? 1 : 3;
		var shove = hero == "rodeur" ? 3 : 1;
		foreach (var pick in new[] { "fauve", "mise_a_nu", "trophee" })
		{
			var run = LastDoor(hero, pick, 1);
			// A mark in place leaves the pack out of the blast. Pull the same victim into reach.
			var still = run.Fight.Clone();
			still.CastAt(4, 3, 1);
			still.CastAt(5, 3, 1);
			Assert.Equal(3, still.Enemies.Count());
			var pack = run.Fight;
			pack.CastAt(pull, 3, 1);
			var chain = pack.CastAt(5, 3, 3);
			Assert.Equal(pick == "fauve" ? FightStatus.Won : FightStatus.Playing, pack.Status);
			if (pick == "fauve")
				Assert.Equal([new Cell(3, 3), new(2, 3), new(1, 3), new(1, 2)],
					chain.OfType<PreyExploded>().Select(e => e.Cell));
			FinishRoom(run);
			run.Skip();
			run.Leave();

			// Drive the Colosse into the barrel, then strike the same mark again.
			var boss = run.Fight;
			boss.Move(new Cell(2, 6));
			boss.CastAt(pull, 2, 3);
			boss.Move(new Cell(3, 5));
			boss.CastAt(shove, 2, 5);
			boss.CastAt(5, 2, 5);
			Assert.Equal(pick == "mise_a_nu" ? FightStatus.Won : FightStatus.Playing, boss.Status);
		}
	}

	[Theory]
	[InlineData(null)]
	[InlineData("trophee")]
	public void The_second_prey_pays_for_the_last_throw(string? pick)
	{
		var f = LastDoor("rodeur", pick, 0).Fight;
		f.Move(new Cell(3, 4));
		f.CastAt(1, 1, 4);
		f.Move(new Cell(4, 3));
		f.CastAt(5, 2, 4);
		Assert.True(f.At(3, 3).Prey);
		f.CastAt(3, 3, 3);
		Assert.True(Assert.Single(f.Enemies).Prey);
		Assert.Equal(pick is null ? 0 : 4, f.ActionPoints);
		Assert.Equal(pick is not null, f.CanCastAt(2, new Cell(5, 4)));
		if (pick is not null)
		{
			f.CastAt(2, 5, 4);
			Assert.Equal(FightStatus.Won, f.Status);
		}
	}

	[Fact]
	public void A_missing_shared_file_cannot_silently_drop_the_leader()
	{
		var errors = new List<ContentError>();
		var source = new WithoutLeader();
		foreach (var start in GameContent.ReadTrials(source, errors))
		{
			errors.Clear();
			GameContent.LoadTrial(source, start.Catalogue, errors);
			Assert.Contains(errors, e => e.File == "pack.enemies.json" && e.Reason == "missing trial content");
		}
	}

	sealed class WithoutLeader : IContentSource
	{
		public string? Read(string name) => name == "pack.enemies.json" ? null : Source.Read(name);
	}

	[Fact]
	public void Each_control_is_playable_for_both_heroes_and_isolated_from_the_previous_one()
	{
		var errors = new List<ContentError>();
		var samples = GameContent.ReadControls(Source, errors);
		Assert.Empty(errors);
		Assert.Equal(["bounce", "builds", "discovery", "full", "pack", "reference", "rings", "room", "route", "tactics"],
			samples.Select(s => s.Id).Order(StringComparer.Ordinal));
		foreach (var start in samples)
		{
			var content = GameContent.LoadTrial(Source, start.Catalogue, errors);
			content.CheckStart(start, errors);
			Assert.Empty(errors);
			var builds = start.Id is "builds" or "discovery" or "full" or "room";
			Assert.Equal(builds, content.Relics["belier"].Effects.Any(e => e.Kind == EffectKind.ImpactMark));
			Assert.Equal(builds, content.Relics["fauve"].Effects.Any(e => e.Kind == EffectKind.PreyBlast));
			Assert.Equal(start.Id is "tactics" or "rings", content.Tableau("s1a").Passage is not null);
			Assert.Equal(start.Id == "rings", content.Tableau("s1a").PassageSpell is not null);
			Assert.Equal(start.Id == "pack", content.Enemies.Values.Any(e => e.AllySteps > 0));
			Assert.All(content.Enemies.Values, e => Assert.Equal(0, e.AllyRange));
			Assert.Equal(start.Id == "bounce", content.Rules.SharedRicochet);
			Assert.Equal(start.Id == "route", content.Run.Stages[0].Interception is not null);
			foreach (var hero in content.Heroes)
			{
				var run = Run.Start(content, start.SeedFor(hero), hero: hero);
				foreach (var item in start.Extras(hero))
					Assert.True(run.Grant(item), $"{hero.Id} could not equip {item} in {start.Id}");
				Assert.Equal(start.Kit.Count(content.Relics.ContainsKey), run.Relics.Count);
				Assert.Equal(RunStatus.Fighting, run.Status);
				// Pin the deal, independently of how well the player fights.
				run.Win();
				run.Skip();
				if (start.Id == "route")
					Assert.Contains(Enumerable.Range(0, run.Cards.Count), i => run.Cards[i]?.Id == "poussee" && run.CanBuy(i));
				if (start.Id != "discovery")
					continue;
				run.Leave();
				run.ChooseDoor(1);
				run.Win();
				var index = run.Offers.ToList().FindIndex(o => o.Id == "fauve");
				Assert.True(index >= 0);
				run.Choose(index);
				Assert.Equal(["belier", "fauve"], run.Relics.Select(r => r.Id));
			}
		}
	}

	[Fact]
	public void The_menu_rejects_an_ambiguous_or_unreachable_selection()
	{
		var rows = Enumerable.Range(0, 3)
			.Select(i => new { id = $"s{i / 2}", catalogue = "reference", name = "A", text = "B", seed = 1 });
		var source = new MemorySource(new Dictionary<string, string>
		{
			["exploration.json"] = System.Text.Json.JsonSerializer.Serialize(new { trials = rows }),
		});
		var errors = new List<ContentError>();
		GameContent.ReadTrials(source, errors);
		Assert.Contains(errors, e => e.Field == "id" && e.Reason.Contains("duplicate"));
		Assert.Contains(errors, e => e.Field == "trials");
	}

	[Fact]
	public void A_control_cannot_take_a_menu_slot_or_start_in_endless()
	{
		var errors = new List<ContentError>();
		var source = new MemorySource(new Dictionary<string, string>
		{
			["exploration.json"] = """
				{"trials":[{"id":"convoy","catalogue":"bounce","name":"A","text":"A","seed":1},
				           {"id":"last","name":"B","text":"B","seed":1,"tableau":10}]}
				""",
		});
		var samples = GameContent.ReadTrials(source, errors);
		Assert.Contains(errors, e => e.Field == "trials");
		GameContent.Load(Source).CheckStart(samples[1], errors);
		Assert.Contains(errors, e => e.Field == "tableau");
	}

	[Fact]
	public void A_missing_catalogue_or_bad_start_never_silently_becomes_the_control()
	{
		var errors = new List<ContentError>();
		var broken = new MemorySource(new Dictionary<string, string>
		{
			["exploration.json"] = """
				{"trials":[{"id":"typo","name":"A","text":"B","seed":1,"kit":["bogus","bogus"]}]}
				""",
		});
		var start = Assert.Single(GameContent.ReadTrials(broken, errors));
		Assert.Contains(errors, e => e.Field == "catalogue");
		Assert.Contains(errors, e => e.Reason == "duplicate item");
		GameContent.Load(Source).CheckStart(start, errors);
		Assert.Contains(errors, e => e.Reason.Contains("bogus"));
		GameContent.LoadTrial(broken, "builds", errors);
		Assert.Contains(errors, e => e.Reason == "missing trial content");
	}
}
