using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Game.View;

/// <summary>What the stage strip says. Reading it never opens a door or rolls an offer.</summary>
sealed record StageRoute(int Stage, int Step, IReadOnlyList<string> Labels, string Boss, string Hint, bool Promised)
{
	public static StageRoute Read(GameContent content, Run run)
	{
		// The shop still belongs to the last win. At the doors Leave has already moved the run on.
		var stage = run.Stage;
		var step = run.Step;
		if (run.Status is RunStatus.Reward or RunStatus.Shop or RunStatus.Pack)
		{
			step++;
			if (step == run.StepCount)
			{
				stage++;
				step = 0;
			}
		}

		var steps = content.Run.Stages[stage % run.StageCount].Steps;
		var labels = new List<string>();
		for (var i = 0; i < steps.Count; i++)
		{
			// A choice still ahead shows both rewards. Once taken the fight keeps its own door.
			var doors = steps[i];
			var taken = stage == run.Stage && i == run.Step && run.Status != RunStatus.Doors;
			labels.Add(taken ? Label(run.Fight.Tableau) :
				string.Join("/", doors.Select(id => Label(content.Tableau(id), doors.Count > 1)).Distinct()));
		}

		var last = steps[^1];
		var boss = last.Count == 1 && content.Tableau(last[0]) is { Boss: true } door ? door : null;
		var lead = boss is null ? null : Lead(content, boss);
		var hint = boss?.Crumble == true ? "Le bord cède"
			: lead?.Has(Quirk.Carapace) == true ? "Dos ou explosion"
			: lead?.Has(Quirk.FrontGuard) == true ? "Bloque de face" : "";
		return new StageRoute(stage, step, labels, lead?.Name ?? "Boss", hint,
			boss is not null && run.Status != RunStatus.Won && run.LegendaryPromised(boss));
	}

	// The content marks the tableau as a boss. Its one heavy enemy is the figure shown on the strip.
	static EnemyDef? Lead(GameContent content, TableauDef boss)
	{
		var heavy = string.Concat(boss.Layout).Select(content.EnemyByGlyph)
			.Where(e => e is { IsObject: false } && e.Has(Quirk.Heavy)).Distinct().ToList();
		return heavy.Count == 1 ? heavy[0] : null;
	}

	static string Label(TableauDef door, bool fork = false) => door.Boss ? "Boss" : door.Reward switch
	{
		Reward.Spell => "Sort",
		Reward.Upgrade => "Forge",
		Reward.Relic => "Relique",
		Reward.Rare => fork ? "Relique" : "Relique rare",
		_ => "Combat",
	};
}
