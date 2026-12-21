using Arena.Core.Content;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>
/// A tuning report, not a rule test (docs/design/pool.md, « Rarity »): what a run shows of each tier, where, and how
/// often a run sees and takes its first of each. <c>ARENA_SIM=1 dotnet test --filter RaritySim</c>;
/// <c>ARENA_SIM_SEEDS</c> sets the seeds, <c>ARENA_SIM_HERO</c> the hero, <c>ARENA_SIM_BOSSES</c> what is open.
/// </summary>
public sealed class RaritySim(ITestOutputHelper output)
{
	[SimFact]
	public void Tiers()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());
		var seeds = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_SEEDS"), out var n) ? n : 8;
		var heroId = Environment.GetEnvironmentVariable("ARENA_SIM_HERO");
		var hero = content.Heroes.FirstOrDefault(h => h.Id == heroId) ?? content.Heroes[0];
		var open = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_BOSSES"), out var bosses) ? Unlocks.Archetypes(content, bosses) : null;
		var focuses = content.Archetypes.Keys.Where(a => open is null || open.Contains(a)).Order(StringComparer.Ordinal).ToList();

		// Counts by (source, tier); per run, the step where each tier is first shown and first taken.
		var shown = new Dictionary<(string, Rarity), int>();
		var firstSeen = new Dictionary<Rarity, List<int>>();
		var runsTaking = new Dictionary<Rarity, int>();
		var runs = 0;
		var won = 0;
		foreach (var focus in focuses)
		{
			for (ulong seed = 1; seed <= (ulong)seeds; seed++)
			{
				var visits = new HashSet<(int, string)>();
				var first = new Dictionary<Rarity, int>();
				var report = RunBot.Play(content, seed, focus, hero: hero, open: open, seen: (run, source, offers) =>
				{
					if (!visits.Add((run.FightIndex, source)))
						return;
					foreach (var offer in offers)
					{
						if (offer.Upgrade is not null)
							continue;
						var tier = TierOf(offer);
						var key = ($"{source}:{run.Phase}", tier);
						shown[key] = shown.GetValueOrDefault(key) + 1;
						first.TryAdd(tier, run.FightIndex);
					}
				});
				runs++;
				won += report.Victory ? 1 : 0;
				foreach (var (tier, step) in first)
					(firstSeen.TryGetValue(tier, out var list) ? list : firstSeen[tier] = []).Add(step);
				var taken = report.Picks.Select(p => p.TrimStart('$')).Select(id => content.Relics.GetValueOrDefault(id)?.Rarity
					?? content.Spells.GetValueOrDefault(id)?.Rarity).OfType<Rarity>().Distinct();
				foreach (var tier in taken)
					runsTaking[tier] = runsTaking.GetValueOrDefault(tier) + 1;
			}
		}

		output.WriteLine($"hero {hero.Id}, {runs} runs, won {won}");
		output.WriteLine("pool: relics " + string.Join(" ", content.Relics.Values.GroupBy(r => r.Rarity).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))
			+ "; spells " + string.Join(" ", content.Spells.Values.GroupBy(s => s.Rarity).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}")));
		output.WriteLine("source:phase           " + string.Join(" ", Enum.GetValues<Rarity>().Select(t => $"{t,10}")) + "   (per run)");
		foreach (var source in shown.Keys.Select(k => k.Item1).Distinct().Order(StringComparer.Ordinal))
			output.WriteLine($"{source,-22} " + string.Join(" ", Enum.GetValues<Rarity>().Select(t => $"{(double)shown.GetValueOrDefault((source, t)) / runs,10:0.00}")));
		foreach (var tier in Enum.GetValues<Rarity>())
		{
			var steps = firstSeen.GetValueOrDefault(tier) ?? [];
			output.WriteLine($"{tier,-10} seen in {steps.Count}/{runs} runs, first at step p50 {(steps.Count > 0 ? steps.Order().ElementAt(steps.Count / 2) : -1)}; taken in {runsTaking.GetValueOrDefault(tier)}/{runs}");
		}
	}

	static Rarity TierOf(Offer offer) => offer.Relic?.Rarity ?? offer.Spell!.Rarity;
}
