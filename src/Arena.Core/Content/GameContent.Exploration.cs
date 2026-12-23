namespace Arena.Core.Content;

/// <summary>One reproducible start. A hero may already know a spell from the shared kit.</summary>
public sealed record TrialStart(string Id, string Catalogue, string Name, string Text, ulong Seed, ulong RangedSeed,
	IReadOnlyList<string> Kit)
{
	public const int PageSize = 5;

	public ulong SeedFor(HeroDef hero) => hero.Id == "rodeur" ? RangedSeed : Seed;
	public string[] Extras(HeroDef hero) => Kit.Except(hero.Bar).ToArray();
}

public sealed partial class GameContent
{
	public static GameContent LoadTrial(IContentSource source, string id, List<ContentError> problems)
	{
		var trial = id == "reference" ? null : new TrialSource(source, id);
		var game = Load(trial ?? source);
		if (trial is { Found: false })
			problems.Add(new ContentError("exploration.json", id, "id", "missing trial content"));
		problems.AddRange(game.Problems);
		return game;
	}

	public static IReadOnlyList<TrialStart> ReadTrials(IContentSource source, List<ContentError> problems)
	{
		const string file = "exploration.json";
		var starts = Records(file, "trials", source, problems, f =>
		{
			var id = f.String("id");
			var catalogue = f.Has("catalogue") ? f.String("catalogue") : id;
			if (catalogue != "reference" && !TrialSource.IsKnown(catalogue))
				f.Error("catalogue", $"unknown trial '{catalogue}'");
			var kit = f.StringList("kit", required: false);
			if (kit.Distinct().Count() != kit.Count)
				f.Error("kit", "duplicate item");
			var seed = f.Int("seed", 0, int.MaxValue);
			return new TrialStart(id, catalogue, f.String("name"), f.String("text"), (ulong)seed,
				(ulong)f.Int("rodeur_seed", 0, int.MaxValue, seed), kit);
		});
		if (starts.Count is 0 or > 2 * TrialStart.PageSize)
			problems.Add(new ContentError(file, "(file)", "trials", "the menu holds two pages of five starts"));
		if (starts.DistinctBy(start => start.Id).Count() != starts.Count)
			problems.Add(new ContentError(file, "(file)", "trials", "duplicate sample id"));
		return starts;
	}

	public void CheckStart(TrialStart sample, List<ContentError> problems)
	{
		void Invalid(string reason) => problems.Add(new ContentError("exploration.json", sample.Id, "kit", reason));

		foreach (var item in sample.Kit)
			if (!Spells.ContainsKey(item) && !Relics.ContainsKey(item))
				Invalid($"unknown equipment '{item}'");
		if (sample.Kit.Count(Relics.ContainsKey) > Rules.MaxRelics)
			Invalid("too many relics");
		foreach (var hero in Heroes)
			if (hero.Bar.Count + sample.Extras(hero).Count(Spells.ContainsKey) > Rules.MaxSpells)
				Invalid($"too many spells for {hero.Id}");
	}
}
