using Arena.Core.Content;
using Arena.Core.Runs;
using static Arena.Core.Tests.TestRuns;

namespace Arena.Core.Tests;

/// <summary>The tiers of rarity (docs/design/pool.md, « Rarity »): where each comes from, how often, at what price.</summary>
public class RarityTests
{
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
		var rules = Shipped.Shop.Rarity with { LegendaryBy = 2 };
		var content = WithShop(Shipped.Shop with { Rarity = rules });
		var shown = new HashSet<string>();
		for (ulong seed = 1; seed <= 20; seed++)
		{
			var run = Run.Start(content, seed, startAt: SecondBoss);
			Assert.True(run.LegendaryPromised(run.Fight.Tableau));
			run.Win();

			Assert.Equal(RunStatus.Reward, run.Status);
			Assert.Equal(1, run.LegendariesShown);
			var legendary = Assert.Single(run.Offers, o => o.Rarity == Rarity.Legendary);
			Assert.Contains(legendary.Relic!.Effects, e => e.Grow?.On != GrowOn.Boss);
			shown.Add(legendary.Id);
			Assert.Single(run.Offers, o => o.Rarity == Rarity.Rare);
			Assert.Equal(Shipped.Shop.LootSize, run.Offers.Count);
		}
		Assert.True(shown.Count > 1);
	}

	[Fact]
	public void A_boss_needs_a_rare_loot_slot_to_promise_a_legendary()
	{
		var shop = Shipped.Shop with { Rarity = Shipped.Shop.Rarity with { LegendaryBy = 1 } };
		var run = Run.Start(WithShop(shop), 1);
		var boss = run.StageBoss!;
		Assert.True(run.LegendaryPromised(boss));
		Assert.False(run.LegendaryPromised(boss with { Reward = Reward.Upgrade }));
		var empty = Run.Start(WithShop(shop with { LootSize = 0 }), 1);
		Assert.False(empty.LegendaryPromised(boss));
	}

	[Fact]
	public void The_first_boss_shows_a_legendary_sometimes_and_promises_none()
	{
		var boss = Shipped.Run.Stages[0].Steps.Count - 1;
		int Shown(int odds)
		{
			var rarity = Shipped.Shop.Rarity with { LegendaryBy = 2, LegendaryOdds = odds };
			var content = WithShop(Shipped.Shop with { Rarity = rarity });
			var shown = 0;
			for (ulong seed = 1; seed <= 40; seed++)
			{
				var run = Run.Start(content, seed, startAt: boss);
				Assert.False(run.LegendaryPromised(run.Fight.Tableau));
				run.Win();
				if (run.Offers.Any(o => o.Rarity == Rarity.Legendary))
					shown++;
			}
			return shown;
		}

		Assert.Equal(40, Shown(1));
		Assert.InRange(Shown(4), 1, 39);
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
	public void Changing_the_weights_changes_which_tier_is_drawn_first()
	{
		static Rarity[] FirstPicks(int common, int uncommon)
		{
			var weights = Shipped.Shop.Rarity with { CommonWeight = common, UncommonWeight = uncommon };
			var content = WithShop(Shipped.Shop with { Rarity = weights });
			return Enumerable.Range(1, 40).Select(seed =>
			{
				var run = Run.Start(content, (ulong)seed);
				run.Win();
				return run.Offers[0].Rarity;
			}).ToArray();
		}

		// Vary one weight at a time. Swapping both would miss a tier that reads its neighbour's weight.
		var baseline = FirstPicks(1, 1);
		Assert.True(FirstPicks(100, 1).Count(t => t == Rarity.Common) > baseline.Count(t => t == Rarity.Common));
		Assert.True(FirstPicks(1, 100).Count(t => t == Rarity.Uncommon) > baseline.Count(t => t == Rarity.Uncommon));
	}
}
