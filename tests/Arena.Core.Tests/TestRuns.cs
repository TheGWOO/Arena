using Arena.Core.Content;

namespace Arena.Core.Tests;

/// <summary>Control prices, draws or budgets before starting a run, keeping the real shop and combat rules.</summary>
static class TestRuns
{
	public static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	public static GameContent WithShop(ShopDef shop) => new()
	{
		Rules = Shipped.Rules, Spells = Shipped.Spells, Enemies = Shipped.Enemies, Heroes = Shipped.Heroes,
		Relics = Shipped.Relics, Shop = shop, Archetypes = Shipped.Archetypes,
		Tableaux = Shipped.Tableaux, Run = Shipped.Run,
	};
}
