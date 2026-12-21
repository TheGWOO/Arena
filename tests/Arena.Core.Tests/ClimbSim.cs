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
/// (docs/design/climb.md). <c>ARENA_SIM=1 dotnet test --filter ClimbSim</c>; <c>ARENA_SIM_SEEDS</c> sets the seeds.
/// </summary>
public class ClimbSim(ITestOutputHelper output)
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	static readonly string[] Focuses = ["choc", "ombre", "rafale", "artificier", "geomancien", "tireur", "sang"];

	[SimFact]
	public void Climb() => Report(Shipped);

	/// <summary>
	/// A throwaway draft of the arc of climb.md on today's tableaux: three stages of three fights, enemy HP ×1, ×3, ×9 by default.
	/// No damage scaling, no heart, no rare reward yet (they need the core).
	/// </summary>
	[SimFact]
	public void ArcDraft()
	{
		// A stage's tableaux and their total enemy HP at stage 1: ARENA_SIM_NOTCHES, opener, door, hard door, boss.
		var notches = (Environment.GetEnvironmentVariable("ARENA_SIM_NOTCHES") ?? "70,110,150,250").Split(',').Select(int.Parse).ToArray();
		string[][] stages = [["f1", "f2", "f3b", "boss"], ["f3", "f4b", "f4", "boss"], ["f5", "f5b", "f6", "boss"]];
		// Stage factors in percent: ARENA_SIM_FACTORS, e.g. "100,300,900".
		var factors = (Environment.GetEnvironmentVariable("ARENA_SIM_FACTORS") ?? "100,300,900").Split(',').Select(int.Parse).ToArray();
		var tableaux = new List<TableauDef>();
		var steps = new List<IReadOnlyList<string>>();
		for (var s = 0; s < stages.Length; s++)
		{
			var ids = new List<string>();
			foreach (var (id, total) in stages[s].Zip(notches))
			{
				var t = Shipped.Tableau(id);
				var baseHp = t.Layout.SelectMany(r => r).Select(Shipped.EnemyByGlyph).Where(e => e is { IsObject: false }).Sum(e => e!.Hp);
				var reward = t.Boss ? Reward.Relic : t.Reward;
				tableaux.Add(t with { Id = $"s{s + 1}{id}", HpPercent = (int)(total * factors[s] * 1L / baseHp), Reward = reward });
				ids.Add($"s{s + 1}{id}");
			}
			steps.Add([ids[0]]);
			steps.Add([ids[1], ids[2]]);
			steps.Add([ids[3]]);
		}
		var draft = new GameContent
		{
			Rules = Shipped.Rules, Spells = Shipped.Spells, Enemies = Shipped.Enemies, Heroes = Shipped.Heroes,
			Relics = Shipped.Relics, Shop = Shipped.Shop, Tableaux = tableaux, Run = new RunDef(steps),
		};
		Report(draft);
	}

	void Report(GameContent content)
	{
		var seeds = int.TryParse(Environment.GetEnvironmentVariable("ARENA_SIM_SEEDS"), out var n) ? n : 5;
		var reports = new List<RunBot.Report>();
		foreach (var focus in Focuses)
		{
			for (ulong seed = 1; seed <= (ulong)seeds; seed++)
				reports.Add(RunBot.Play(content, seed, focus));
		}

		output.WriteLine($"{reports.Count} runs, {seeds} seeds per archetype");
		output.WriteLine("archetype   won  reached  best turns");
		foreach (var group in reports.GroupBy(r => r.Focus))
		{
			var won = group.Count(r => r.Status == RunStatus.Won);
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

		var totals = reports.Select(r => r.Fights.Sum(f => Parse(f).Turns)).OrderBy(t => t).ToList();
		output.WriteLine("");
		output.WriteLine($"turns per run p50/p90/max: {At(totals, 50)}/{At(totals, 90)}/{totals[^1]}");
		output.WriteLine($"won: {reports.Count(r => r.Status == RunStatus.Won)}/{reports.Count}");
	}

	static (int Turns, int HpLost, long Best) Parse(string line)
	{
		var body = line[(line.IndexOf(':') + 1)..].Replace("(stall)", "");
		var parts = body.Split('/');
		return (int.Parse(parts[0].TrimEnd('t')), int.Parse(parts[1].TrimStart('-')), long.Parse(parts[2]));
	}

	static T At<T>(IReadOnlyList<T> sorted, int percent) => sorted[Math.Min(sorted.Count - 1, sorted.Count * percent / 100)];
}
