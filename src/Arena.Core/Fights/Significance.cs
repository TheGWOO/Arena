using Arena.Core.Content;

namespace Arena.Core.Fights;

/// <summary>How loud a moment should be: sound and picture scale on the same tiers (docs/design/significance.md).</summary>
public enum Tier
{
	/// <summary>A plain hit (×1), a small turn: no celebration.</summary>
	Quiet,

	/// <summary>A figure counts (×2 and up), a good turn.</summary>
	Low,

	/// <summary>A chain, a big turn.</summary>
	High,

	/// <summary>The rare peak.</summary>
	Peak,
}

/// <summary>Classifies hits, turns and records by what the player built, not by raw numbers, which escalate over a run.</summary>
public static class Significance
{
	/// <summary>A hit, by the Mult it used.</summary>
	public static Tier OfHit(Rules rules, long mult) =>
		mult >= rules.BlazeMult ? Tier.Peak
		: mult >= rules.ChainMult ? Tier.High
		: mult >= 2 ? Tier.Low
		: Tier.Quiet;

	/// <summary>A turn, by its total as a percentage of the fight's enemy HP at the fight's start.</summary>
	public static Tier OfTurn(Rules rules, long total, long fightHp)
	{
		if (total <= 0)
			return Tier.Quiet;
		var percent = total * 100.0 / Math.Max(1, fightHp);
		return percent >= rules.HugeTurn ? Tier.Peak
			: percent >= rules.BigTurn ? Tier.High
			: percent >= rules.GoodTurn ? Tier.Low
			: Tier.Quiet;
	}

	/// <summary>A record worth showing: beats the run's best by the rules' margin. The run's first best is no record.</summary>
	public static bool IsRecord(Rules rules, long total, long best) =>
		best > 0 && total * 100 >= best * rules.RecordGain;
}
