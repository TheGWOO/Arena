using Arena.Core.Content;
using Arena.Core.Fights;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>
/// Not a rule test: plays runs with <see cref="RunBot"/> and prints the distribution of hits, casts, turns and chains,
/// to place the significance ladder (docs/design/significance.md). Remove the skip, then
/// <c>dotnet test --filter SignificanceSim</c>; <c>ARENA_SIM_CSV</c> names a file to dump every hit into.
/// </summary>
public class SignificanceSim(ITestOutputHelper output)
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	static readonly string[] Focuses = ["choc", "ombre", "rafale", "artificier", "geomancien", "tireur", "sang"];

	[Fact(Skip = "A tuning report, about a minute: remove the skip to run it.")]
	public void Distributions()
	{
		var hits = new List<(int Fight, long Damage, long Mult, double OfHp)>();
		var casts = new List<(int Fight, long Total, int Hits)>();
		var turns = new List<(int Fight, long Total, long Mult, double OfFight, int Figures)>();
		var csv = new List<string> { "run,fight,turn,cast,damage,mult,dos,killed,kind,spell" };
		var turnIndex = 0;
		var castIndex = 0;
		foreach (var focus in Focuses)
		{
			for (ulong seed = 1; seed <= 3; seed++)
			{
				var log = new List<FightEvent>();
				RunBot.Play(Shipped, seed, focus, log);
				var fight = 0;
				long fightHp = 1;
				long castTotal = 0;
				var castHits = 0;
				var figures = 0;
				var inCast = false;
				var spellId = "";
				void CloseCast()
				{
					if (inCast && castHits > 0)
						casts.Add((fight, castTotal, castHits));
					(castTotal, castHits, inCast) = (0, 0, false);
				}
				foreach (var e in log)
				{
					switch (e)
					{
						case RunBot.FightMarker m:
							(fight, fightHp) = (m.Index, Math.Max(1, m.EnemyHp));
							break;
						case SpellCast sc:
							spellId = sc.Spell.Id;
							csv.Add($"{focus}{seed},{fight},{turnIndex},{castIndex + 1},0,0,0,0,Cast,{spellId}");
							CloseCast();
							inCast = true;
							castIndex++;
							break;
						case Hit h when h.HeroTurn:
							csv.Add($"{focus}{seed},{fight},{turnIndex},{castIndex},{h.Damage},{h.Mult},{(h.Figures.Count > 0 ? 1 : 0)},{(h.HpLeft <= 0 ? 1 : 0)},{h.Kind},{spellId}");
							hits.Add((fight, h.Damage, h.Mult, (double)h.Damage / Math.Max(1, h.Damage + h.HpLeft)));
							castTotal += h.Damage;
							castHits++;
							break;
						case MultRaised:
							figures++;
							break;
						case TurnEnded t:
							CloseCast();
							if (t.Total > 0)
								turns.Add((fight, t.Total, t.Mult, (double)t.Total / fightHp, figures));
							figures = 0;
							turnIndex++;
							break;
						case TurnStarted or FightEnded:
							CloseCast();
							break;
					}
				}
			}
		}

		var dump = Environment.GetEnvironmentVariable("ARENA_SIM_CSV");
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
		Print("turn share of fight HP", turns.Select(t => t.OfFight));
		for (var f = 0; f < 7; f++)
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
		output.WriteLine("turn tiers: " + Shares(turns.Select(t => Significance.OfTurn(Shipped.Rules, (long)(t.OfFight * 1_000_000), 1_000_000))));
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
