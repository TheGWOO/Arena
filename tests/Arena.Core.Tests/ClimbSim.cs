using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>
/// Plays whole runs with <see cref="RunBot"/>, every archetype over several seeds, and prints what the climb looks
/// like: per step of the run, the turns, the HP lost, deaths, stalls and the best turn; per archetype, the wins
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
		var seeds = SimFactAttribute.Seeds(5);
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

		var fights = reports.SelectMany(r => r.Fights.Select((fight, i) => (Step: i, Fight: fight))).ToList();
		void Summary(string label, IEnumerable<RunBot.Encounter> rows)
		{
			var group = rows.ToList();
			var turns = group.Select(f => f.Turns).Order().ToList();
			var lost = group.Select(f => f.Result.HpLost).ToList();
			var best = group.Select(f => f.Result.BestTurn).Order().ToList();
			var deaths = group.Count(f => f.Result.Status == FightStatus.Lost);
			output.WriteLine($"{label,-8} {group.Count,6}  {At(turns, 50),5}/{At(turns, 90)}/{turns[^1]}"
				+ $"  {lost.Average(),8:0.0}/{lost.Max()}  {deaths,6} {group.Count(f => f.Stalled),6}  {At(best, 50),8}/{best[^1]}");
		}

		const string columns = "fights  turns p50/p90/max  hp lost mean/max  deaths stalls  best turn p50/max";
		output.WriteLine($"step     {columns}");
		foreach (var step in fights.GroupBy(f => f.Step).OrderBy(g => g.Key))
			Summary(step.Key.ToString(), step.Select(f => f.Fight));

		var steps = content.Run.Steps.Count;
		output.WriteLine($"tableau  {columns} (through the final boss)");
		foreach (var group in fights.Where(f => f.Step < steps).GroupBy(f => f.Fight.Board).OrderBy(g => g.Min(f => f.Step)).ThenBy(g => g.Key))
			Summary(group.Key, group.Select(f => f.Fight));

		var totals = reports.Select(r => r.Fights.Take(steps).Sum(f => f.Turns)).Order().ToList();
		output.WriteLine($"turns played through victory, defeat or stall p50/p90/max: {At(totals, 50)}/{At(totals, 90)}/{totals[^1]}");
		output.WriteLine($"won: {reports.Count(r => r.Victory)}/{reports.Count}");
		if (endless > 0)
			output.WriteLine($"stage reached by the won runs (from 1): {string.Join(" ", reports.Where(r => r.Victory).Select(r => r.Stage + 1).Order())}");
	}

	static T At<T>(IReadOnlyList<T> sorted, int percent) => sorted[Math.Min(sorted.Count - 1, sorted.Count * percent / 100)];
}
