using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

public class ExplorationTests
{
	static readonly DirectorySource Source = DirectorySource.FindRepositoryContent();

	[Fact]
	public void Each_menu_start_is_playable_for_both_heroes_and_isolated_from_the_previous_one()
	{
		var errors = new List<ContentError>();
		var samples = GameContent.ReadTrials(Source, errors);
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
		var rows = Enumerable.Range(0, TrialStart.PageSize * 2 + 1)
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
