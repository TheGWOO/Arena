using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

public class ShopStockTests
{
	static readonly GameContent Content = GameContent.Load(DirectorySource.FindRepositoryContent());
	static readonly IReadOnlySet<string> FirstRun = Unlocks.Archetypes(Content, 0);

	static Run Shop(GameContent content, ulong seed)
	{
		var run = Run.Start(content, seed, open: FirstRun);
		run.Win();
		run.Choose(1);
		return run;
	}

	static string Key(Offer offer) => $"{offer.Id}/{offer.Upgrade?.Kind}";
	static IEnumerable<string> Shelf(Run run) => run.Cards.OfType<Offer>().Select(Key);

	[Theory]
	[InlineData(0, 0)]
	[InlineData(1, 0)]
	[InlineData(1, 1)]
	[InlineData(2, 0)]
	public void The_counter_has_a_different_selection_from_the_loot(int step, int door)
	{
		for (ulong seed = 1; seed <= 30; seed++)
		{
			var run = Run.Start(Content, seed, step, open: FirstRun, door: door);
			run.Win();
			var loot = run.Offers.Select(Key).ToList();
			if (seed % 2 == 0)
				run.Choose(1);
			else
				run.Skip();
			Assert.Equal(Content.Shop.Cards, run.Cards.Count);
			Assert.Empty(loot.Intersect(Shelf(run)));
		}
	}

	[Fact]
	public void The_first_pack_is_plain_full_and_set_aside_even_across_rerolls()
	{
		var content = TestRuns.WithShop(Content.Shop with
		{
			GoldStart = Content.Shop.Packs.Max(p => p.Price) + 2 * Content.Shop.RerollPrice + Content.Shop.RerollStep,
		});
		for (ulong seed = 1; seed <= 20; seed++)
		{
			var run = Shop(content, seed);
			var other = Shop(content, seed);
			var pack = Assert.IsType<PackDef>(run.Pack);
			Assert.Equal(PackKind.Spell, pack.Kind);
			Assert.Empty(pack.Zone);
			other.OpenPack();
			Assert.Equal(pack.Size, other.Offers.Count);
			var sealedItems = other.Offers.Select(Key).ToList();
			var first = Shelf(run).ToList();
			Assert.Empty(first.Intersect(sealedItems));
			run.Reroll();
			Assert.Empty(first.Intersect(Shelf(run)));
			Assert.Empty(Shelf(run).Intersect(sealedItems));
			run.Reroll();
			Assert.Empty(Shelf(run).Intersect(sealedItems));
			run.OpenPack();
			Assert.Equal(sealedItems, run.Offers.Select(Key));
			run.Choose(0);
			Assert.DoesNotContain(sealedItems[0], Shelf(run));
		}
	}

	[Fact]
	public void Saving_instead_of_buying_a_spell_funds_the_hard_doors_rare_pack()
	{
		var content = TestRuns.WithShop(Content.Shop with
		{
			GoldStart = 10, GoldPerFight = 0, GoldClean = 0, SpellPrice = 4,
			Rarity = Content.Shop.Rarity with { UncommonPrice = 0, RarePrice = 0 },
			Packs = Content.Shop.Packs.Select(p => p with { Price = p.Rare ? 9 : 7 }).ToArray(),
		});
		var saver = Shop(content, 1);
		var buyer = Shop(content, 1);
		buyer.Buy(0);
		Assert.False(buyer.CanOpenPack);
		Assert.True(saver.CanOpenPack);

		foreach (var run in new[] { saver, buyer })
		{
			run.Leave();
			run.ChooseDoor(1);
			run.Win();
			run.Skip();
			Assert.True(run.Pack?.Rare);
		}
		Assert.False(buyer.CanOpenPack);
		Assert.True(saver.CanOpenPack);
		var size = saver.Pack!.Size;
		saver.OpenPack();
		Assert.Equal(size, saver.Offers.Count);
		Assert.All(saver.Offers, o => Assert.Equal(Rarity.Rare, o.Rarity));
		Assert.Empty(Shelf(saver).Intersect(saver.Offers.Select(Key)));
	}

	[Fact]
	public void A_full_bar_gets_a_spell_for_its_chosen_direction_and_an_alternative()
	{
		for (ulong seed = 1; seed <= 20; seed++)
		{
			var run = Run.Start(Content, seed, Run.StageStart(Content, 2));
			foreach (var id in new[] { "feinte", "ombre", "echange", "couronne" })
				Assert.True(run.Grant(id));
			run.Win();
			Assert.True(run.NeedsReplace(run.Offers[0]));
			Assert.Contains("ombre", run.Offers[0].Zones);
			var held = run.Bar.SelectMany(s => s.Zones);
			Assert.Empty(held.Intersect(run.Offers[1].Zones));
		}
	}

	[Fact]
	public void A_full_relic_rack_gets_a_rare_for_its_focus()
	{
		var shown = new HashSet<string>();
		for (ulong seed = 1; seed <= 32; seed++)
		{
			var run = Run.Start(Content, seed, Run.StageStart(Content, 2) + 1, door: 1);
			foreach (var id in new[] { "elan", "mur_porteur", "quilles", "recul", "bousculade" })
				Assert.True(run.Grant(id));
			run.Win();
			var first = run.Offers[0];
			Assert.True(run.NeedsReplace(first));
			Assert.Equal(Rarity.Rare, first.Rarity);
			Assert.Contains("choc", first.Zones);
			shown.Add(first.Id);
		}
		Assert.True(shown.Count > 1);
	}
}
