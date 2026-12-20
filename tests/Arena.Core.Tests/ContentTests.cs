using Arena.Core.Content;

namespace Arena.Core.Tests;

public class ContentTests
{
	const string Row = ".......";

	static readonly Dictionary<string, string> Valid = new()
	{
		[GameContent.RulesFile] = """
			{ "grid_size": 7, "chain_mult": true, "figure_mult": 1, "collision_base": 5, "explosion_base": 20,
			  "explosion_hero_damage": 8, "heal_after_fight": 8, "rest_heal": 15, "max_spells": 5, "max_relics": 5 }
			""",
		[GameContent.SpellsFile] = """
			{ "spells": [ { "id": "strike", "name": "Frappe", "cost": 1, "shape": "melee", "base": 15, "text": "t" } ] }
			""",
		[GameContent.EnemiesFile] = """{ "enemies": [ { "id": "dummy", "name": "M", "glyph": "M", "hp": 40 } ] }""",
		[GameContent.HeroesFile] = """
			{ "heroes": [ { "id": "h", "name": "H", "hp": 60, "action_points": 6, "movement_points": 3, "bar": ["strike"] } ] }
			""",
		[GameContent.TableauxFile] = Tableau(["...M...", Row, Row, "...H...", Row, Row, Row]),
	};

	static string Tableau(string[] rows) =>
		$$"""{ "tableaux": [ { "id": "t", "layout": [{{string.Join(", ", rows.Select(r => $"\"{r}\""))}}] } ] }""";

	static IReadOnlyList<ContentError> ProblemsWith(string file, string text) =>
		GameContent.Load(new MemorySource(new Dictionary<string, string>(Valid) { [file] = text })).Problems;

	[Fact]
	public void Shipped_content_loads_without_problems()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());

		Assert.Empty(content.Problems);
		Assert.NotEmpty(content.Heroes);
		Assert.NotEmpty(content.Tableaux);
	}

	[Fact]
	public void Valid_minimal_content_loads()
	{
		Assert.Empty(GameContent.Load(new MemorySource(Valid)).Problems);
	}

	[Fact]
	public void Bad_rules_report_every_problem_with_its_field()
	{
		var problems = ProblemsWith(GameContent.RulesFile, """{ "grid_size": 99, "chain_mult": "yes", "speed": 1 }""");

		var fields = problems.Select(p => p.Field).ToList();

		Assert.Contains("grid_size", fields);
		Assert.Contains("chain_mult", fields);
		Assert.Contains("speed", fields);
		Assert.Contains("collision_base", fields);
	}

	[Fact]
	public void An_unknown_quirk_is_an_error_not_a_no_op()
	{
		var problems = ProblemsWith(GameContent.EnemiesFile, """
			{ "enemies": [ { "id": "dummy", "name": "M", "glyph": "M", "hp": 40, "quirks": ["flies"] } ] }
			""");

		Assert.Equal(("dummy", "quirks"), (Assert.Single(problems).Record, problems[0].Field));
	}

	[Fact]
	public void A_bar_naming_an_unknown_spell_is_an_error()
	{
		var problems = ProblemsWith(GameContent.HeroesFile, """
			{ "heroes": [ { "id": "h", "name": "H", "hp": 60, "action_points": 6, "movement_points": 3, "bar": ["fireball"] } ] }
			""");

		Assert.Equal("bar", Assert.Single(problems).Field);
	}

	[Theory]
	[InlineData("...M.../......./.......")] // too few rows
	[InlineData("...M.../......./......./...H.../......./......./...H...")] // two heroes
	[InlineData("...Z.../......./......./...H.../......./......./.......")] // unknown glyph
	[InlineData("......./......./......./...H.../......./......./.......")] // no enemy
	public void A_bad_layout_is_an_error(string rows)
	{
		var problems = ProblemsWith(GameContent.TableauxFile, Tableau(rows.Split('/')));

		Assert.Contains(problems, p => p.Field == "layout");
	}

	[Fact]
	public void Missing_files_are_problems_not_a_crash()
	{
		var content = GameContent.Load(new MemorySource(new Dictionary<string, string>()));

		Assert.Equal(5, content.Problems.Count(p => p.Reason == "missing file"));
	}

	[Theory]
	[InlineData("""{ "kind": "explode_everything", "amount": 1 }""", "kind")]
	[InlineData("""{ "kind": "base", "amount": 5, "tags": ["sideways"] }""", "tags")]
	[InlineData("""{ "kind": "on", "event": "sneezed", "do": "gain_ap", "amount": 1 }""", "event")]
	[InlineData("""{ "kind": "base", "amount": 0 }""", "amount")]
	public void A_relic_effect_outside_the_vocabulary_is_an_error(string effect, string field)
	{
		var problems = ProblemsWith(GameContent.RelicsFile, $$"""
			{ "relics": [ { "id": "r", "name": "R", "text": "t", "zones": ["force"], "effects": [ {{effect}} ] } ] }
			""");

		Assert.Contains(problems, p => p.Field == field);
	}

	[Fact]
	public void An_unknown_zone_is_an_error()
	{
		var problems = ProblemsWith(GameContent.SpellsFile, """
			{ "spells": [ { "id": "strike", "name": "F", "cost": 1, "shape": "melee", "base": 5, "text": "t", "zones": ["fire"] } ] }
			""");

		Assert.Equal("zones", Assert.Single(problems).Field);
	}

	[Fact]
	public void A_fight_before_the_last_needs_a_reward()
	{
		var files = new Dictionary<string, string>(Valid)
		{
			[GameContent.TableauxFile] = Tableau(["...M...", Row, Row, "...H...", Row, Row, Row]),
			[GameContent.RunFile] = """{ "steps": [ { "doors": ["t"] }, { "doors": ["t"] } ] }""",
		};

		var problems = GameContent.Load(new MemorySource(files)).Problems;

		Assert.Equal("reward", Assert.Single(problems).Field);
	}
}
