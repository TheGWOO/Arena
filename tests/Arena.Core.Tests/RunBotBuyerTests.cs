using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class RunBotBuyerTests
{
	// Each room has two targets in reach of Whirl. Only the first awards a free reroll for hitting both.
	static GameContent Trial(ShopDef shop, params SpellDef[] stock)
	{
		var source = TestFights.Content();
		SpellDef[] bar = [Whirl, Strike, Bleed];
		var room = new TableauDef("start", [".......", ".......", ".......", "..WHW..", ".......", ".......", "......."]);
		return new GameContent
		{
			Rules = Rules() with { HealAfterFight = 0 }, Enemies = source.Enemies, Shop = shop,
			Spells = bar.Concat(stock).ToDictionary(s => s.Id),
			Heroes = [source.Heroes[0] with { Hp = 24, Bar = bar.Select(s => s.Id).ToArray() }],
			Tableaux = [room with { Reward = Reward.Spell, Challenge = Challenge.Pair },
				room with { Id = "forge", Reward = Reward.Upgrade }, room with { Id = "rare", Reward = Reward.Rare },
				room with { Id = "boss", Boss = true }],
			Run = new RunDef([new StageDef(100, 100, [["start"], ["forge", "rare"], ["boss"]])]),
		};
	}

	static FightBot.Result Clear(Fight fight, List<FightEvent>? log)
	{
		var hp = fight.Hp;
		if (fight.Tableau.Id == "start")
		{
			fight.Cast(2, fight.Hero);
			fight.Cast(2, fight.Hero);
		}
		fight.Cast(0, fight.Hero);
		Assert.Equal(FightStatus.Won, fight.Status);
		return new(fight.Status, fight.Turn, hp - fight.Hp, fight.BestTurn);
	}

	[Fact]
	public void Adaptive_doors_read_HP_after_shopping_and_before_the_fork()
	{
		var content = Trial(ShopDef.None with
		{
			GoldStart = 3, RestPrice = 3, RestHeal = 6,
			Pacts = [new PactDef("trade", "Trade", 3, 0, 0, 4, Reward.None)],
		});
		RunBot.Report Play(RunBot.Buyer buyer, int bossHp) => RunBot.Play(content, 1, "test",
			buyer: buyer, adaptiveDoors: true, combat: (fight, log) =>
			{
				if (fight.Tableau.Boss)
					Assert.Equal(bossHp, fight.Hp);
				return Clear(fight, log);
			});

		// 12/24 before the shop. Rest raises it to exactly 75%. The other buyer later pays 3 HP at the forge.
		Assert.Equal(["rest", "door:rare"], Play(RunBot.Buyer.Cautious, 18).Picks);
		Assert.Equal(["door:forge", "pact:trade"], Play(RunBot.Buyer.Bold, 9).Picks);
		Assert.Throws<ArgumentException>(() => RunBot.Play(content, 1, "test", stageDoors: [0], adaptiveDoors: true));
	}

	[Theory]
	[InlineData("test", false, "drain")]
	[InlineData("test", true, "rare-hit")]
	[InlineData(RunBot.Kit, true, "skip")]
	public void Same_free_choices_distinguish_healing_rarity_and_keeping_the_kit(string focus, bool bold, string expected)
	{
		var content = Trial(ShopDef.None with { LootSize = 2 },
			Strike with { Id = "rare-hit", Rarity = Rarity.Rare, Zones = ["test"] },
			Strike with { Id = "drain", Effect = SpellEffect.Drain, Amount = 2 });
		var buyer = bold ? RunBot.Buyer.Bold : RunBot.Buyer.Cautious;
		var run = RunBot.Play(content, 1, focus, buyer: buyer, combat: Clear);
		Assert.Equal(expected, run.Picks[0]);
	}

	[Fact]
	public void Focus_reports_the_actual_offer_so_a_forge_upgrade_is_distinct_from_taking_a_spell()
	{
		var content = Trial(ShopDef.None with
		{
			GoldStart = 2, Cards = 1, SpellPrice = 1, LootSize = 1, UpgradePrice = 1,
			Packs = [new PackDef("bundle", "Bundle", 1, PackKind.Spell, "test", 1)],
			Upgrades = new UpgradeRules(1, 1, 0, 3, 5),
		}, Throw with { Zones = ["test"] }, Hook with { Zones = ["test"] }, Blink with { Zones = ["test"] });
		var taken = new List<Offer>();
		var run = RunBot.Play(content, 1, "test", combat: Clear, taken: taken.Add);
		Assert.Equal(["start", "forge", "boss"], run.Fights.Select(f => f.Board));
		Assert.Equal([0, 1, 0], taken.Where(o => o.IsSpell).Select(o => o.Price));
		Assert.Equal(3, taken.Where(o => o.IsSpell).Select(o => o.Id).Distinct().Count());
		Assert.NotNull(Assert.Single(taken, o => !o.IsSpell).Upgrade);
	}

	[Fact]
	public void Saving_for_rest_can_defer_an_affordable_card_to_the_last_shop()
	{
		var content = Trial(ShopDef.None with { Cards = 1, SpellPrice = 4, RestPrice = 3, RestHeal = 12, GoldStart = 7 },
			Throw with { Zones = ["test"] });
		var taken = new List<Offer>();
		var run = RunBot.Play(content, 1, "test", buyer: RunBot.Buyer.Cautious, stageDoors: [0], combat: Clear, taken: taken.Add);
		Assert.Equal(["rest", "hold:throw", "door:forge", "$throw"], run.Picks);
		Assert.Equal("throw", Assert.Single(taken).Id);
	}

	[Theory]
	[InlineData(2, false)]
	[InlineData(3, true)]
	public void A_bold_buyer_checks_the_price_and_carries_the_engraved_spell_into_combat(int gold, bool engraved)
	{
		var content = Trial(ShopDef.None with { GoldStart = gold, Engraving = new(1, 3, 1) });
		var taken = new List<Offer>();
		var run = RunBot.Play(content, 1, "test", buyer: RunBot.Buyer.Bold, stageDoors: [1], taken: taken.Add, combat: (fight, log) =>
		{
			if (fight.Tableau.Boss)
				Assert.Equal(engraved, fight.Bar[1].Status == SpellStatus.Prey);
			return Clear(fight, log);
		});
		Assert.Equal(engraved, run.Picks.Contains("engrave:strike"));
		Assert.Equal(engraved, taken.SingleOrDefault()?.Upgrade?.Kind == UpgradeKind.Mark);
	}

	[Fact]
	public void Only_the_earned_reroll_is_used_even_if_further_draws_cost_nothing()
	{
		var content = Trial(ShopDef.None with { Cards = 1 }, Throw, Hook, Blink);
		var shelves = new List<string>();
		var run = RunBot.Play(content, 1, "test", buyer: RunBot.Buyer.Bold, combat: Clear, seen: (_, source, offers) =>
		{
			if (source == "shop" && offers.Count != 0)
				shelves.Add(Assert.Single(offers).Id);
		});
		Assert.Equal(2, shelves.Distinct().Count());
		Assert.Equal(["reroll:free", "door:forge"], run.Picks);
	}

	[Fact]
	public void A_stop_can_set_the_peak_and_leaving_the_last_endless_shop_does_not_count_an_extra_room()
	{
		var content = Trial(ShopDef.None);
		var stopped = RunBot.Play(content, 1, RunBot.Kit, combat: (fight, _) =>
		{
			fight.Cast(1, fight.Enemies.First().Cell);
			fight.EndTurn();
			return new(fight.Status, fight.Turn, 0, fight.BestTurn);
		});
		Assert.True(Assert.Single(stopped.Fights).Stalled);
		Assert.Equal(Strike.Base, stopped.BestTurn);
		var complete = RunBot.Play(content, 1, RunBot.Kit, combat: Clear, endless: 1);
		Assert.Equal((RunStatus.Won, 6, 5, 1), (complete.Status, complete.Fights.Count, complete.Reached, complete.Stage));
	}
}
