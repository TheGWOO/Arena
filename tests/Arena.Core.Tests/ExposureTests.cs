using Arena.Core.Content;
using Arena.Core.Runs;
using static Arena.Core.Tests.TestRuns;

namespace Arena.Core.Tests;

/// <summary>
/// How content reaches the player (docs/design/pool.md, « Exposure »): one kind of thing per won fight, loot and shop
/// alike; archetypes that open across runs, with the things and heroes they carry.
/// </summary>
public class ExposureTests
{
	// The first stage offers spells at the opener, upgrades on the normal door and relics at the boss.
	// Fund the visit up front so the pack contents are checked even when the price changes.
	static readonly GameContent Funded = WithShop(Shipped.Shop with
	{
		GoldStart = Shipped.Shop.Packs.Max(p => p.Price) + 2 * Shipped.Shop.RerollPrice + Shipped.Shop.RerollStep,
	});

	static Run WonInto(Phase phase, ulong seed, IReadOnlySet<string>? open = null, int door = 0)
	{
		var step = door == 1 ? 1 : phase switch
		{
			Phase.Spells => 0,
			Phase.Forge => 1,
			Phase.Relics => 2,
			_ => throw new ArgumentOutOfRangeException(nameof(phase)),
		};
		var run = Run.Start(Funded, seed, startAt: step, door: door, open: open);
		if (door == 1)
		{
			Assert.Equal(Run.Start(Funded, seed, open: open).NextDoors[door], run.Fight.Tableau);
			Assert.Equal(Reward.Rare, run.Fight.Tableau.Reward);
		}
		var gold = run.Gold;
		run.Win();
		Assert.Equal(RunStatus.Reward, run.Status);
		Assert.Equal(phase, run.Phase);
		Assert.True(run.Gold > gold);
		Assert.NotEmpty(run.Offers);
		return run;
	}

	static bool OfKind(Offer offer, Phase phase) => phase switch
	{
		Phase.Spells => offer.IsSpell,
		Phase.Relics => offer.IsRelic,
		_ => offer.Upgrade is not null,
	};

	[Theory]
	[InlineData(Phase.Spells, 0)]
	[InlineData(Phase.Relics, 0)]
	[InlineData(Phase.Relics, 1)]
	[InlineData(Phase.Forge, 0)]
	public void A_won_fight_opens_one_kind_of_thing_in_its_loot_its_cards_and_its_pack(Phase phase, int door)
	{
		for (ulong seed = 1; seed <= 4; seed++)
		{
			var run = WonInto(phase, seed, door: door);
			var size = phase == Phase.Forge ? Shipped.Shop.Upgrades.Offers : Shipped.Shop.LootSize;
			Assert.Equal(size, run.Offers.Count);
			Assert.Equal(size, run.Offers.Select(o => (o.Id, o.Upgrade?.Kind)).Distinct().Count());
			Assert.All(run.Offers, o => Assert.Equal(0, o.Price));
			if (phase == Phase.Spells)
				Assert.All(run.Offers, o => Assert.DoesNotContain(o.Spell!, run.Bar));
			if (door == 1)
			{
				Assert.Single(run.Offers, o => o.Rarity == Rarity.Rare);
				Assert.Equal(size - 1, run.Offers.Count(o => o.Rarity <= Rarity.Uncommon));
			}
			Assert.All(run.Offers, o => Assert.True(OfKind(o, phase), $"{o.Id} in {phase}"));
			run.Skip();
			Assert.Equal(phase, run.Phase);
			Assert.Equal(Shipped.Shop.Cards, run.Cards.Count);
			Assert.DoesNotContain(run.Cards, c => c is { Rarity: Rarity.Legendary });
			Assert.All(run.Cards, c => Assert.True(OfKind(c!, phase), $"{c!.Id} sold in {phase}"));
			Assert.Equal(phase == Phase.Forge, run.Pact is not null);
			if (phase == Phase.Forge)
			{
				Assert.Null(run.Pack);
				Assert.All(run.Cards, c => Assert.Equal(Shipped.Shop.UpgradePrice, c!.Price));
				continue;
			}
			var pack = Assert.IsType<PackDef>(run.Pack);
			Assert.Equal(phase == Phase.Spells ? PackKind.Spell : PackKind.Relic, pack.Kind);
			run.OpenPack();
			Assert.Equal(pack.Size, run.Offers.Count);
			Assert.DoesNotContain(run.Offers, o => o.Rarity == Rarity.Legendary);
			Assert.All(run.Offers, o => Assert.True(OfKind(o, phase), $"{o.Id} in pack {pack.Id}"));
		}
	}

	[Fact]
	public void The_first_runs_open_six_archetypes_and_each_boss_beaten_opens_one_more()
	{
		var start = Unlocks.Archetypes(Shipped, 0);
		Assert.True(start.SetEquals(["choc", "ombre", "rafale", "tireur", "sang", "traque"]));
		Assert.Equal(["artificier"], Unlocks.Opened(Shipped, 0, 1).Select(a => a.Id));
		Assert.Equal(["geomancien"], Unlocks.Opened(Shipped, 1, 2).Select(a => a.Id));
		Assert.Equal(["horloger"], Unlocks.Opened(Shipped, 2, 3).Select(a => a.Id));
		Assert.Equal(["geomancien", "horloger"], Unlocks.Opened(Shipped, 1, 3).Select(a => a.Id).Order(StringComparer.Ordinal));
		Assert.Equal(3, Unlocks.All(Shipped));
		Assert.Equal(Shipped.Archetypes.Count, Unlocks.Archetypes(Shipped, Unlocks.All(Shipped)).Count);
		Assert.Empty(Unlocks.Opened(Shipped, Unlocks.All(Shipped), 100));
	}

	[Fact]
	public void Both_heroes_are_open_from_the_start()
	{
		Assert.NotEmpty(Shipped.Heroes);
		Assert.Equal(Shipped.Heroes, Unlocks.Heroes(Shipped, 0));
		Assert.Equal(Shipped.Heroes, Unlocks.Heroes(Shipped, 1));
	}

	[Fact]
	public void A_run_offers_only_what_its_open_archetypes_carry()
	{
		var open = Unlocks.Archetypes(Shipped, 0);
		foreach (var phase in new[] { Phase.Spells, Phase.Relics })
		{
			for (ulong seed = 1; seed <= 6; seed++)
			{
				var run = WonInto(phase, seed, open);
				Assert.All(run.Offers, o => Assert.True(o.Zones.All(open.Contains), o.Id));
				run.Skip();
				for (var reroll = 0; reroll < 3; reroll++)
				{
					Assert.All(run.Cards, c => Assert.True(c!.Zones.All(open.Contains), c.Id));
					if (run.Pack is { Zone: not "" } pack)
						Assert.Contains(pack.Zone, open);
					if (reroll == 2 || !run.CanReroll)
						break;
					run.Reroll();
				}
				Assert.True(run.CanOpenPack);
				run.OpenPack();
				Assert.NotEmpty(run.Offers);
				Assert.All(run.Offers, o => Assert.True(o.Zones.All(open.Contains), o.Id));
			}
		}
	}
}
