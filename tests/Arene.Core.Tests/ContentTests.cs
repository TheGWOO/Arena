using Arene.Core.Content;

namespace Arene.Core.Tests;

public class ContentTests
{
	static readonly Dictionary<string, string> Valid = new()
	{
		[GameContent.RulesFile] = """
			{ "grid_size": 7, "action_points": 6, "movement_points": 3, "hand_size": 5, "turns_per_round": 3,
			  "hearts": 3, "impact_base_per_cell": 4 }
			""",
		[GameContent.SpellsFile] = """{ "spells": [ { "id": "strike", "name": "Frappe", "cost": 2, "pattern": "melee", "range": 1, "base": 6 } ] }""",
		[GameContent.TargetsFile] = """{ "targets": [ { "id": "dummy", "name": "Mannequin", "hp": 40, "behaviour": "turn_to_hero" } ] }""",
		[GameContent.ClassesFile] = """{ "classes": [ { "id": "c", "name": "C", "deck": ["strike"] } ] }""",
		[GameContent.RoundsFile] = """{ "rounds": [ { "id": "r", "threshold": 50, "obstacles": 0, "targets": ["dummy"] } ] }""",
	};

	static IReadOnlyList<ContentError> ProblemsWith(string file, string text) =>
		GameContent.Load(new MemorySource(new Dictionary<string, string>(Valid) { [file] = text })).Problems;

	[Fact]
	public void Shipped_content_loads_without_problems()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());

		Assert.Empty(content.Problems);
		Assert.NotEmpty(content.Classes);
		Assert.NotEmpty(content.Rounds);
	}

	[Fact]
	public void Valid_minimal_content_loads()
	{
		Assert.Empty(GameContent.Load(new MemorySource(Valid)).Problems);
	}

	[Fact]
	public void Bad_rules_report_every_problem_with_its_field()
	{
		var problems = ProblemsWith(GameContent.RulesFile, """{ "grid_size": 99, "action_points": "six", "speed": 1 }""");

		var fields = problems.Select(p => p.Field).ToList();

		Assert.Contains("grid_size", fields);
		Assert.Contains("action_points", fields);
		Assert.Contains("speed", fields);
		Assert.Contains("hearts", fields);
	}

	[Fact]
	public void An_unknown_effect_kind_is_an_error_not_a_no_op()
	{
		var problems = ProblemsWith(GameContent.SpellsFile, """
			{ "spells": [ { "id": "strike", "name": "F", "cost": 2, "pattern": "melee", "range": 1, "base": 6,
			  "effects": [ { "kind": "explode" } ] } ] }
			""");

		var problem = Assert.Single(problems);
		Assert.Equal(("strike.effects", "kind"), (problem.Record, problem.Field));
	}

	[Fact]
	public void A_deck_naming_an_unknown_spell_is_an_error()
	{
		var problems = ProblemsWith(GameContent.ClassesFile, """{ "classes": [ { "id": "c", "name": "C", "deck": ["fireball"] } ] }""");

		Assert.Equal("deck", Assert.Single(problems).Field);
	}

	[Fact]
	public void Missing_files_are_problems_not_a_crash()
	{
		var content = GameContent.Load(new MemorySource(new Dictionary<string, string>()));

		Assert.Equal(5, content.Problems.Count(p => p.Reason == "missing file"));
	}
}
