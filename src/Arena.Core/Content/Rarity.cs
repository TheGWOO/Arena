namespace Arena.Core.Content;

/// <summary>
/// A tier of rarity (docs/design/pool.md, « Rarity »): how rare a spell, a relic or a pack is, and so where it comes
/// from and how often. Ordered: a higher tier is rarer.
/// </summary>
public enum Rarity
{
	/// <summary>The build's bricks: shown everywhere.</summary>
	Common,

	/// <summary>A piece that ties a loop: shown less often.</summary>
	Uncommon,

	/// <summary>A multiplier that makes a build: earned at the hard doors and the bosses.</summary>
	Rare,

	/// <summary>Bends the run's rules: a boss's, once or twice a run.</summary>
	Legendary,
}

public sealed partial class GameContent
{
	static readonly Dictionary<string, Rarity> Rarities = new()
	{
		["common"] = Rarity.Common,
		["uncommon"] = Rarity.Uncommon,
		["rare"] = Rarity.Rare,
		["legendary"] = Rarity.Legendary,
	};
}
