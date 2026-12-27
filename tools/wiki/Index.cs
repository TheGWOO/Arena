using System.Text.Json;
using Arena.Core.Content;
using Arena.Synergy;

// The reader uses the game's own overlay order, validation, prices and direct interaction graph.
var source = new DirectorySource(args[0]);
var problems = new List<ContentError>();
var starts = GameContent.ReadTrials(source, problems);
var index = new Dictionary<string, object>();
foreach (var trial in starts)
{
	var game = GameContent.LoadTrial(source, trial.Catalogue, problems);
	if (problems.Count != 0)
		break;

	IContentSource active = trial.Catalogue == "reference" ? source : new TrialSource(source, trial.Catalogue);
	JsonElement[] Rows(string kind) =>
		JsonSerializer.Deserialize<JsonElement>(active.Read(kind + ".json")!).GetProperty(kind).EnumerateArray().ToArray();

	index.Add(trial.Id, new
	{
		name = trial.Name,
		heroes = Rows("heroes"),
		spells = Rows("spells"),
		relics = Rows("relics"),
		enemies = Rows("enemies"),
		links = Mechanisms.Build(game).Select(l => new { l.From, l.To, l.Via, l.Sign }).Distinct(),
		prices = game.Relics.Values.Where(r => r.Rarity != Rarity.Legendary)
			.ToDictionary(r => r.Id, r => game.Shop.PriceOf(false, r.Rarity))
	});
}
if (problems.Count != 0)
	throw new InvalidDataException(string.Join(Environment.NewLine, problems));
File.WriteAllText(args[1], JsonSerializer.Serialize(index));
