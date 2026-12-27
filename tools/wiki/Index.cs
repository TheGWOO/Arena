using System.Text.Json;
using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Synergy;

// The reader uses the game's own overlay order, validation, prices and direct interaction graph.
var source = new DirectorySource(args[0]);
var problems = new List<ContentError>();
var starts = GameContent.ReadTrials(source, problems);
var index = new Dictionary<string, object>();
foreach (var trial in starts)
{
	var game = GameContent.LoadTrial(source, trial.Catalogue, problems);
	if (problems.Count == 0)
		game.CheckStart(trial, problems);
	if (problems.Count != 0)
		break;

	var boards = new HashSet<TableauDef>();
	var bars = new Dictionary<string, string[]>();
	foreach (var hero in game.Heroes)
	{
		var run = Run.Start(game, trial.SeedFor(hero), trial.StartAt, hero);
		foreach (var id in trial.Extras(hero))
			if (!run.Grant(id))
				throw new InvalidDataException($"Invalid starting item {id} for {hero.Id}");
		bars.Add(hero.Id, run.Bar.Select(s => s.Id).ToArray());
		if (trial.Id != "draft")
			boards.UnionWith(run.LabDoors(run.Seed).Skip(trial.StartAt).SelectMany(step => step));
	}
	// Draft draws a fresh seed. Include every variant, not just the two sample routes.
	if (trial.Id == "draft")
	{
		var alternatives = game.Run.Variations.SelectMany(group => group.Alternatives);
		boards.UnionWith(game.Run.Steps.Concat(alternatives).SelectMany(step => step).Select(game.Tableau));
	}
	// LabDoors previews the route before the player makes either interception or visits the depot.
	foreach (var stage in game.Run.Stages)
	{
		if (stage.Interception is not { } choice)
			continue;
		boards.Add(game.Tableau(choice.SoloBoss));
		if (choice.Depot is { } depot)
		{
			boards.Add(game.Tableau(depot.Boss));
			boards.Add(game.Tableau(depot.SoloBoss));
		}
	}
	var encounters = boards.SelectMany(b => b.Layout).SelectMany(line => line)
		.Select(game.EnemyByGlyph).OfType<EnemyDef>().Where(e => !e.IsObject).Select(e => e.Id).ToHashSet();

	IContentSource active = trial.Catalogue == "reference" ? source : new TrialSource(source, trial.Catalogue);
	JsonElement[] Rows(string kind) =>
		JsonSerializer.Deserialize<JsonElement>(active.Read(kind + ".json")!).GetProperty(kind).EnumerateArray().ToArray();

	index.Add(trial.Id, new
	{
		name = trial.Name,
		bars,
		heroes = Rows("heroes"),
		spells = Rows("spells"),
		relics = Rows("relics"),
		enemies = Rows("enemies").Where(e => encounters.Contains(e.GetProperty("id").GetString()!)),
		links = Mechanisms.Build(game).Select(l => new { l.From, l.To, l.Via, l.Sign }).Distinct(),
		prices = game.Relics.Values.Where(r => r.Rarity != Rarity.Legendary)
			.ToDictionary(r => r.Id, r => game.Shop.PriceOf(false, r.Rarity))
	});
}
if (problems.Count != 0)
	throw new InvalidDataException(string.Join(Environment.NewLine, problems));
File.WriteAllText(args[1], JsonSerializer.Serialize(index));
