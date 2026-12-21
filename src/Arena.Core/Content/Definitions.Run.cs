namespace Arena.Core.Content;

/// <summary>A kind of reward: what a won fight offers, or what a pact gives.</summary>
public enum Reward
{
	None,

	/// <summary>A spell for the bar.</summary>
	Spell,

	/// <summary>A relic.</summary>
	Relic,

	/// <summary>An upgrade of a spell held.</summary>
	Upgrade,

	/// <summary>A rare relic (the hard door, the boss).</summary>
	Rare,
}

/// <summary>
/// A stage of the climb (docs/design/climb.md): its steps in order, each holding the doors (tableaux) the next fight is
/// picked from, and how much it grows the enemies, in percent.
/// </summary>
public sealed record StageDef(int HpPercent, int DamagePercent, IReadOnlyList<IReadOnlyList<string>> Steps);

/// <summary>
/// The run: its stages, then the endless climb, whose every stage grows the enemies by the endless percents on top of
/// the last stage's. <see cref="Heart"/> is the max HP a boss gives.
/// </summary>
public sealed record RunDef(IReadOnlyList<StageDef> Stages, int EndlessHpPercent = 100, int EndlessDamagePercent = 100, int Heart = 0)
{
	/// <summary>Every step of the stages, in order: the beaten last one wins the run. Computed, so <c>with</c> keeps it true.</summary>
	public IReadOnlyList<IReadOnlyList<string>> Steps => Stages.SelectMany(s => s.Steps).ToList();
}

/// <summary>What a pack holds.</summary>
public enum PackKind
{
	/// <summary>Spells and relics.</summary>
	Any,
	Spell,
	Relic,
}

/// <summary>A pack sold in the shop: open it to pick one of <see cref="Size"/> spells or relics, or none.</summary>
/// <param name="Zone">Only items of this zone, or any zone if empty.</param>
public sealed record PackDef(string Id, string Name, int Price, PackKind Kind, string Zone, int Size, bool Rare);

/// <summary>
/// A pact: a sacrifice the shop offers, never forced. It costs HP, max HP or a harder next fight, and gives gold, a
/// relic or an upgrade (<see cref="Gain"/>: never a spell).
/// </summary>
public sealed record PactDef(string Id, string Name, int Hp, int MaxHp, int EnemyHp, int Gold, Reward Gain);

/// <summary>
/// How upgrades are offered: <see cref="Offers"/> of them, on different spells while there are enough. +Base gives
/// <see cref="BasePercent"/> % of the spell's Base (at least <see cref="BaseMin"/>); +1 use stops at
/// <see cref="MaxUses"/>, +1 range at <see cref="MaxRange"/>.
/// </summary>
public sealed record UpgradeRules(int Offers, int BaseMin, int BasePercent, int MaxUses, int MaxRange);

/// <summary>The economy between fights (prototype defaults, in <c>game/content/shop.json</c>).</summary>
/// <param name="GoldBoss">What a won boss pays, instead of <see cref="GoldPerFight"/>.</param>
/// <param name="LootSize">How many free offers a won fight gives.</param>
/// <param name="RareOdds">A shop's relic card is rare one time in this many.</param>
/// <param name="PactMaxHpFloor">A pact is offered only if it leaves at least this much max HP.</param>
/// <param name="UpgradePrice">What an upgrade costs at the forge.</param>
public sealed record ShopDef(
	int GoldStart,
	int GoldPerFight,
	int GoldClean,
	int SpellPrice,
	int RelicPrice,
	int RarePrice,
	int RerollPrice,
	int RerollStep,
	int RestPrice,
	int RestHeal,
	int Cards,
	int LootSize,
	int RareOdds,
	int PactMaxHpFloor,
	UpgradeRules Upgrades,
	IReadOnlyList<PackDef> Packs,
	IReadOnlyList<PactDef> Pacts,
	int GoldBoss = 0,
	int UpgradePrice = 0)
{
	public static readonly ShopDef None = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, new UpgradeRules(0, 0, 0, 0, 0), [], []);
}
