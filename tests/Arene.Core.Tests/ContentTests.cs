using Arene.Core.Content;

namespace Arene.Core.Tests;

public class ContentTests
{
	[Fact]
	public void Shipped_content_loads_without_problems()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());

		Assert.Empty(content.Problems);
		Assert.True(content.Rules.GridSize > 0);
	}

	[Fact]
	public void Bad_rules_report_every_problem_with_its_field()
	{
		var source = new MemorySource(new Dictionary<string, string>
		{
			[GameContent.RulesFile] = """{ "grid_size": 99, "action_points": "six", "speed": 1 }""",
		});

		var fields = GameContent.Load(source).Problems.Select(p => p.Field).Order().ToList();

		Assert.Equal(["action_points", "grid_size", "speed", "turns_per_round"], fields);
	}

	[Fact]
	public void A_missing_file_is_a_problem_not_a_crash()
	{
		var content = GameContent.Load(new MemorySource(new Dictionary<string, string>()));

		Assert.Single(content.Problems);
	}
}
