using Arena.Core.Content;

namespace Arena.Core.Runs;

/// <summary>
/// What is open from one run to the next (docs/design/pool.md, « Exposure »): an archetype opens once the player has
/// beaten its <see cref="ArchetypeDef.Unlock"/> bosses, across all runs; a hero, once every spell of its bar is open.
/// The count is the game's to keep.
/// </summary>
public static class Unlocks
{
	/// <summary>The archetypes open after this many bosses beaten.</summary>
	public static IReadOnlySet<string> Archetypes(GameContent content, int bosses) =>
		content.Archetypes.Values.Where(a => a.Unlock <= bosses).Select(a => a.Id).ToHashSet();

	/// <summary>The heroes open after this many bosses beaten, in their file's order.</summary>
	public static IReadOnlyList<HeroDef> Heroes(GameContent content, int bosses)
	{
		var open = Archetypes(content, bosses);
		return content.Heroes.Where(h => h.Bar.All(id => content.Spells[id].Zones.All(open.Contains))).ToList();
	}

	/// <summary>The archetypes that open between two counts: what a run's bosses just opened, for its end.</summary>
	public static IReadOnlyList<ArchetypeDef> Opened(GameContent content, int before, int after) =>
		content.Archetypes.Values.Where(a => a.Unlock > before && a.Unlock <= after).ToList();

	/// <summary>How many bosses open everything.</summary>
	public static int All(GameContent content) => content.Archetypes.Values.Select(a => a.Unlock).DefaultIfEmpty(0).Max();
}
