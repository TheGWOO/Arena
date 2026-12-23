using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Game.View;

/// <summary>The hand's progress and the run panel's forecast. Reading it never opens a door or rolls an offer.</summary>
sealed record StageRoute(int Stage, int Step, int StepCount, string Boss, long BossHp, string Hint, bool Promised,
	StageRoute.Budget? Plan, IReadOnlyList<long> DoorHp)
{
	public (string Door, string Escort, long SoloHp)? Fork { get; init; }
	public string? Company { get; init; }

	/// <summary>Prices to plan for, independent of the actual stock drawn after the next fight.</summary>
	public sealed record Budget(int Win, int Clean, int? Forge, int? RarePack);

	public static StageRoute Read(GameContent content, Run run)
	{
		var (stage, step, boss, hp) = run.ForecastStage();
		var steps = content.Run.Stages[stage % run.StageCount].Steps;
		var next = run.Status is RunStatus.Reward or RunStatus.Shop or RunStatus.Pack or RunStatus.Doors ? run.NextDoors : [];
		var lead = boss is null ? null : Lead(content, boss);
		var hint = HintFor(content, boss, lead);
		var choice = content.Run.Stages[stage % run.StageCount].Interception;
		return new StageRoute(stage, step, steps.Count, lead?.Name ?? "Boss", hp, hint,
			boss is not null && run.Status != RunStatus.Won && run.LegendaryPromised(boss),
			Prices(run.ShopRules, next), next.Select(door => door.Boss ? hp : run.DoorHp(door)).ToList())
		{
			Fork = choice is null ? null : run.InterceptionAhead(),
			Company = choice is null ? null : boss?.Id == choice.SoloBoss ? "seul" : $"et le {content.Enemies[choice.Enemy].Name}",
		};
	}

	static string HintFor(GameContent content, TableauDef? boss, EnemyDef? lead)
	{
		if (boss?.Crumble == true)
			return "Le bord du plateau s’effondre.";
		if (boss is not null && lead?.Has(Quirk.Carapace) == true)
			return string.Concat(boss.Layout).Any(c => content.EnemyByGlyph(c)?.Id == "tonneau")
				? "Brise sa carapace de dos ou avec un tonneau."
				: "Brise sa carapace de dos ou par collision.";
		return lead?.Has(Quirk.FrontGuard) == true ? "Décale-toi ou frappe deux fois de face." : "";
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

	// The boss tableau's one heavy enemy supplies its name.
	static EnemyDef? Lead(GameContent content, TableauDef boss)
	{
		var heavy = string.Concat(boss.Layout).Select(content.EnemyByGlyph)
			.Where(e => e is { IsObject: false } && e.Has(Quirk.Heavy)).Distinct().ToList();
		return heavy.Count == 1 ? heavy[0] : null;
	}

	public static string Feat(Challenge challenge) => challenge switch
	{
		Challenge.Pair => "2 ennemis en 1 sort",
		Challenge.Back => "Frappe de dos",
		Challenge.Impact => "Blesse par choc",
		_ => "",
	};

	public static string Label(TableauDef door) => door.Boss ? "Boss" : door.Reward switch
	{
		Reward.Spell => "Sort",
		Reward.Upgrade => "Forge",
		Reward.Relic or Reward.Rare => "Relique",
		_ => "Combat",
	};
}
