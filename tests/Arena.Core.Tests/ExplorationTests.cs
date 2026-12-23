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
		Assert.Equal(["builds", "discovery", "tactics", "route", "reference"], samples.Select(s => s.Id));
		foreach (var start in samples)
		{
			var content = GameContent.LoadTrial(Source, start.Catalogue, errors);
			content.CheckStart(start, errors);
			Assert.Empty(errors);
			Assert.Equal(start.Catalogue == "builds", content.Relics["belier"].Name == "Fer rouge");
			Assert.Equal(start.Catalogue == "tactics", content.Tableau("s1a").Passage is not null);
			Assert.Equal(start.Catalogue == "route", content.Run.Stages[0].Interception is not null);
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
					Assert.Contains(run.Cards, c => c?.Id == "poussee");
				if (start.Id != "discovery")
					continue;
				run.Leave();
				run.ChooseDoor(1);
				run.Win();
				Assert.Equal("fauve", run.Offers[0].Id);
			}
		}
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
