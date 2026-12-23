using Arena.Core.Content;

namespace Arena.Core.Tests;

public class ContentTests
{
	const string Row = ".......";

	static readonly Dictionary<string, string> Valid = new()
	{
		[GameContent.RulesFile] = """
			{ "grid_size": 7, "figure_mult": 1, "collision_base": 5, "explosion_base": 20,
			  "explosion_hero_damage": 8, "heal_after_fight": 8, "max_spells": 5, "max_relics": 5,
			  "par": 4, "fury_damage": 50, "chain_mult": 4, "blaze_mult": 7,
			  "good_turn": 25, "big_turn": 50, "huge_turn": 100, "record_gain": 150,
			  "bleed_ap": 2, "far_distance": 4, "unmarked_ricochet_percent": 50, "missing_hp_step": 10, "protection_percent": 50 }
			""",
		[GameContent.SpellsFile] = """
			{ "spells": [ { "id": "strike", "name": "Frappe", "cost": 1, "base": 15, "text": "t" } ] }
			""",
		[GameContent.EnemiesFile] = """{ "enemies": [ { "id": "dummy", "name": "M", "glyph": "M", "hp": 40 } ] }""",
		[GameContent.HeroesFile] = """
			{ "heroes": [ { "id": "h", "name": "H", "hp": 60, "action_points": 6, "movement_points": 3, "bar": ["strike"] } ] }
			""",
		[GameContent.TableauxFile] = Tableau(["...M...", Row, Row, "...H...", Row, Row, Row]),
		[GameContent.RelicsFile] = """{ "relics": [] }""",
		[GameContent.RunFile] = Run("""{ "doors": ["t"] }"""),
		[GameContent.ShopFile] = Shop("[]"),
		[GameContent.ArchetypesFile] = """{ "archetypes": [ { "id": "choc", "name": "Choc", "colour": "9c8466" } ] }""",
	};

	static string Shop(string pacts) => $$"""
		{ "gold_start": 0, "gold_per_fight": 5, "gold_boss": 10, "gold_clean": 2, "spell_price": 4, "relic_price": 6,
		  "reroll_price": 1, "reroll_step": 1, "rest_price": 3, "rest_heal": 15, "cards": 3, "loot_size": 3,
		  "pact_max_hp_floor": 10,
		  "rarity": { "weights": { "common": 6, "uncommon": 2, "rare": 1 }, "prices": { "uncommon": 1, "rare": 4 },
		    "rare_odds": 4, "legendary_odds": 4, "legendary_by": 2 },
		  "upgrades": { "offers": 3, "base_min": 4, "base_percent": 50, "max_uses": 3, "max_range": 7 },
		  "packs": [], "pacts": {{pacts}} }
		""";

	static string Tableau(string[] rows) =>
		$$"""{ "tableaux": [ { "id": "t", "layout": [{{string.Join(", ", rows.Select(r => $"\"{r}\""))}}] } ] }""";

	internal static Dictionary<string, string> FilesWith(string file, string text) => new(Valid) { [file] = text };

	static IReadOnlyList<ContentError> ProblemsWith(string file, string text) =>
		GameContent.Load(new MemorySource(FilesWith(file, text))).Problems;

	[Fact]
	public void Shipped_content_loads_without_problems()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());

		Assert.Empty(content.Problems);
		Assert.NotEmpty(content.Heroes);
		Assert.NotEmpty(content.Tableaux);
	}

	[Fact]
	public void An_unknown_rarity_is_a_content_error()
	{
		var problems = ProblemsWith(GameContent.SpellsFile, """
			{ "spells": [ { "id": "strike", "name": "Frappe", "cost": 1, "base": 15, "text": "t", "rarity": "mythic" } ] }
			""");

		Assert.Contains(problems, p => p.Field == "rarity");
	}

	[Fact]
	public void Valid_minimal_content_loads()
	{
		Assert.Empty(GameContent.Load(new MemorySource(Valid)).Problems);
	}

	[Fact]
	public void A_shop_rejects_bad_engraving_rules()
	{
		var engraving = """ "engraving": { "from_stage": 0, "price": -1, "push": 0, "bonus": 4 }, """;
		var shop = Valid[GameContent.ShopFile].Insert(1, engraving);
		var errors = ProblemsWith(GameContent.ShopFile, shop);
		Assert.Equal(["bonus", "from_stage", "price", "push"], errors.Select(e => e.Field).Order());
	}

	[Theory]
	[InlineData(0)]
	[InlineData(101)]
	public void A_return_shot_needs_a_valid_fraction_of_the_spells_base(int percent)
	{
		var rules = Valid[GameContent.RulesFile].Replace("\"unmarked_ricochet_percent\": 50", $"\"unmarked_ricochet_percent\": {percent}");
		Assert.Contains(ProblemsWith(GameContent.RulesFile, rules), p => p.Field == "unmarked_ricochet_percent");
	}

	[Theory]
	[InlineData(0)]
	[InlineData(100)]
	public void Protection_must_leave_some_damage(int percent)
	{
		var rules = Valid[GameContent.RulesFile].Replace("\"protection_percent\": 50", $"\"protection_percent\": {percent}");
		Assert.Contains(ProblemsWith(GameContent.RulesFile, rules), p => p.Field == "protection_percent");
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
	public void An_unknown_keyword_in_a_text_is_a_load_error()
	{
		var problems = ProblemsWith(GameContent.SpellsFile, """
			{ "spells": [ { "id": "strike", "name": "Frappe", "cost": 1, "base": 15, "text": "Frappe de {derriere}." } ] }
			""");

		Assert.Contains(problems, p => p.File == GameContent.SpellsFile && p.Record == "strike" && p.Field == "text");
	}

	[Fact]
	public void An_unknown_quirk_is_an_error_not_a_no_op()
	{
		var problems = ProblemsWith(GameContent.EnemiesFile, """
			{ "enemies": [ { "id": "dummy", "name": "M", "glyph": "M", "hp": 40, "quirks": ["levitates"] } ] }
			""");

		Assert.Equal(("dummy", "quirks"), (Assert.Single(problems).Record, problems[0].Field));
	}

	[Theory]
	[InlineData(""" "attack": "melee", "steps": 2, "range": [2, 4] """, "range")]
	[InlineData(""" "object": true, "steps": 1 """, "steps")]
	public void An_enemy_field_its_kind_ignores_is_an_error(string fields, string field)
	{
		var problems = ProblemsWith(GameContent.EnemiesFile, $$"""
			{ "enemies": [ { "id": "dummy", "name": "M", "glyph": "M", "hp": 40, {{fields}} } ] }
			""");

		Assert.Contains(problems, p => p.Field == field);
	}

	[Fact]
	public void A_first_run_needs_a_hero_whose_bar_is_open_from_the_start()
	{
		var files = new Dictionary<string, string>(Valid)
		{
			[GameContent.SpellsFile] = """{ "spells": [ { "id": "strike", "name": "Frappe", "cost": 1, "base": 15, "text": "t", "zones": ["choc"] } ] }""",
		};
		Assert.Empty(GameContent.Load(new MemorySource(files)).Problems);
		files[GameContent.ArchetypesFile] = """{ "archetypes": [ { "id": "choc", "name": "Choc", "colour": "9c8466", "unlock": 1 } ] }""";

		var problems = GameContent.Load(new MemorySource(files)).Problems;

		Assert.Equal("unlock", Assert.Single(problems).Field);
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

		Assert.Equal(Valid.Keys.Order(), content.Problems.Where(p => p.Reason == "missing file").Select(p => p.File).Order());
	}

	[Theory]
	[InlineData("""{ "kind": "explode_everything", "amount": 1 }""", "kind")]
	[InlineData("""{ "kind": "base", "amount": 5, "tags": ["sideways"] }""", "tags")]
	[InlineData("""{ "kind": "on", "event": "sneezed", "do": "gain_ap", "amount": 1 }""", "event")]
	[InlineData("""{ "kind": "base", "amount": 0 }""", "amount")]
	[InlineData("""{ "kind": "times", "amount": 2, "per": "distance" }""", "per")]
	[InlineData("""{ "kind": "stat", "stat": "ap", "amount": 1, "tags": ["melee"] }""", "tags")]
	[InlineData("""{ "kind": "on", "event": "killed", "do": "gain_ap" }""", "amount")]
	[InlineData("""{ "kind": "push_turns", "amount": 3 }""", "amount")]
	[InlineData("""{ "kind": "on", "event": "cast", "do": "push_on", "amount": 1 }""", "event")]
	[InlineData("""{ "kind": "on", "event": "rune", "do": "push_on", "amount": 1 }""", "event")]
	[InlineData("""{ "kind": "on", "event": "teleported", "do": "place_rock" }""", "event")]
	[InlineData("""{ "kind": "base", "amount": 5, "tags": ["spell", "typo"] }""", "tags")]
	public void A_relic_effect_outside_the_vocabulary_is_an_error(string effect, string field)
	{
		var problems = ProblemsWith(GameContent.RelicsFile, $$"""
			{ "relics": [ { "id": "r", "name": "R", "text": "t", "zones": ["choc"], "effects": [ {{effect}} ] } ] }
			""");

		Assert.Contains(problems, p => p.Field == field);
	}

	[Fact]
	public void Unknown_zones_are_reported_on_spells_relics_and_packs()
	{
		var files = new Dictionary<string, string>(Valid)
		{
			[GameContent.SpellsFile] = """
				{ "spells": [ { "id": "strike", "name": "F", "cost": 1, "base": 5, "text": "t", "zones": ["fire"] } ] }
				""",
			[GameContent.RelicsFile] = """
				{ "relics": [ { "id": "r", "name": "R", "text": "t", "zones": ["ice"], "effects": [{"kind":"base","amount":2}] } ] }
				""",
			[GameContent.ShopFile] = Shop("[]").Replace("\"packs\": []", """
				"packs": [{ "id":"p", "name":"P", "price":3, "kind":"spell", "size":3, "zone":"air" }]
				"""),
		};
		var problems = GameContent.Load(new MemorySource(files)).Problems;

		Assert.Contains(problems, p => p.File == GameContent.SpellsFile && p.Field == "zones");
		Assert.Contains(problems, p => p.File == GameContent.RelicsFile && p.Field == "zones");
		Assert.Contains(problems, p => p.File == GameContent.ShopFile && p.Field == "zone");
		Assert.Equal(3, problems.Count);
	}

	[Fact]
	public void An_unknown_reward_is_an_error()
	{
		var problems = ProblemsWith(GameContent.TableauxFile,
			"""{ "tableaux": [ { "id": "t", "reward": "gold", "layout": ["...M...", ".......", ".......", "...H...", ".......", ".......", "......."] } ] }""");

		Assert.Equal("reward", Assert.Single(problems).Field);
	}

	[Theory]
	[InlineData("""[ { "id": "p", "name": "P", "price": 3, "kind": "potion", "size": 3 } ]""", "[]", "kind")]
	[InlineData("[]", """[ { "id": "p", "name": "P", "hp": 5, "gold": 1, "gain": "spell" } ]""", "gain")]
	public void An_unknown_pack_kind_or_pact_gain_is_an_error(string packs, string pacts, string field)
	{
		var problems = ProblemsWith(GameContent.ShopFile, Shop(pacts).Replace("\"packs\": []", $"\"packs\": {packs}"));

		Assert.Contains(problems, p => p.Field == field);
	}

	[Fact]
	public void A_spell_action_names_at_least_two_known_spells_and_each_spell_once()
	{
		const string groups = """
			"same_action": [{"spells":["strike"]},{"spells":["strike","missing"]}],
			""";
		var problems = ProblemsWith(GameContent.ShopFile, Shop("[]").Insert(1, groups));
		Assert.Contains(problems, p => p.Reason.Contains("at least two"));
		Assert.Contains(problems, p => p.Reason.Contains("already belongs"));
		Assert.Contains(problems, p => p.Field == "same_action" && p.Reason.Contains("unknown spell"));
	}

	[Fact]
	public void Two_packs_with_one_id_are_an_error()
	{
		var pack = """{ "id": "p", "name": "P", "price": 3, "kind": "spell", "size": 3 }""";
		var problems = ProblemsWith(GameContent.ShopFile, Shop("[]").Replace("\"packs\": []", $"\"packs\": [{pack}, {pack}]"));

		Assert.Equal("id", Assert.Single(problems).Field);
	}

	[Fact]
	public void A_bomb_spell_needs_a_bomb_object()
	{
		var problems = ProblemsWith(GameContent.SpellsFile, """
			{ "spells": [ { "id": "strike", "name": "F", "cost": 1, "base": 5, "text": "t" },
			  { "id": "b", "name": "B", "cost": 1, "range": [1, 2], "effect": "place_bomb", "text": "t" } ] }
			""");

		Assert.Contains(problems, p => p.Record == GameContent.BombId);
	}

	/// <summary>A run of one stage with these steps.</summary>
	static string Run(string steps) =>
		$$"""{ "stages": [ { "hp_percent": 100, "damage_percent": 100, "steps": [ {{steps}} ] } ], "endless": { "hp_percent": 400, "damage_percent": 150 }, "heart": 30 }""";

	[Fact]
	public void An_unknown_challenge_is_rejected()
	{
		var boards = Valid[GameContent.TableauxFile].Replace("\"layout\"", "\"challenge\": \"mystery\", \"layout\"");
		Assert.Equal("challenge", Assert.Single(ProblemsWith(GameContent.TableauxFile, boards)).Field);
	}

	[Theory]
	[InlineData("t", "missing")]
	[InlineData("missing", "t")]
	public void A_variation_must_link_route_boards_to_real_rooms(string source, string destination)
	{
		var group = $$"""
			"variations": [{"boards":["{{source}}"],"alternatives":[{"boards":["{{destination}}"]}]}],
			""";
		var run = Valid[GameContent.RunFile].Insert(1, group);
		Assert.Equal("variations", Assert.Single(ProblemsWith(GameContent.RunFile, run)).Field);
	}

	[Fact]
	public void A_run_without_a_step_is_an_error()
	{
		var problems = ProblemsWith(GameContent.RunFile, Run(""));

		Assert.Equal("steps", Assert.Single(problems).Field);
	}

	[Fact]
	public void A_fight_before_the_last_needs_a_reward()
	{
		var files = new Dictionary<string, string>(Valid)
		{
			[GameContent.TableauxFile] = Tableau(["...M...", Row, Row, "...H...", Row, Row, Row]),
			[GameContent.RunFile] = Run("""{ "doors": ["t"] }, { "doors": ["t"] }"""),
		};

		var problems = GameContent.Load(new MemorySource(files)).Problems;

		Assert.Equal("reward", Assert.Single(problems).Field);
	}

	[Theory]
	[InlineData(""" "range": [2, 4], "effect": "pull", "amount": 3 """, "pattern")]
	[InlineData(""" "range": [1, 3], "area": "line" """, "pattern")]
	[InlineData(""" "range": [1, 3], "effect": "teleport", "aim": "unit" """, "aim")]
	[InlineData(""" "range": [0, 3] """, "range")]
	[InlineData(""" "pattern": "spiral" """, "pattern")]
	[InlineData(""" "base": 5, "amount": 2 """, "amount")]
	public void A_spell_whose_layers_do_not_fit_is_an_error(string fields, string field)
	{
		var problems = ProblemsWith(GameContent.SpellsFile, $$"""
			{ "spells": [ { "id": "strike", "name": "F", "cost": 1, "text": "t", {{fields}} } ] }
			""");

		Assert.Contains(problems, p => p.Field == field);
	}

	[Fact]
	public void A_pact_that_costs_nothing_is_an_error()
	{
		var problems = ProblemsWith(GameContent.ShopFile, Shop("""[ { "id": "free", "name": "F", "gold": 99 } ]"""));

		Assert.Equal("hp", Assert.Single(problems).Field);
	}
}
