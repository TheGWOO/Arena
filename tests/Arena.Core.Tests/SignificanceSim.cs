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
		var hits = new List<(int Fight, long Damage, long Mult, double OfHp)>();
		var casts = new List<(int Fight, long Total, int Hits)>();
		var turns = new List<(int Fight, long Total, long Mult, long FightHp, int Figures)>();
		var csv = new List<string> { "run,fight,turn,cast,damage,mult,dos,killed,kind,spell" };

		foreach (var focus in Shipped.Archetypes.Keys)
		for (ulong seed = 1; seed <= 3; seed++)
		{
			var index = 0;
			RunBot.Play(Shipped, seed, focus, combat: (fight, _) => Measure(fight, index++, $"{focus}{seed}"));
		}

		FightBot.Result Measure(Fight fight, int index, string run)
		{
			int turn = 1, castsPlayed = 0, figures = 0;
			return FightBot.Play(fight, onAction: events =>
			{
				// Fuses fire before TurnEnded. Only the events of a cast belong to its damage total.
				int cast = 0, count = 0;
				long total = 0;
				var spell = "";
				foreach (var e in events)
				{
					switch (e)
					{
						case SpellCast sc:
							spell = sc.Spell.Id;
							cast = ++castsPlayed;
							csv.Add($"{run},{index},{turn},{cast},0,0,0,0,Cast,{spell}");
							break;
						case DelayedLanded delayed:
							spell = delayed.Spell.Id;
							break;
						case Hit h when h.HeroTurn:
							var back = h.Figures.Contains(Figure.Dos) ? 1 : 0;
							csv.Add($"{run},{index},{turn},{cast},{h.Damage},{h.Mult},{back},{(h.HpLeft <= 0 ? 1 : 0)},{h.Kind},{spell}");
							hits.Add((index, h.Damage, h.Mult, (double)h.Damage / Math.Max(1, h.Damage + h.HpLeft)));
							total += h.Damage;
							count++;
							break;
						case MultRaised:
							figures++;
							break;
						case TurnEnded t when t.Total > 0:
							turns.Add((index, t.Total, t.Mult, fight.StartEnemyHp, figures));
							break;
						case TurnStarted started:
							(turn, figures) = (started.Turn, 0);
							break;
					}
				}
				if (cast > 0 && count > 0)
					casts.Add((index, total, count));
			});
		}

		var dump = Environment.GetEnvironmentVariable("ARENA_SIM_HITS_CSV");
		if (!string.IsNullOrEmpty(dump))
			File.WriteAllLines(dump, csv);
		output.WriteLine($"hits {hits.Count}, casts {casts.Count}, turns {turns.Count}");
		Print("hit damage", hits.Select(h => (double)h.Damage));
		Print("hit Mult", hits.Select(h => (double)h.Mult));
		Print("hit share of target HP", hits.Select(h => h.OfHp));
		Print("cast total", casts.Select(c => (double)c.Total));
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
		output.WriteLine("turn tiers: " + Shares(turns.Select(t => Significance.OfTurn(Shipped.Rules, t.Total, t.FightHp))));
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
		double P(double q) => v[Math.Min(v.Length - 1, (int)(q * v.Length))];
		output.WriteLine($"{name,-24} n={v.Length,5}  p25={P(.25),8:0.##}  p50={P(.5),8:0.##}  p75={P(.75),8:0.##}  p90={P(.9),8:0.##}  p97={P(.97),8:0.##}  p99={P(.99),8:0.##}  max={v[^1],8:0.##}");
	}
}
