using Arena.Core.Content;

namespace Arena.Core.Tests;

/// <summary>The build's content checks: archetypes and the pool's new fields (docs/design/pool.md).</summary>
public class BuildContentTests
{
	static IReadOnlyList<ContentError> ProblemsWith(string file, string text) =>
		GameContent.Load(new MemorySource(ContentTests.FilesWith(file, text))).Problems;

	[Fact]
	public void The_archetypes_come_from_their_file_in_order()
	{
		const string zones = """
			{ "archetypes": [
			  { "id": "z", "name": "Last", "colour": "9c8466" },
			  { "id": "a", "name": "First", "colour": "123abc" }
			] }
			""";
		var content = GameContent.Load(new MemorySource(ContentTests.FilesWith(GameContent.ArchetypesFile, zones)));

		Assert.Empty(content.Problems);
		Assert.Equal(["z", "a"], content.Archetypes.Keys);
		Assert.Equal("First", content.Archetypes["a"].Name);
	}

	[Fact]
	public void An_archetype_colour_is_six_hex_digits()
	{
		var problems = ProblemsWith(GameContent.ArchetypesFile, """{ "archetypes": [ { "id": "choc", "name": "Choc", "colour": "brown" } ] }""");

		Assert.Contains(problems, p => p.Record == "choc" && p.Field == "colour");
	}

	[Theory]
	[InlineData("""{ "id": "x", "name": "X", "cost": 0, "range": [0, 0], "effect": "rage", "amount": 8, "text": "t" }""", "mult")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [1, 3], "effect": "rage", "amount": 8, "mult": 2, "text": "t" }""", "range")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "base": 5, "mult": 2, "text": "t" }""", "mult")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "effect": "drain", "amount": 4, "text": "t" }""", "base")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [1, 3], "aim": "rock", "base": 5, "text": "t" }""", "aim")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [1, 3], "effect": "burst", "aim": "unit", "text": "t" }""", "aim")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [0, 0], "effect": "detonate", "area": "circle", "text": "t" }""", "area")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [1, 3], "effect": "rewind", "text": "t" }""", "range")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [1, 3], "effect": "place_rock", "status": "prey", "text": "t" }""", "status")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [1, 3], "status": "asleep", "text": "t" }""", "status")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [1, 3], "effect": "push", "amount": 1, "base": 5, "delay": true, "text": "t" }""", "delay")]
	[InlineData("""{ "id": "x", "name": "X", "cost": 1, "range": [1, 3], "aim": "prey", "area": "cross", "base": 5, "text": "t" }""", "aim")]
	public void The_new_spell_words_are_checked(string spell, string field)
	{
		var files = ContentTests.FilesWith(GameContent.SpellsFile, $$"""
			{ "spells": [ { "id": "strike", "name": "Frappe", "cost": 1, "base": 15, "text": "t" }, {{spell}} ] }
			""");
		var problems = GameContent.Load(new MemorySource(files)).Problems;

		Assert.Contains(problems, p => p.Record == "x" && p.Field == field);
	}

	[Fact]
	public void A_heros_trait_is_read_but_never_offered()
	{
		const string hero = """
			{ "heroes": [ { "id": "h", "name": "H", "hp": 60, "action_points": 6, "movement_points": 3,
			  "bar": ["strike"], "trait": { "name": "T", "text": "T", "effects": [ { "kind": "crossing" } ] } } ] }
			""";
		var content = GameContent.Load(new MemorySource(ContentTests.FilesWith(GameContent.HeroesFile, hero)));

		Assert.Empty(content.Problems);
		Assert.Equal("h", Assert.Single(content.Heroes).Trait?.Id);
		Assert.DoesNotContain("h", content.Relics.Keys);
	}

	[Fact]
	public void Signature_attacks_are_exclusive_to_the_hero_slot()
	{
		var problems = ProblemsWith(GameContent.RelicsFile, """
			{ "relics": [ { "id": "x", "name": "X", "text": "x", "effects": [ { "kind": "crossing" } ] } ] }
			""");
		Assert.Contains(problems, p => p.Record == "x" && p.Field == "effects");
	}

	[Theory]
	[InlineData("""{ "kind": "crossing" }, { "kind": "ricochet" }""", "effects")]
	[InlineData("""{ "kind": "ricochet", "amount": 2 }""", "amount")]
	[InlineData("""{ "kind": "impact_blast", "amount": 5 }""", "amount")]
	public void A_hero_has_at_most_one_signature_and_the_new_rules_have_no_amount(string effects, string field)
	{
		var problems = ProblemsWith(GameContent.HeroesFile, $$"""
			{ "heroes": [ { "id": "h", "name": "H", "hp": 60, "action_points": 6, "movement_points": 3, "bar": ["strike"],
			  "trait": { "name": "T", "text": "T", "effects": [ {{effects}} ] } } ] }
			""");
		Assert.Contains(problems, p => p.Record.StartsWith("h.trait", StringComparison.Ordinal) && p.Field == field);
	}

	[Fact]
	public void A_traits_text_and_effects_are_checked()
	{
		var problems = ProblemsWith(GameContent.HeroesFile, """
			{ "heroes": [ { "id": "h", "name": "H", "hp": 60, "action_points": 6, "movement_points": 3, "bar": ["strike"],
			  "trait": { "name": "T", "text": "{nope}", "effects": [ { "kind": "fly" } ] } } ] }
			""");

		Assert.Contains(problems, p => p.Record == "h" && p.Field == "trait.text");
		Assert.Contains(problems, p => p.Field == "kind");
	}
}
