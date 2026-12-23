using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

public class ImpactStockTests
{
	static readonly GameContent Content = GameContent.Load(DirectorySource.FindRepositoryContent());
	const string Chain = "reaction_en_chaine";

	// With just these zones and Masse critique already held, the only possible rare is Réaction en chaîne.
	static bool Draws(int step, int hero, params string[] kit)
	{
		var run = Run.Start(Content, 1, step, Content.Heroes[hero], new HashSet<string> { "choc", "artificier" }, door: 1);
		Assert.True(run.Grant("masse_critique"));
		foreach (var id in kit)
			Assert.True(run.Grant(id));
		run.Win();
		if (run.Status == RunStatus.Won)
			run.Continue();
		return run.Offers.Any(o => o.Id == Chain);
	}

	[Fact]
	public void An_impact_relic_needs_a_way_to_push_on_the_upcoming_board()
	{
		Assert.True(Draws(1, 0)); // Bourrade into the Colosse's rocks
		Assert.False(Draws(1, 1)); // Harpon only pulls
		Assert.True(Draws(1, 1, "recul"));
		Assert.True(Draws(1, 1, "fragmentation")); // the barrel on the boss board
		Assert.False(Draws(5, 1, "fragmentation")); // crates, but no barrel with the Golem
		Assert.False(Draws(5, 1, "fragmentation", "eclat")); // a crate cannot fuel Éclat
		Assert.True(Draws(5, 1, "fragmentation", "petard"));
		Assert.True(Draws(5, 1, "fragmentation", "bombe"));
	}

	[Fact]
	public void Bring_your_own_obstacle_to_the_bridge_even_in_endless()
	{
		Assert.False(Draws(2, 0));
		Assert.True(Draws(2, 0, "rempart"));
		Assert.True(Draws(2, 0, "eboulis"));
		Assert.True(Draws(8, 0)); // continue to the opener's crate
		Assert.False(Draws(11, 0)); // the bridge again
		Assert.True(Draws(11, 0, "rempart"));
	}

	[Fact]
	public void The_hard_doors_pack_uses_the_same_prerequisites_as_the_counter()
	{
		var content = TestRuns.WithShop(Content.Shop with { GoldStart = Content.Shop.Packs.Max(p => p.Price) });
		var chainsInPacks = 0;
		for (ulong seed = 1; seed <= 40; seed++)
		{
			foreach (var hero in Content.Heroes)
			{
				var run = Run.Start(content, seed, hero: hero);
				run.Win();
				run.Skip();
				run.Leave();
				run.ChooseDoor(1);
				run.Win();
				run.Skip();
				Assert.True(run.Pack?.Rare);
				run.OpenPack();
				if (run.Offers.Any(o => o.Id == Chain))
				{
					Assert.Contains(run.Bar, s => s.Effect == SpellEffect.Push);
					chainsInPacks++;
				}
			}
		}
		Assert.True(chainsInPacks > 0);
	}

	[Fact]
	public void A_held_chain_returns_even_before_a_fight_without_obstacles()
	{
		for (ulong seed = 1; seed <= 150; seed++)
		{
			var run = Run.Start(Content, seed, 1, open: new HashSet<string> { "choc", "artificier", "ombre" }, door: 1);
			run.Win();
			run.Skip();
			var slot = run.Cards.ToList().FindIndex(c => c?.Id == Chain);
			if (slot < 0)
				continue;
			run.ToggleReservation(slot);
			run.Leave();
			// The Goulet variant has a rock and can offer the reserved relic for free.
			if (run.NextDoors.Single().Layout.Any(row => row.Contains('#') || row.Contains('X')))
				continue;
			run.Win();
			Assert.DoesNotContain(run.Offers, o => o.Id == Chain);
			run.Skip();
			Assert.Equal(Chain, run.Cards[^1]!.Id);
			run.Reroll();
			Assert.Equal(Chain, run.Cards[^1]!.Id);
			return;
		}
		Assert.Fail("No impact blast on a fresh counter.");
	}
}
