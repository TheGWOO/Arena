using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>Repeat the forced-win policy in build-transitions.md. Only the paired bosses use FightBot.</summary>
public class TransitionSim(ITestOutputHelper output)
{
	static readonly GameContent Content = GameContent.Load(DirectorySource.FindRepositoryContent());

	[SimFact]
	public void Stock_and_budget()
	{
		const int seeds = 1000;
		foreach (var hero in Content.Heroes)
		foreach (var bosses in new[] { 0, 3 })
		foreach (var hard in new[] { false, true })
		{
			var repeats = new int[3];
			var left = 0;
			var after = 0;
			var bought = new int[3];
			var open = Unlocks.Archetypes(Content, bosses);
			foreach (var block in Enumerable.Range(1, seeds))
			{
				var seed = SimDesign.Seed(block);
				var run = Run.Start(Content, seed, hero: hero, open: open);
				var seen = new HashSet<string>();
				while (run.FightIndex < 8)
				{
					run.Win();
					var loot = run.Offers.ToList();
					FirstPick(run);
					if (run.Phase == Phase.Spells)
					{
						var ids = loot.Concat(run.Cards.OfType<Offer>()).Select(o => o.Id).ToList();
						repeats[run.Stage] += ids.Count(seen.Contains);
						seen.UnionWith(ids);
					}
					Buy(run);
					Leave(run, hard);
				}
				left += run.Gold;
				if (!hard)
					continue;
				var buyer = Run.Start(Content, seed, hero: hero, open: open);
				while (buyer.FightIndex < 8)
				{
					buyer.Win();
					FirstPick(buyer);
					if (buyer.CanEngrave)
					{
						bought[buyer.Stage]++;
						buyer.Engrave();
					}
					Buy(buyer);
					Leave(buyer, true);
				}
				after += buyer.Gold;
			}
			var comparison = hard ? $"engraved {bought[1]} {bought[2]}, gold {(double)after / seeds:f2}" : "engraving not tested";
			output.WriteLine($"screen v2 {hero.Id} bosses {bosses} hard {hard} repeats {repeats[1]} {repeats[2]}, " +
				$"gold {(double)left / seeds:f2}, {comparison}");
		}
	}

	[SimFact]
	public void Paired_boss_fights()
	{
		var count = SimFactAttribute.Seeds(16);
		foreach (var hero in Content.Heroes)
		foreach (var index in new[] { 4, 7 })
		{
			var pairs = 0;
			var changes = 0;
			var uses = 0;
			var wins = new int[2];
			var stops = new int[2];
			var turns = new List<int>[] { [], [] };
			foreach (var block in Enumerable.Range(1, count))
			{
				var seed = SimDesign.Seed(block);
				var run = Run.Start(Content, seed, hero: hero, open: Unlocks.Archetypes(Content, 0));
				while (run.FightIndex < index)
				{
					run.Win();
					FirstPick(run);
					Buy(run);
					Leave(run, true);
				}
				run.Win();
				FirstPick(run);
				if (!run.CanEngrave)
					continue;
				var offer = run.Engraving!;
				var before = run.Loadout;
				run.Engrave();
				run.Leave();
				var control = Fight.Start(Content, run.Fight.Tableau, before, run.Fight.Scale);
				var a = Play(control, 0);
				var b = Play(run.Fight, 1);
				pairs++;
				if (!a.Take(3).SequenceEqual(b.Take(3)))
					changes++;
				if (b.Any(c => c.Slot == offer.Upgrade!.Slot))
					uses++;
			}
			string Median(int i) => pairs == 0 ? "n/a" : SimDesign.Percentile(turns[i].Order().ToArray(), 50).ToString();
			output.WriteLine($"screen v2 {hero.Id} shop {index + 1}: {pairs}/{count} eligible pairs, used {uses}, changed {changes}, " +
				$"wins {wins[0]}/{wins[1]}, stops {stops[0]}/{stops[1]}, turns {Median(0)}/{Median(1)}");

			List<(int Slot, Grid.Cell Target)> Play(Fight fight, int i)
			{
				var events = new List<FightEvent>();
				var result = FightBot.Play(fight, log: events);
				turns[i].Add(result.TurnsPlayed);
				if (result.Status == FightStatus.Playing)
					stops[i]++;
				if (result.Status == FightStatus.Won)
					wins[i]++;
				return events.OfType<SpellCast>().Select(c => (c.Slot, c.Target)).ToList();
			}
		}
	}

	static void FirstPick(Run run)
	{
		if (run.NeedsReplace(run.Offers[0]))
			run.Skip();
		else
			run.Choose(0);
	}

	static void Buy(Run run)
	{
		for (var i = 0; i < run.Cards.Count; i++)
		{
			if (run.CanBuy(i) && !run.NeedsReplace(run.Cards[i]!))
				run.Buy(i);
		}
	}

	static void Leave(Run run, bool hard)
	{
		run.Leave();
		if (run.Status == RunStatus.Doors)
			run.ChooseDoor(hard ? 1 : 0);
	}
}
