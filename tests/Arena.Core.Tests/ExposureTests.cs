using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>
/// How content reaches the player (docs/design/pool.md, « Exposure »): one kind of thing per won fight, loot and shop
/// alike; archetypes that open across runs, with the things and heroes they carry.
/// </summary>
public class ExposureTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	/// <summary>A run that has won a fight opening this phase, at its loot; null if no step's first door does.</summary>
	internal static Run? WonInto(Phase phase, ulong seed, IReadOnlySet<string>? open = null)
	{
		for (var step = 0; step < Shipped.Run.Steps.Count; step++)
		{
			var run = Run.Start(Shipped, seed, startAt: step, open: open);
			FightBot.Play(run.Fight);
			if (run.Fight.Status != FightStatus.Won)
				continue;
			run.FinishFight();
			if (run.Status == RunStatus.Won)
				run.Continue();
			if (run.Status == RunStatus.Reward && run.Phase == phase)
				return run;
		}
		return null;
	}

	static bool OfKind(Offer offer, Phase phase) => phase switch
	{
		Phase.Spells => offer.IsSpell,
		Phase.Relics => offer.IsRelic,
		_ => offer.Upgrade is not null,
	};

	[Theory]
	[InlineData(Phase.Spells)]
	[InlineData(Phase.Relics)]
	[InlineData(Phase.Forge)]
	public void A_won_fight_opens_one_kind_of_thing_in_its_loot_its_cards_and_its_pack(Phase phase)
	{
		for (ulong seed = 1; seed <= 4; seed++)
		{
			var run = WonInto(phase, seed) ?? throw new InvalidOperationException($"no step opens {phase}");
			Assert.NotEmpty(run.Offers);
			Assert.All(run.Offers, o => Assert.True(OfKind(o, phase), $"{o.Id} in {phase}"));
			run.Skip();
			Assert.Equal(phase, run.Phase);
			Assert.All(run.Cards, c => Assert.True(OfKind(c!, phase), $"{c!.Id} sold in {phase}"));
			Assert.Equal(phase == Phase.Forge, run.Pact is not null);
			if (phase == Phase.Forge)
			{
				Assert.Null(run.Pack);
				Assert.All(run.Cards, c => Assert.Equal(Shipped.Shop.UpgradePrice, c!.Price));
				continue;
			}
			var pack = run.Pack!;
			Assert.Equal(phase == Phase.Spells ? PackKind.Spell : PackKind.Relic, pack.Kind);
			// Enough gold to open it, whatever it costs.
			typeof(Run).GetProperty(nameof(Run.Gold))!.SetValue(run, 99);
			run.OpenPack();
			Assert.All(run.Offers, o => Assert.True(OfKind(o, phase), $"{o.Id} in pack {pack.Id}"));
		}
	}

	[Fact]
	public void The_first_runs_open_six_archetypes_and_each_boss_beaten_opens_one_more()
	{
		var start = Unlocks.Archetypes(Shipped, 0);
		Assert.Equal(["choc", "ombre", "rafale", "tireur", "sang", "traque"], start.OrderBy(a => Shipped.Archetypes.Keys.ToList().IndexOf(a)));
		Assert.Equal(["artificier"], Unlocks.Opened(Shipped, 0, 1).Select(a => a.Id));
		Assert.Equal(["geomancien", "horloger"], Unlocks.Opened(Shipped, 1, 3).Select(a => a.Id));
		Assert.Equal(3, Unlocks.All(Shipped));
		Assert.Equal(Shipped.Archetypes.Count, Unlocks.Archetypes(Shipped, Unlocks.All(Shipped)).Count);
		Assert.Empty(Unlocks.Opened(Shipped, Unlocks.All(Shipped), 100));
	}

	[Fact]
	public void Both_heroes_are_open_from_the_start()
	{
		Assert.Equal(["bretteur", "rodeur"], Unlocks.Heroes(Shipped, 0).Select(h => h.Id));
		Assert.Equal(["bretteur", "rodeur"], Unlocks.Heroes(Shipped, 1).Select(h => h.Id));
	}

	[Fact]
	public void A_run_offers_only_what_its_open_archetypes_carry()
	{
		var open = Unlocks.Archetypes(Shipped, 0);
		foreach (var phase in new[] { Phase.Spells, Phase.Relics })
		{
			for (ulong seed = 1; seed <= 6; seed++)
			{
				var run = WonInto(phase, seed, open)!;
				Assert.All(run.Offers, o => Assert.True(o.Zones.All(open.Contains), o.Id));
				run.Skip();
				for (var reroll = 0; reroll < 3; reroll++)
				{
					Assert.All(run.Cards, c => Assert.True(c!.Zones.All(open.Contains), c.Id));
					if (run.Pack is { Zone: not "" } pack)
						Assert.Contains(pack.Zone, open);
					if (!run.CanReroll)
						break;
					run.Reroll();
				}
			}
		}
	}

	[Fact]
	public void A_run_counts_the_bosses_it_beats()
	{
		var boss = Enumerable.Range(0, Shipped.Run.Steps.Count).First(i => Shipped.Tableau(Shipped.Run.Steps[i][0]).Boss);
		var run = Run.Start(Shipped, 3, startAt: boss);
		Assert.Equal(0, run.BossesBeaten);
		FightBot.Play(run.Fight);
		Assert.Equal(FightStatus.Won, run.Fight.Status);
		run.FinishFight();
		Assert.Equal(1, run.BossesBeaten);
	}

	[Fact]
	public void A_playtest_can_start_at_a_door_and_win_its_fight_into_the_door_s_phase()
	{
		var run = Run.Start(Shipped, 5, startAt: 1, door: 1);
		Assert.Equal("couloir", run.Fight.Tableau.Id);
		Assert.Equal(Reward.Rare, run.Fight.Tableau.Reward);
		var gold = run.Gold;

		run.Win();

		Assert.Equal(RunStatus.Reward, run.Status);
		Assert.Equal(Phase.Relics, run.Phase);
		Assert.True(run.Gold > gold);
		Assert.All(run.Offers, o => Assert.True(o.IsRelic));
		Assert.Contains(run.Offers, o => o.Relic!.Rare);
	}
}
