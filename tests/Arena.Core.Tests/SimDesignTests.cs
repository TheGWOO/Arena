using Arena.Core.Content;

namespace Arena.Core.Tests;

public class SimDesignTests
{
	[Fact]
	public void Eight_blocks_rotate_every_route_for_each_focus_on_the_same_seed_panel()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());
		Assert.Equal(3, content.Run.Stages.Count);
		Assert.All(content.Run.Stages, s => Assert.Single(s.Steps, d => d.Count > 1));
		Assert.All(content.Run.Stages.SelectMany(s => s.Steps), d => Assert.InRange(d.Count, 1, 2));
		var blocks = Enumerable.Range(1, 8).ToList();
		Assert.Equal(8, blocks.Select(SimDesign.Seed).Distinct().Count());
		Assert.Equal(10350207576441862206UL, SimDesign.Seed(1));
		foreach (var focus in content.Archetypes.Keys.Append(RunBot.Kit))
		{
			var routes = blocks.Select(i => SimDesign.Route(content, i, focus));
			Assert.Equal(Enumerable.Range(0, 8), routes.Order());
			Assert.Equal(8, routes.Select(r => string.Join("", SimDesign.Doors(r))).Distinct().Count());
		}
		Assert.Equal([1, 0, 1, 1, 0], SimDesign.Doors(5, 2));
		Assert.Throws<ArgumentException>(() => SimDesign.Route(content, 1, "typo"));
	}

	[Fact]
	public void An_even_median_and_nearest_rank_p90_use_different_conventions()
	{
		Assert.Equal(5.5, SimDesign.Percentile(Enumerable.Range(1, 10).ToArray(), 50));
		Assert.Equal(9, SimDesign.Percentile(Enumerable.Range(1, 10).ToArray(), 90));
		Assert.Equal(4, SimDesign.Percentile(new long[] { 1, 4, 20 }, 50));
		Assert.Throws<ArgumentException>(() => SimDesign.Percentile(Array.Empty<int>(), 50));
	}

	[Fact]
	public void Invalid_screen_options_never_fall_back_to_defaults()
	{
		Assert.Null(SimDesign.Parse("BOSSES", null));
		Assert.Equal(0, SimDesign.Parse("BOSSES", "0"));
		Assert.Throws<ArgumentException>(() => SimDesign.Parse("BOSSES", "-1"));
		Assert.Throws<ArgumentException>(() => SimDesign.Parse("BOSSES", "alll"));
	}
}
