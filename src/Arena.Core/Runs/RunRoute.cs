using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Random;

namespace Arena.Core.Runs;

/// <summary>Resolve the seeded boards once. An interception changes only the chosen stage's last door.</summary>
sealed class RunRoute
{
	readonly GameContent content;
	readonly List<(int Stage, int Step, IReadOnlyList<TableauDef> Doors)> steps = [];
	readonly TableauDef?[] bosses;
	readonly long[] referenceHp;
	readonly Dictionary<int, IReadOnlyList<TableauDef>> intercepted = [];
	IReadOnlyList<TableauDef>? depot;

	public RunRoute(GameContent content, ulong seed)
	{
		this.content = content;
		var random = new Pcg32(seed, stream: 1030);
		var replacements = new Dictionary<string, string>();
		foreach (var group in content.Run.Variations)
		{
			var choice = random.NextBelow(group.Alternatives.Count + 1);
			if (choice > 0)
				foreach (var (id, board) in group.Boards.Zip(group.Alternatives[choice - 1]))
					replacements.Add(id, board);
		}

		var stages = content.Run.Stages;
		bosses = new TableauDef?[stages.Count];
		referenceHp = new long[stages.Count];
		for (var stage = 0; stage < stages.Count; stage++)
		{
			var plan = stages[stage].Steps;
			for (var step = 0; step < plan.Count; step++)
			{
				var doors = plan[step].Select(id => content.Tableau(replacements.GetValueOrDefault(id, id))).ToArray();
				bosses[stage] ??= Array.Find(doors, d => d.Boss);
				steps.Add((stage, step, Array.AsReadOnly(doors)));
			}
			// Use the original escort and no pact when scaling later cycles.
			if (bosses[stage] is { } boss)
				referenceHp[stage] = Fight.StartingEnemyHp(content, boss, ScaleOf(stage));
		}
	}

	public int FightCount => steps.Count;

	public (int Stage, int Step, int Defined) Place(int index)
	{
		var (defined, step, _) = steps[index % FightCount];
		return (index / FightCount * bosses.Length + defined, step, defined);
	}

	public IReadOnlyList<TableauDef> DoorsAt(int index)
	{
		var (stage, step, defined) = Place(index);
		if (step == content.Run.Stages[defined].Steps.Count - 1 && ChosenBoss(stage) is { } chosen)
			return chosen;
		return steps[index % FightCount].Doors;
	}

	public void Enter(int index, TableauDef door)
	{
		var (stage, step, defined) = Place(index);
		var plan = content.Run.Stages[defined];
		if (plan.Interception is { } choice && step == plan.Steps.Count - 2 && door.Id == choice.Door)
			intercepted[stage] = [content.Tableau(choice.SoloBoss)];
	}

	public DepotDef? Depot => content.Run.Stages[^1].Interception?.Depot;
	public bool DepotSelected => depot is not null;

	public void ToggleDepot(DepotDef choice)
	{
		var solo = intercepted.ContainsKey(bosses.Length - 1);
		depot = DepotSelected ? null : [content.Tableau(solo ? choice.SoloBoss : choice.Boss)];
	}

	// Override only the first visit. Keep the fork choice intact when toggling back.
	IReadOnlyList<TableauDef>? ChosenBoss(int stage) =>
		stage == bosses.Length - 1 && depot is not null ? depot : intercepted.GetValueOrDefault(stage);

	public TableauDef? BossOf(int stage) => ChosenBoss(stage)?[0] ?? bosses[stage % bosses.Length];

	public long BossHp(int stage) => BossOf(stage) is { } boss ? EnemyHp(boss, stage) : 0;

	public long EnemyHp(TableauDef door, int stage) => Fight.StartingEnemyHp(content, door, ScaleOf(stage));

	/// <summary>
	/// A stage's scale: its own, or in the endless climb, the replayed stage's own HP scale grown so its boss has the
	/// final boss's HP times the endless growth, and the last stage's damage grown by the endless percents. The
	/// tableaux keep the notches made for their stage: stage 1's, at stage 3's scale, would be a wall.
	/// </summary>
	public Scale ScaleOf(int stage)
	{
		var run = content.Run;
		var last = run.Stages.Count - 1;
		if (stage <= last)
			return new Scale(run.Stages[stage].HpPercent, run.Stages[stage].DamagePercent, stage);
		double growth = 1;
		long damage = run.Stages[last].DamagePercent;
		for (var s = last; s < stage; s++)
		{
			growth = Math.Min(MaxPercent, growth * run.EndlessHpPercent / 100);
			damage = Math.Min(MaxPercent, damage * run.EndlessDamagePercent / 100);
		}
		var replayed = stage % run.Stages.Count;
		var own = referenceHp[replayed];
		var hp = own > 0
			? run.Stages[replayed].HpPercent * (double)referenceHp[last] / own * growth
			: run.Stages[last].HpPercent * growth;
		return new Scale((int)Math.Min(MaxPercent, Math.Round(hp)), (int)damage, stage);
	}

	/// <summary>The endless climb's growth stops here, so a fight's numbers stay within an int.</summary>
	const long MaxPercent = 1_000_000;
}
