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
		Assert.Equal("""{"relics":[{"id":"a"},{"id":"b","new":2},{"id":"c"},{"id":"d"}]}""", a.Read("relics.json"));
		Assert.True(a.Found);
		Assert.Equal(source.Read("relics.json"), c.Read("relics.json"));
		Assert.False(c.Found);
		Assert.Equal("{}", a.Read("run.json"));
		Assert.Equal("""{"stages":[]}""", c.Read("run.json"));
		Assert.Throws<ArgumentException>(() => new TrialSource(source, "../route"));
	}

	[Theory]
	[InlineData("""{"relics":[{"id":"a"},{"id":"a"}]}""", "duplicate id")]
	[InlineData("""{"relics":[{"id":"a","effects":[{"kind":"typo"}]}]}""", "typo")]
	[InlineData("""{"relics":[""", "json")]
	public void A_bad_record_is_still_a_content_error(string change, string expected)
	{
		var source = new MemorySource(new Dictionary<string, string>
		{
			["relics.json"] = """{"relics":[{"id":"a"}]}""",
			["builds.relics.json"] = change,
		});
		var loaded = GameContent.Load(new TrialSource(source, "builds"));
		Assert.Contains(loaded.Problems, p => p.File == "relics.json" && p.ToString().Contains(expected));
	}
}
