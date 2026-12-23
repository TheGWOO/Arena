using Arena.Core.Content;

namespace Arena.Core.Tests;

/// <summary>Control prices, draws or budgets before starting a run, keeping the real shop and combat rules.</summary>
static class TestRuns
{
	public static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	public static GameContent WithShop(ShopDef shop) => WithShop(Shipped, shop);

	public static GameContent WithShop(GameContent source, ShopDef shop) => new()
	{
		Rules = source.Rules, Spells = source.Spells, Enemies = source.Enemies, Heroes = source.Heroes,
		Relics = source.Relics, Shop = shop, Archetypes = source.Archetypes,
		Tableaux = source.Tableaux, Run = source.Run,
	};
}
