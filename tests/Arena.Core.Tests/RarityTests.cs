using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>The tiers of rarity (docs/design/pool.md, « Rarity »): where each comes from, how often, at what price.</summary>
public class RarityTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	/// <summary>The step of the second stage's boss.</summary>
	static readonly int SecondBoss = Run.StageStart(Shipped, 1) + Shipped.Run.Stages[1].Steps.Count - 1;

	static Run WonAt(ulong seed, int step, int door = 0)
	{
		var run = Run.Start(Shipped, seed, startAt: step, door: door);
		run.Win();
		return run;
	}

	[Fact]
	public void The_shipped_content_holds_every_tier()
	{
		Assert.All(Enum.GetValues<Rarity>(), tier => Assert.Contains(Shipped.Relics.Values, r => r.Rarity == tier));
		Assert.Contains(Shipped.Spells.Values, s => s.Rarity == Rarity.Uncommon);
		Assert.Contains(Shipped.Spells.Values, s => s.Rarity == Rarity.Rare);
		Assert.DoesNotContain(Shipped.Spells.Values, s => s.Rarity == Rarity.Legendary);
		Assert.All(Shipped.Heroes.SelectMany(h => h.Bar), id => Assert.Equal(Rarity.Common, Shipped.Spells[id].Rarity));
	}

	[Fact]
	public void The_second_boss_promises_and_shows_a_legendary_when_none_was_shown()
	{
		var run = Run.Start(Shipped, 1, startAt: SecondBoss);
		Assert.True(run.LegendaryPromised(run.Fight.Tableau));

		run.Win();

		Assert.Equal(RunStatus.Reward, run.Status);
		Assert.Equal(1, run.LegendariesShown);
		Assert.Single(run.Offers, o => o.Rarity == Rarity.Legendary);
		Assert.Single(run.Offers, o => o.Rarity == Rarity.Rare);
		Assert.Equal(Shipped.Shop.LootSize, run.Offers.Count);
	}

	[Fact]
	public void The_first_boss_shows_a_legendary_sometimes_and_promises_none()
	{
		var boss = Shipped.Run.Stages[0].Steps.Count - 1;
		var shown = 0;
		for (ulong seed = 1; seed <= 40; seed++)
		{
			var run = Run.Start(Shipped, seed, startAt: boss);
			Assert.False(run.LegendaryPromised(run.Fight.Tableau));
			run.Win();
			shown += run.Offers.Count(o => o.Rarity == Rarity.Legendary);
		}

		// One time in legendary_odds (4): about 10 of 40.
		Assert.InRange(shown, 3, 20);
	}

	[Fact]
	public void A_hard_door_never_shows_a_legendary_nor_does_a_shop()
	{
		for (ulong seed = 1; seed <= 20; seed++)
		{
			var run = WonAt(seed, 1, door: 1);
			Assert.DoesNotContain(run.Offers, o => o.Rarity == Rarity.Legendary);
			run.Skip();
			Assert.Equal(RunStatus.Shop, run.Status);
			Assert.DoesNotContain(run.Cards, o => o is { Rarity: Rarity.Legendary });
		}
	}

	[Fact]
	public void A_card_s_price_adds_its_tier_s()
	{
		var rules = Shipped.Shop.Rarity;
		Assert.Equal(Shipped.Shop.SpellPrice, Shipped.Shop.PriceOf(spell: true, Rarity.Common));
		Assert.Equal(Shipped.Shop.SpellPrice + rules.UncommonPrice, Shipped.Shop.PriceOf(spell: true, Rarity.Uncommon));
		Assert.Equal(Shipped.Shop.RelicPrice + rules.RarePrice, Shipped.Shop.PriceOf(spell: false, Rarity.Rare));

		for (ulong seed = 1; seed <= 10; seed++)
		{
			var run = WonAt(seed, 0);
			run.Skip();
			Assert.All(run.Cards.OfType<Offer>(), o => Assert.Equal(Shipped.Shop.PriceOf(o.IsSpell, o.Rarity), o.Price));
		}
	}

	[Fact]
	public void Common_spells_are_offered_more_than_uncommon_ones()
	{
		var counts = new Dictionary<Rarity, int>();
		for (ulong seed = 1; seed <= 60; seed++)
		{
			foreach (var offer in WonAt(seed, 0).Offers)
				counts[offer.Rarity] = counts.GetValueOrDefault(offer.Rarity) + 1;
		}

		// As many of each in the pool, weighed 6 to 2.
		Assert.True(counts[Rarity.Common] > 2 * counts.GetValueOrDefault(Rarity.Uncommon), string.Join(" ", counts));
	}
}
