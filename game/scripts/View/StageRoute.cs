using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Game.View;

/// <summary>What the stage strip says. Reading it never opens a door or rolls an offer.</summary>
sealed record StageRoute(int Stage, int Step, IReadOnlyList<string> Labels, string Boss, string Hint, bool Promised,
	StageRoute.Budget? Plan)
{
	/// <summary>Prices to plan for, independent of the actual stock drawn after the next fight.</summary>
	public sealed record Budget(int Win, int Clean, int? Forge, int? RarePack);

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
		var next = run.NextDoors;
		var nextStep = stage != run.Stage ? 0 : run.Status == RunStatus.Doors ? run.Step : run.Step + 1;
		var labels = new List<string>();
		for (var i = 0; i < steps.Count; i++)
		{
			// A choice still ahead shows both rewards. Once taken the fight keeps its own door.
			if (stage == run.Stage && i == run.Step && run.Status != RunStatus.Doors)
			{
				labels.Add(Label(run.Fight.Tableau));
				continue;
			}
			var doors = i == nextStep && next.Count > 0 ? next : steps[i].Select(content.Tableau).ToList();
			labels.Add(string.Join("/", doors.Select(d => Label(d, doors.Count > 1)).Distinct()));
		}

		// During a boss's shop StageBoss still names the one we just beat.
		var boss = stage == run.Stage ? run.StageBoss
			: steps.SelectMany(s => s).Select(content.Tableau).FirstOrDefault(t => t.Boss);
		var lead = boss is null ? null : Lead(content, boss);
		var hint = HintFor(content, boss, lead);
		return new StageRoute(stage, step, labels, lead?.Name ?? "Boss", hint,
			boss is not null && run.Status != RunStatus.Won && run.LegendaryPromised(boss),
			run.Status is RunStatus.Shop or RunStatus.Doors ? Prices(run.ShopRules, next) : null);
	}

	static string HintFor(GameContent content, TableauDef? boss, EnemyDef? lead)
	{
		if (boss?.Crumble == true)
			return "Le bord cède";
		if (boss is not null && lead?.Has(Quirk.Carapace) == true)
			return string.Concat(boss.Layout).Any(c => content.EnemyByGlyph(c)?.Id == "tonneau")
				? "Dos ou tonneau" : "Dos ou impact";
		return lead?.Has(Quirk.FrontGuard) == true ? "Bloque de face" : "";
	}

	static Budget? Prices(ShopDef shop, IReadOnlyList<TableauDef> doors)
	{
		// Show a shared payout only if it holds for every door.
		if (doors.Count == 0 || doors.Any(d => d.Boss != doors[0].Boss))
			return null;
		var forge = doors.Any(d => d.Reward == Reward.Upgrade);
		var hard = doors.Any(d => !d.Boss && d.Reward == Reward.Rare);
		return new Budget(doors[0].Boss ? shop.GoldBoss : shop.GoldPerFight, shop.GoldClean,
			forge ? shop.UpgradePrice : null, hard ? shop.Packs.FirstOrDefault(p => p.Rare)?.Price : null);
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
