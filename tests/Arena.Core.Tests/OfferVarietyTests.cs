using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

public class OfferVarietyTests
{
	static readonly GameContent Content = GameContent.Load(DirectorySource.FindRepositoryContent());
	static readonly string[] PreyRelics = ["piste", "fauve", "trophee", "meute", "mise_a_nu", "tableau_de_chasse"];

	[Fact]
	public void Declined_spells_and_relics_stay_in_memory_on_the_next_visit()
	{
		for (ulong seed = 1; seed <= 20; seed++)
		{
			var run = Run.Start(Content, seed);
			// A full, open catalogue leaves plenty of unseen spells for the second visit.
			var first = Decline(run);
			run.ChooseDoor(1);
			var hard = Decline(run);
			var boss = Decline(run);
			Assert.Empty(hard.Where(o => o.Rarity < Rarity.Rare).IntersectBy(boss.Select(o => o.Id), o => o.Id));
			var later = Decline(run);
			Assert.Empty(first.Select(o => o.Id).Intersect(later.Select(o => o.Id)));
		}

		static List<Offer> Decline(Run run)
		{
			run.Win();
			var all = run.Offers.ToList();
			run.Skip();
			all.AddRange(run.Cards.OfType<Offer>());
			run.Leave();
			return all;
		}
	}

	[Fact]
	public void A_relic_needs_a_trigger_on_the_bar_or_rack_before_the_draw()
	{
		string[] dependent = ["voile", "patience", "engrenage", "runes", "sol_vivant", "tellurique"];
		var active = new HashSet<string>();
		string[][] kits = [[], ["ombre", "glas", "entrave"], ["glas", "runes"]];
		foreach (var extras in kits)
		{
			for (ulong seed = 1; seed <= 50; seed++)
			{
				var run = Run.Start(Content, seed, startAt: 1, door: 1);
				foreach (var id in extras)
					Assert.True(run.Grant(id));
				run.Win();
				Check(run.Offers);
				run.Skip();
				Check(run.Cards.OfType<Offer>());
				run.Reroll();
				Check(run.Cards.OfType<Offer>());
			}

			void Check(IEnumerable<Offer> offers)
			{
				var ids = offers.Select(o => o.Id).Intersect(dependent).ToList();
				if (extras.Length == 0)
					Assert.Empty(ids);
				if (!extras.Contains("runes"))
					Assert.DoesNotContain(ids, id => id is "sol_vivant" or "tellurique");
				active.UnionWith(ids);
			}
		}
		Assert.Equal(dependent.Order(), active.Order());
	}

	[Fact]
	public void A_three_cell_pierce_can_only_be_offered_the_far_bonus_with_range_support()
	{
		var hero = Content.Heroes[0] with { Bar = ["percee"] };
		var offered = false;
		for (ulong seed = 1; seed <= 64; seed++)
		{
			Assert.False(FindEye(false));
			offered |= FindEye(true);

			bool FindEye(bool bonus)
			{
				var run = Run.Start(Content, seed, 2, hero);
				if (bonus)
					Assert.True(run.Grant("longue_vue"));
				run.Win();
				return run.Offers.Any(o => o.Id == "oeil_de_faucon");
			}
		}
		Assert.True(offered);
	}

	[Fact]
	public void A_melee_bar_needs_a_blast_source_and_a_boss_left_to_cash_in_growth()
	{
		var hero = Content.Heroes[0] with { Bar = ["entaille"] };
		var shown = new HashSet<string>();
		for (ulong seed = 1; seed <= 30; seed++)
		{
			// A boss's loot looks at the next stage. The first boss leads to the bridge without barrels.
			var bridge = Draw(2);
			Assert.DoesNotContain(bridge, id => id is "detonateur" or "fragmentation" or "meche_courte" or "poudriere");
			Assert.DoesNotContain(bridge, id => id is "recul" or "tir_tendu" or "longue_vue" or "oeil_de_faucon"
				or "elan" or "quilles" or "masse_critique" or "belier");
			shown.UnionWith(bridge);
			shown.UnionWith(Draw(2, "bombe"));
			Assert.DoesNotContain("veteran", Draw(5));

			IEnumerable<string> Draw(int index, string? extra = null)
			{
				var run = Run.Start(Content, seed, index, hero);
				if (extra is not null)
					run.Grant(extra);
				run.Win();
				var ids = run.Offers.Select(o => o.Id).ToList();
				run.Skip();
				ids.AddRange(run.Cards.OfType<Offer>().Select(o => o.Id));
				return ids;
			}
		}
		Assert.Contains("veteran", shown);
		Assert.Contains("detonateur", shown);
	}

	[Fact]
	public void A_spell_swap_warns_when_it_would_leave_an_effect_without_a_source()
	{
		var run = Run.Start(Content, 1, hero: Content.Heroes[1]);
		foreach (var id in new[] { "bombe", "feinte", "moulinet" })
			run.Grant(id);
		var shot = new Offer(Content.Spells["hallali"], null);
		var fuse = new Offer(Content.Spells["amorce"], null);
		var mark = new Offer(Content.Spells["flair"], null);
		Assert.Equal(Requirement.None, run.MissingRequirement(shot));
		Assert.Equal(Requirement.Prey, run.MissingRequirement(shot, 1));
		Assert.Equal(Requirement.Prey, run.LostSource(fuse, 1));
		Assert.Equal(Requirement.None, run.LostSource(mark, 1));
		Assert.Equal(Requirement.Bomb, run.MissingRequirement(fuse, 3));
		Assert.Equal(Requirement.None, run.MissingRequirement(fuse, 1));
		Assert.Equal(Requirement.None, run.LostSource(fuse, 2));
		Assert.Equal("harpon", run.Bar[1].Id);
	}

	[Fact]
	public void Every_new_draw_requires_its_source_including_packs_and_pacts()
	{
		var shop = Content.Shop;
		var content = TestRuns.WithShop(shop with
		{
			GoldStart = Content.Run.Steps.Count * (shop.Packs.Max(p => p.Price) + shop.RerollPrice),
			Pacts = [new PactDef("gift", "Gift", 1, 0, 0, 0, Reward.Relic)],
		});
		int pacts = 0, packs = 0, rerolls = 0;
		for (ulong seed = 1; seed <= 6; seed++)
		{
			var run = Run.Start(content, seed);
			// Skip free choices to leave the bar without any way to mark or place a bomb.
			while (run.Status != RunStatus.Won)
			{
				run.Win();
				if (run.Status == RunStatus.Won)
					break;
				Check(run.Offers);
				run.Skip();
				Check(run.Cards.OfType<Offer>());
				if (run.CanReroll)
				{
					run.Reroll();
					rerolls++;
					Check(run.Cards.OfType<Offer>());
				}
				if (run.CanOpenPack)
				{
					run.OpenPack();
					packs++;
					Check(run.Offers);
					run.Skip();
				}
				if (run.Pact?.Gain == Reward.Relic && run.CanTakePact)
				{
					var before = run.Relics.Count;
					run.TakePact();
					Assert.Equal(before + 1, run.Relics.Count);
					Assert.DoesNotContain(run.Relics, r => PreyRelics.Contains(r.Id));
					pacts++;
				}
				run.Leave();
				if (run.Status == RunStatus.Doors)
					run.ChooseDoor((int)(seed % 2));
			}
		}
		Assert.True(pacts > 0 && packs > 0 && rerolls > 0);

		static void Check(IEnumerable<Offer> items) => Assert.DoesNotContain(items,
			o => o.Id is "hallali" or "amorce" || PreyRelics.Contains(o.Id));
	}

	[Fact]
	public void The_last_source_can_be_traded_and_the_reserved_item_still_returns()
	{
		// Hold a prey relic at the boss. Take a spell over Harpon in the next free choice.
		var run = Enumerable.Range(1, 150).Select(seed =>
		{
			var r = Run.Start(Content, (ulong)seed, startAt: 2, hero: Content.Heroes[1]);
			r.Win();
			r.Skip();
			return r;
		}).First(r => r.Cards.Any(c => PreyRelics.Contains(c!.Id)));
		run.ToggleReservation(run.Cards.ToList().FindIndex(c => PreyRelics.Contains(c!.Id)));
		var pending = run.Reserved!;
		run.Leave();
		foreach (var id in new[] { "bombe", "feinte", "grappin" })
			run.Grant(id);
		run.Win();
		var slot = run.Offers.ToList().FindIndex(o => o.Spell!.Status != SpellStatus.Prey);
		run.Choose(slot, 1);
		Assert.Equal(Requirement.Prey, run.MissingRequirement(pending));
		Assert.Same(pending, run.Cards[^1]);
		Assert.True(run.CanBuy(run.Cards.Count - 1));
	}

	[Fact]
	public void New_sources_open_their_pieces_but_a_legendary_needs_no_mark()
	{
		var run = Run.Start(Content, 1);
		var prey = PreyRelics.Select(id => new Offer(null, Content.Relics[id])).Append(new Offer(Content.Spells["hallali"], null));
		var fuse = new Offer(Content.Spells["amorce"], null);
		Assert.All(prey, o => Assert.Equal(Requirement.Prey, run.MissingRequirement(o)));
		Assert.Equal(Requirement.Bomb, run.MissingRequirement(fuse));
		Assert.Equal(Requirement.None, run.MissingRequirement(new Offer(null, Content.Relics["couronne"])));
		Assert.True(run.Grant("flair"));
		Assert.True(run.Grant("bombe"));
		Assert.All(prey, o => Assert.Equal(Requirement.None, run.MissingRequirement(o)));
		Assert.Equal(Requirement.None, run.MissingRequirement(fuse));
	}

	[Theory]
	[InlineData(0, 0)]
	[InlineData(0, 1)]
	[InlineData(3, 0)]
	[InlineData(3, 1)]
	public void Later_openers_only_substitute_one_duplicate_and_keep_every_distinct_new_action(int bosses, int hero)
	{
		var changed = 0;
		var open = Unlocks.Archetypes(Content, bosses);
		var bar = Content.Heroes[hero];
		for (ulong seed = 1; seed <= 120; seed++)
		{
			Run Loot(int stage)
			{
				var run = Run.Start(Content, seed, Run.StageStart(Content, stage), bar, open);
				run.Grant("feinte");
				run.Grant("grappin");
				run.Win();
				return run;
			}
			var control = Loot(0);
			var later = Loot(seed % 2 == 0 ? 1 : 2);
			Assert.Equal(control.Offers[0], later.Offers[0]);
			Assert.Equal(control.Offers.Select(o => o.Rarity), later.Offers.Select(o => o.Rarity));
			Assert.Equal(later.Offers.Count, later.Offers.DistinctBy(o => o.Id).Count());
			var changes = later.Offers.Except(control.Offers).Count();
			Assert.InRange(changes, 0, 1);
			changed += changes;
			var baseline = NewActions(control);
			var actual = NewActions(later);
			Assert.Subset(actual, baseline);
			Assert.Equal(baseline.Count + changes, actual.Count);
		}
		Assert.True(changed > 0);

		static HashSet<string> NewActions(Run run) => run.Offers.Select(o => Content.Shop.ActionOf(o.Spell!))
			.Except(run.Bar.Select(Content.Shop.ActionOf)).ToHashSet();
	}

	[Fact]
	public void The_later_alternative_prefers_spells_absent_from_the_previous_loot_reroll_and_opened_pack()
	{
		// Collapse all actions into one in the control. That disables substitution without changing other draws.
		var control = new GameContent
		{
			Rules = Content.Rules, Heroes = Content.Heroes, Spells = Content.Spells, Relics = Content.Relics,
			Enemies = Content.Enemies, Tableaux = Content.Tableaux, Archetypes = Content.Archetypes, Run = Content.Run,
			Shop = Content.Shop with { SharedActions = Content.Spells.Keys.ToDictionary(id => id, _ => "same") },
		};
		var checks = 0;
		for (ulong seed = 1; seed <= 60; seed++)
		{
			var seen = new HashSet<string>();
			var before = Loot(control, seed, seen);
			var after = Loot(Content, seed, seen);
			var change = after.Offers.Except(before.Offers).SingleOrDefault();
			if (change is null)
				continue;
			var existing = before.Bar.Concat(before.Offers.Select(o => o.Spell!)).Select(Content.Shop.ActionOf).ToHashSet();
			var eligible = Content.Spells.Values.Where(s => !existing.Contains(Content.Shop.ActionOf(s))
				&& before.MissingRequirement(new Offer(s, null)) == Requirement.None);
			if (eligible.Any(s => s.Rarity == change.Rarity && !seen.Contains(s.Id)))
			{
				Assert.DoesNotContain(change.Id, seen);
				checks++;
			}
		}
		Assert.True(checks > 0);

		static Run Loot(GameContent content, ulong seed, HashSet<string> seen)
		{
			var run = Run.Start(content, seed);
			run.Win();
			seen.UnionWith(run.Offers.Select(o => o.Id));
			run.Skip();
			seen.UnionWith(run.Cards.Select(c => c!.Id));
			run.Reroll();
			seen.UnionWith(run.Cards.Select(c => c!.Id));
			run.OpenPack();
			seen.UnionWith(run.Offers.Select(o => o.Id));
			run.Skip();
			run.Leave();
			run.ChooseDoor(0);
			for (var step = 0; step < 2; step++)
			{
				run.Win();
				run.Skip();
				run.Leave();
			}
			run.Win();
			return run;
		}
	}

	[Fact]
	public void Open_archetypes_are_frozen_at_run_start_even_in_endless()
	{
		var open = Unlocks.Archetypes(Content, 0).ToHashSet();
		var run = Run.Start(Content, 1, Content.Run.Steps.Count - 1, open: open);
		var locked = Content.Archetypes.Keys.First(id => !open.Contains(id));
		var available = open.First();
		open.Clear();
		open.Add(locked);
		run.Win();
		run.Continue();
		Assert.True(run.IsOpen([available]));
		Assert.False(run.IsOpen([locked]));
		Assert.All(run.Offers, o => Assert.True(run.IsOpen(o.Zones)));
	}
}
