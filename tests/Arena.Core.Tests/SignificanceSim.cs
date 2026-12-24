using Arena.Core.Content;
using Arena.Core.Fights;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>
/// Not a rule test: plays runs with <see cref="RunBot"/> and prints the distribution of hits, casts, turns and chains,
/// to place the significance ladder (docs/design/significance.md). With <c>ARENA_SIM=1</c>, run
/// <c>dotnet test --filter SignificanceSim</c>. <c>ARENA_SIM_HITS_CSV</c> names the hit log.
/// </summary>
public class SignificanceSim(ITestOutputHelper output)
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	[SimFact]
	public void Distributions()
	{
		var samples = new SignificanceSamples();
		foreach (var focus in Shipped.Archetypes.Keys)
		foreach (var block in Enumerable.Range(1, 3))
		{
			var index = 0;
			var seed = SimDesign.Seed(block);
			var doors = SimDesign.Doors(SimDesign.Route(Shipped, block, focus));
			RunBot.Play(Shipped, seed, focus, stageDoors: doors, combat: (fight, _) =>
				FightBot.Play(fight, onAction: samples.Observe(fight, index++, $"{focus}-{seed}")));
		}

		output.WriteLine("Screen v2, first hero, three blocks per focus.");
		var dump = Environment.GetEnvironmentVariable("ARENA_SIM_HITS_CSV");
		if (!string.IsNullOrEmpty(dump))
			File.WriteAllLines(dump, samples.Csv);
		var (hits, casts, turns) = (samples.Hits, samples.Casts, samples.Turns);
		output.WriteLine($"hero hits {hits.Count} ({hits.Count(h => h.Object)} on objects)");
		output.WriteLine($"casts {casts.Count}, with hits {casts.Count(c => c.Hits > 0)}, raw differs from score {casts.Count(c => c.Raw != c.Score)}");
		output.WriteLine($"positive turns {turns.Count}, without TurnEnded {turns.Count(t => t.WithoutTurnEnded)}");
		Print("hit damage", hits.Select(h => (double)h.Damage));
		Print("hit Mult", hits.Select(h => (double)h.Mult));
		Print("raw hit / HP before", hits.Select(h => (double)h.Damage / h.HpBefore));
		Print("enemy HP depleted", hits.Where(h => !h.Object).Select(h => (double)Math.Min(h.Damage, h.HpBefore)));
		Print("cast raw incl. objects", casts.Select(c => (double)c.Raw));
		Print("cast score", casts.Select(c => (double)c.Score));
		Print("cast hits", casts.Select(c => (double)c.Hits));
		Print("turn total", turns.Select(t => (double)t.Total));
		Print("turn Mult", turns.Select(t => (double)t.Mult));
		Print("turn figures", turns.Select(t => (double)t.Figures));
		Print("turn share of fight HP", turns.Select(t => (double)t.Total / t.FightHp));
		for (var f = 0; f < Shipped.Run.Steps.Count; f++)
		{
			Print($"fight {f + 1} hit", hits.Where(h => h.Fight == f).Select(h => (double)h.Damage));
			Print($"fight {f + 1} turn", turns.Where(t => t.Fight == f).Select(t => (double)t.Total));
		}
		string Shares(IEnumerable<Tier> tiers)
		{
			var list = tiers.ToList();
			return string.Join(" ", Enum.GetValues<Tier>().Select(t => $"{t}:{100.0 * list.Count(x => x == t) / Math.Max(1, list.Count):0.#}%"));
		}
		output.WriteLine("hit tiers: " + Shares(hits.Select(h => Significance.OfHit(Shipped.Rules, h.Mult))));
		output.WriteLine("TurnEnded tiers: " + Shares(turns.Where(t => !t.WithoutTurnEnded).Select(t => Significance.OfTurn(Shipped.Rules, t.Total, t.FightHp))));
		output.WriteLine("all turn tiers: " + Shares(turns.Select(t => Significance.OfTurn(Shipped.Rules, t.Total, t.FightHp))));
		var mults = turns.GroupBy(t => t.Mult).OrderBy(g => g.Key).Select(g => $"x{g.Key}:{g.Count()}");
		output.WriteLine("turn Mult counts: " + string.Join(" ", mults));
		var hitMults = hits.GroupBy(h => h.Mult).OrderBy(g => g.Key).Select(g => $"x{g.Key}:{g.Count()}");
		output.WriteLine("hit Mult counts: " + string.Join(" ", hitMults));
	}

	void Print(string name, IEnumerable<double> values)
	{
		var v = values.OrderBy(x => x).ToArray();
		if (v.Length == 0)
			return;
		double P(int q) => SimDesign.Percentile(v, q);
		output.WriteLine($"{name,-24} n={v.Length,5}  p25={P(25),8:0.##}  p50={P(50),8:0.##}  p75={P(75),8:0.##}  p90={P(90),8:0.##}  p97={P(97),8:0.##}  p99={P(99),8:0.##}  max={v[^1],8:0.##}");
	}
}
