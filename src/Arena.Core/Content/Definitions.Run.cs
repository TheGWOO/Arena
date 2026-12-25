using Arena.Core.Grid;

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
public sealed record StageDef(int HpPercent, int DamagePercent, IReadOnlyList<IReadOnlyList<string>> Steps)
{
	public Interception? Interception { get; init; }
}

/// <summary>Fighting the escort at this fork leaves the stage boss alone.</summary>
public sealed record Interception(string Enemy, string Door, string SoloBoss)
{
	public DepotDef? Depot { get; init; }
}

/// <summary>Alternative exit at the second convoy forge, with the same interception choice.</summary>
public sealed record DepotDef(string Boss, string SoloBoss)
{
	internal static readonly Cell Crate = new(2, 2);
}

/// <summary>Boards that change together. Each alternative replaces the listed boards one for one.</summary>
public sealed record Variation(IReadOnlyList<string> Boards, IReadOnlyList<IReadOnlyList<string>> Alternatives);

/// <summary>
/// The run: its stages, then the endless climb, whose every stage grows the enemies by the endless percents on top of
/// the last stage's. <see cref="Heart"/> is the max HP a boss gives.
/// </summary>
public sealed record RunDef(IReadOnlyList<StageDef> Stages, int EndlessHpPercent = 100, int EndlessDamagePercent = 100, int Heart = 0)
{
	public IReadOnlyList<Variation> Variations { get; init; } = [];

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
public sealed record PackDef(string Id, string Name, int Price, PackKind Kind, string Zone, int Size, Rarity Rarity = Rarity.Common)
{
	/// <summary>Holds rare relics or above.</summary>
	public bool Rare => Rarity >= Rarity.Rare;
}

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

/// <summary>One extra action on a held spell at a hard shop, starting at a one-based stage.</summary>
public sealed record EngravingRules(int FromStage, int Price, int Push);

/// <summary>The economy between fights (prototype defaults, in <c>game/content/shop.json</c>).</summary>
/// <param name="GoldBoss">What a won boss pays, instead of <see cref="GoldPerFight"/>.</param>
/// <param name="LootSize">How many free offers a won fight gives.</param>
/// <param name="PactMaxHpFloor">A pact is offered only if it leaves at least this much max HP.</param>
/// <param name="UpgradePrice">What an upgrade costs at the forge.</param>
public sealed record ShopDef(
	int GoldStart,
	int GoldPerFight,
	int GoldClean,
	int SpellPrice,
	int RelicPrice,
	int RerollPrice,
	int RerollStep,
	int RestPrice,
	int RestHeal,
	int Cards,
	int LootSize,
	int PactMaxHpFloor,
	UpgradeRules Upgrades,
	RarityRules Rarity,
	IReadOnlyList<PackDef> Packs,
	IReadOnlyList<PactDef> Pacts,
	int GoldBoss = 0,
	int UpgradePrice = 0)
{
	public static readonly ShopDef None = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, new UpgradeRules(0, 0, 0, 0, 0), RarityRules.Flat, [], []);

	/// <summary>Spells sharing a primary action map to the first spell in their group. Others stand alone.</summary>
	public IReadOnlyDictionary<string, string> SharedActions { get; init; } = new Dictionary<string, string>();
	public EngravingRules? Engraving { get; init; }

	/// <summary>Guaranteed gold on victory, before any clean bonus.</summary>
	public int GoldFor(TableauDef door) => door.Boss ? GoldBoss : GoldPerFight;

	public string ActionOf(SpellDef spell) => SharedActions.GetValueOrDefault(spell.Id, spell.Id);

	/// <summary>What an offer costs in the shop: its kind's price, plus its tier's.</summary>
	public int PriceOf(bool spell, Rarity rarity) => (spell ? SpellPrice : RelicPrice) + Rarity.Surcharge(rarity);
}

/// <summary>
/// How often each tier is offered (docs/design/pool.md, « Rarity »). Spells, and relics below rare, are drawn by
/// weight; a rare relic has its own card (a shop's first, one time in <see cref="RareOdds"/>; one in each loot of the
/// hard doors and the bosses); a legendary comes from a boss's loot only, one time in <see cref="LegendaryOdds"/>, and
/// surely by the run's <see cref="LegendaryBy"/>th boss if none was shown yet.
/// </summary>
public sealed record RarityRules(
	int CommonWeight,
	int UncommonWeight,
	int RareWeight,
	int UncommonPrice,
	int RarePrice,
	int RareOdds,
	int LegendaryOdds,
	int LegendaryBy)
{
	/// <summary>Every tier as likely, no surcharge, no legendary.</summary>
	public static readonly RarityRules Flat = new(1, 1, 1, 0, 0, 1, 1, 0);

	public int Weight(Rarity rarity) => rarity switch
	{
		Rarity.Common => CommonWeight,
		Rarity.Uncommon => UncommonWeight,
		_ => RareWeight,
	};

	public int Surcharge(Rarity rarity) => rarity switch
	{
		Rarity.Uncommon => UncommonPrice,
		Rarity.Rare or Rarity.Legendary => RarePrice,
		_ => 0,
	};
}
