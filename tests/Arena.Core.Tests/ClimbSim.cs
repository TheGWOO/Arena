using Arena.Core.Content;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>A tuning report, not a rule test: runs only when <c>ARENA_SIM=1</c> (it takes minutes).</summary>
public sealed class SimFactAttribute : FactAttribute
{
	public SimFactAttribute()
	{
		if (Environment.GetEnvironmentVariable("ARENA_SIM") != "1")
			Skip = "A tuning report: set ARENA_SIM=1 to run it.";
	}
}

/// <summary>
/// Plays whole runs with <see cref="RunBot"/>, every archetype over several seeds, and prints what the climb looks
/// like: per step of the run, the turns, the HP lost, the deaths and the best turn; per archetype, the wins
/// (docs/design/climb.md). <c>ARENA_SIM=1 dotnet test --filter ClimbSim</c>; <c>ARENA_SIM_SEEDS</c> sets the seeds,
/// <c>ARENA_SIM_ENDLESS</c> how many stages of the endless climb a won run plays on.
/// </summary>
public class ClimbSim(ITestOutputHelper output)
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());


	[SimFact]
	public void Climb() => Report(WithRewards(WithStages(Shipped, Environment.GetEnvironmentVariable("ARENA_SIM_STAGES"),
		Environment.GetEnvironmentVariable("ARENA_SIM_ENDLESS_SCALE")), Environment.GetEnvironmentVariable("ARENA_SIM_REWARDS")));

	/// <summary>ARENA_SIM_REWARDS="s1n=upgrade,boss1=relic,…" overrides tableaux' rewards, to try a rhythm without editing tableaux.json.</summary>
	static GameContent WithRewards(GameContent content, string? rewards)
	{
		if (string.IsNullOrWhiteSpace(rewards))
			return content;
		var kinds = rewards.Split(',').Select(r => r.Split('=')).ToDictionary(r => r[0], r => Enum.Parse<Reward>(r[1], ignoreCase: true));
		var tableaux = content.Tableaux.Select(t => kinds.TryGetValue(t.Id, out var k) ? t with { Reward = k } : t).ToList();
		return new GameContent
		{
			Rules = content.Rules, Spells = content.Spells, Enemies = content.Enemies, Heroes = content.Heroes,
			Tableaux = tableaux, Relics = content.Relics, Shop = content.Shop, Archetypes = content.Archetypes, Run = content.Run,
		};
	}

	/// <summary>
	/// ARENA_SIM_STAGES="hp/damage,hp/damage,…" overrides the stages' percents, and ARENA_SIM_ENDLESS_SCALE="hp/damage"
	/// the endless climb's, to try factors without editing run.json.
	/// </summary>
	static GameContent WithStages(GameContent content, string? stages, string? endless)
	{
		if (string.IsNullOrWhiteSpace(stages) && string.IsNullOrWhiteSpace(endless))
			return content;
		var factors = (stages ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
			.Select(f => f.Split('/').Select(int.Parse).ToArray()).ToList();
		var climb = string.IsNullOrWhiteSpace(endless)
			? [content.Run.EndlessHpPercent, content.Run.EndlessDamagePercent]
			: endless.Split('/').Select(int.Parse).ToArray();
		var replaced = content.Run.Stages
			.Select((stage, i) => i < factors.Count ? stage with { HpPercent = factors[i][0], DamagePercent = factors[i][1] } : stage)
			.ToList();
		return new GameContent
		{
			Rules = content.Rules, Spells = content.Spells, Enemies = content.Enemies, Heroes = content.Heroes,
			Tableaux = content.Tableaux, Relics = content.Relics, Shop = content.Shop, Archetypes = content.Archetypes,
			Run = content.Run with { Stages = replaced, EndlessHpPercent = climb[0], EndlessDamagePercent = climb[1] },
		};
	}

	void Report(GameContent content)
	{
		var seeds = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_SEEDS"), out var n) ? n : 5;
		var endless = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_ENDLESS"), out var e) ? e : 0;
		// ARENA_SIM_HERO picks the hero (the first by default); every archetype of the content is a focus.
		var heroId = Environment.GetEnvironmentVariable("ARENA_SIM_HERO");
		var hero = content.Heroes.FirstOrDefault(h => h.Id == heroId) ?? content.Heroes[0];
		// ARENA_SIM_FOCUS="kit" (or a list of archetypes) replaces the focuses: kit keeps the starting kit (RunBot.Kit).
		var focusList = Environment.GetEnvironmentVariable("ARENA_SIM_FOCUS");
		// ARENA_SIM_BOSSES=N plays with what N bosses beaten across runs open (Unlocks): 0 is a first run.
		var open = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_BOSSES"), out var bosses) ? Unlocks.Archetypes(content, bosses) : null;
		var focuses = string.IsNullOrWhiteSpace(focusList)
			? content.Archetypes.Keys.Where(a => open is null || open.Contains(a)).Order(StringComparer.Ordinal).ToList()
			: focusList.Split(',').ToList();
		output.WriteLine($"hero {hero.Id}, stages {string.Join(" ", content.Run.Stages.Select(s => $"{s.HpPercent}/{s.DamagePercent}"))}, endless {content.Run.EndlessHpPercent}/{content.Run.EndlessDamagePercent}");
		var reports = new List<RunBot.Report>();
		foreach (var focus in focuses)
		{
			for (ulong seed = 1; seed <= (ulong)seeds; seed++)
				reports.Add(RunBot.Play(content, seed, focus, endless: endless, hero: hero, open: open));
		}

		output.WriteLine($"{reports.Count} runs, {seeds} seeds per archetype");
		output.WriteLine("archetype   won  reached  best turns");
		foreach (var group in reports.GroupBy(r => r.Focus))
		{
			var won = group.Count(r => r.Victory);
			var reached = string.Join(" ", group.Select(r => r.Reached));
			var best = string.Join(" ", group.Select(r => r.BestTurn));
			output.WriteLine($"{group.Key,-11} {won}/{group.Count()}  [{reached}]  [{best}]");
		}

		// Each fight line reads "id:Tt/-H/B": turns, HP lost, best cast.
		var fights = reports.SelectMany(r => r.Fights.Select((f, i) => (Step: i, Line: f, Run: r))).ToList();
		output.WriteLine("");
		output.WriteLine("step  fights  turns p50/p90/max  hp lost mean/max  deaths  best cast p50/max");
		foreach (var step in fights.GroupBy(f => f.Step).OrderBy(g => g.Key))
		{
			var parsed = step.Select(f => Parse(f.Line)).ToList();
			var turns = parsed.Select(p => p.Turns).OrderBy(t => t).ToList();
			var lost = parsed.Select(p => p.HpLost).ToList();
			var best = parsed.Select(p => p.Best).OrderBy(b => b).ToList();
			var deaths = step.Count(f => f.Run.Status != RunStatus.Won && f.Run.Fights.Count - 1 == f.Step);
			output.WriteLine($"{step.Key,4}  {parsed.Count,6}  {At(turns, 50),5}/{At(turns, 90)}/{turns[^1]}"
				+ $"  {lost.Average(),8:0.0}/{lost.Max()}  {deaths,6}  {At(best, 50),8}/{best[^1]}");
		}

		output.WriteLine("");
		output.WriteLine("tableau (to the final boss)  fights  turns p50/p90/max  hp lost mean/max  deaths");
		foreach (var group in fights.Where(f => f.Step < content.Run.Steps.Count).GroupBy(f => f.Line[..f.Line.IndexOf(':')]).OrderBy(g => g.Min(f => f.Step)).ThenBy(g => g.Key))
		{
			var parsed = group.Select(f => Parse(f.Line)).ToList();
			var turns = parsed.Select(p => p.Turns).OrderBy(t => t).ToList();
			var deaths = group.Count(f => f.Run.Status != RunStatus.Won && !f.Run.Victory && f.Run.Fights.Count - 1 == f.Step);
			output.WriteLine($"{group.Key,-8} {parsed.Count,6}  {At(turns, 50),5}/{At(turns, 90)}/{turns[^1]}"
				+ $"  {parsed.Average(p => p.HpLost),8:0.0}/{parsed.Max(p => p.HpLost)}  {deaths,6}");
		}

		var steps = content.Run.Steps.Count;
		var totals = reports.Select(r => r.Fights.Take(steps).Sum(f => Parse(f).Turns)).OrderBy(t => t).ToList();
		output.WriteLine("");
		output.WriteLine($"turns to the final boss's end p50/p90/max: {At(totals, 50)}/{At(totals, 90)}/{totals[^1]}");
		output.WriteLine($"won: {reports.Count(r => r.Victory)}/{reports.Count}");
		if (endless > 0)
			output.WriteLine($"stage reached by the won runs (from 1): {string.Join(" ", reports.Where(r => r.Victory).Select(r => r.Stage + 1).Order())}");
	}

	static (int Turns, int HpLost, long Best) Parse(string line)
	{
		var body = line[(line.IndexOf(':') + 1)..].Replace("(stall)", "");
		var parts = body.Split('/');
		return (int.Parse(parts[0].TrimEnd('t')), int.Parse(parts[1].TrimStart('-')), long.Parse(parts[2]));
	}

	static T At<T>(IReadOnlyList<T> sorted, int percent) => sorted[Math.Min(sorted.Count - 1, sorted.Count * percent / 100)];
}
