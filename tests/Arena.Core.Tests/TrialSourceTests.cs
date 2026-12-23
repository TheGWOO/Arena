using System.Text.Json.Nodes;
using Arena.Core.Content;

namespace Arena.Core.Tests;

public class TrialSourceTests
{
	[Fact]
	public void Only_the_selected_trial_changes_its_own_records_and_the_draw_order_is_stable()
	{
		var source = new MemorySource(new Dictionary<string, string>
		{
			["relics.json"] = """{"relics":[{"id":"a"},{"id":"b","old":1},{"id":"c"}]}""",
			["builds.relics.json"] = """{"relics":[{"id":"d"},{"id":"b","new":2}]}""",
			["route.run.json"] = """{"stages":[]}""",
			["run.json"] = "{}",
		});
		var a = new TrialSource(source, "builds");
		var c = new TrialSource(source, "route");
		var expected = JsonNode.Parse("""{"relics":[{"id":"a"},{"id":"b","new":2},{"id":"c"},{"id":"d"}]}""");
		Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(a.Read("relics.json")!)));
		Assert.True(a.Found);
		Assert.Equal(source.Read("relics.json"), c.Read("relics.json"));
		Assert.False(c.Found);
		Assert.Equal("{}", a.Read("run.json"));
		Assert.Equal("""{"stages":[]}""", c.Read("run.json"));
		Assert.Throws<ArgumentException>(() => new TrialSource(source, "../route"));
	}

	[Theory]
	[InlineData("""{"relics":[{"id":"a"},{"id":"a"}]}""", "id", "duplicate id")]
	[InlineData("""{"relics":[{"id":"a","effects":[{"kind":"typo"}]}]}""", "kind", "typo")]
	[InlineData("""{"relics":[""", "(json)", null)]
	public void A_bad_record_is_still_a_content_error(string change, string field, string? reason)
	{
		var files = ContentTests.FilesWith(GameContent.RelicsFile, """{"relics":[]}""");
		files["builds.relics.json"] = change;

		var loaded = GameContent.Load(new TrialSource(new MemorySource(files), "builds"));

		Assert.Contains(loaded.Problems, p => p.File == GameContent.RelicsFile && p.Field == field
			&& (reason is null || p.Reason.Contains(reason)));
	}
}
