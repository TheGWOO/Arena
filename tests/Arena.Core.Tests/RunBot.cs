using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>
/// Plays whole runs. Keep combat, shopping and door policies independent for paired comparisons.
/// </summary>
static class RunBot
{
	public enum Buyer { Focus, Cautious, Bold }

	/// <summary>In a run's log: a fight starts, at this step, against this much enemy HP.</summary>
	public sealed record FightMarker(int Index, long EnemyHp) : FightEvent;

	/// <summary>The focus that keeps the starting kit: it takes no reward, card or pack, and only rests.</summary>
	public const string Kit = "kit";

	// Keep the reference log format independent of how the reports count stalls and healing.
	public sealed record Encounter(string Board, FightBot.Result Result)
	{
		public bool Stalled => Result.Status == FightStatus.Playing;
		public int Turns => Result.TurnsPlayed;
		public override string ToString() =>
			$"{Board}:{Result.Turns}t/-{Result.HpLost}/{Result.BestTurn}" + (Stalled ? "(stall)" : "");
	}

	/// <param name="Victory">The final boss was beaten. Reached and Stage refer to the last fight played, from 0.</param>
	public sealed record Report(string Focus, ulong Seed, RunStatus Status, int Reached, long BestTurn,
		IReadOnlyList<Encounter> Fights, IReadOnlyList<string> Picks, bool Victory = false, int Stage = 0);

	/// <param name="endless">How many stages of the endless climb to play after a win (0: stop at the win).</param>
	/// <param name="hero">The hero (the first by default).</param>
	/// <param name="open">The archetypes open to the offers (<see cref="Unlocks"/>); all by default.</param>
	/// <param name="seen">Told what the run shows: a source ("loot", "shop", "pack") and its offers, with the run.</param>
	/// <param name="combat">Optional alternative combat policy for the paired difficulty study.</param>
	/// <param name="alternateAt">Take the next door instead at this one-based fight number.</param>
	/// <param name="stageDoors">Optional door indices by stage for studies with one fork per stage.</param>
	/// <param name="buyer">Focus preserves the historical policy. Kit always keeps the original bar and only rests.</param>
	/// <param name="adaptiveDoors">Seek rare loot at 75% HP or more, ordinary loot below, after shopping.</param>
	/// <param name="taken">Every chosen or purchased offer, including upgrades and engravings. Pact draws are not offers.</param>
	public static Report Play(GameContent content, ulong seed, string focus, List<FightEvent>? log = null, int endless = 0,
		HeroDef? hero = null, IReadOnlySet<string>? open = null, Action<Run, string, IReadOnlyList<Offer>>? seen = null,
		Func<Fight, List<FightEvent>?, FightBot.Result>? combat = null, int? alternateAt = null,
		IReadOnlyList<int>? stageDoors = null, Buyer buyer = Buyer.Focus, bool adaptiveDoors = false, Action<Offer>? taken = null)
	{
		if (adaptiveDoors && stageDoors is not null)
			throw new ArgumentException("Choose either assigned or adaptive doors.", nameof(stageDoors));
		var run = Run.Start(content, seed, hero: hero, open: open);
		var fights = new List<Encounter>();
		var picks = new List<string>();
		var policy = buyer == Buyer.Focus || focus == Kit ? null : new Alternative(run, focus, buyer, picks, taken);
		var stage = 0;
		// Finishing updates the core peak only on resolution. Leaving the last endless shop opens an unplayed fight.
		Report Done(RunStatus status) => new(focus, seed, status, fights.Count - 1, fights.Max(f => f.Result.BestTurn),
			fights, picks, run.Victory, stage);
		void ShowShelf() => seen?.Invoke(run, "shop", run.Cards.OfType<Offer>().ToList());
		void Loot()
		{
			seen?.Invoke(run, run.Status == RunStatus.Pack ? "pack" : "loot", run.Offers);
			var (index, replace) = policy?.Select(run.Offers) ?? FocusPick(run, focus);
			if (index < 0)
			{
				picks.Add("skip");
				run.Skip();
				return;
			}
			var offer = run.Offers[index];
			run.Choose(index, replace);
			picks.Add(offer.Id);
			taken?.Invoke(offer);
		}

		while (run.Status is RunStatus.Fighting or RunStatus.Reward or RunStatus.Shop or RunStatus.Pack or RunStatus.Doors or RunStatus.Won)
		{
			switch (run.Status)
			{
				case RunStatus.Won when endless > 0:
					run.Continue();
					break;
				case RunStatus.Won:
					return Done(RunStatus.Won);
				case RunStatus.Doors:
					// Preserve the historical route. With three binary forks this samples only two paths.
					var doors = run.Doors;
					var door = adaptiveDoors
						? Enumerable.Range(0, doors.Count).FirstOrDefault(i =>
							(doors[i].LootKind == Reward.Rare) == (4L * run.Hp >= 3L * run.MaxHp))
						: stageDoors?[run.Stage] ?? (int)((seed + (ulong)run.FightIndex) % (ulong)doors.Count);
					if (run.FightIndex + 1 == alternateAt)
						door = (door + 1) % doors.Count;
					picks.Add($"door:{doors[door].Id}");
					run.ChooseDoor(door);
					break;
				case RunStatus.Fighting:
					stage = run.Stage;
					log?.Add(new FightMarker(run.FightIndex, run.Fight.Enemies.Sum(u => u.Hp)));
					var result = combat?.Invoke(run.Fight, log) ?? FightBot.Play(run.Fight, log: log);
					fights.Add(new Encounter(run.Fight.Tableau.Id, result));
					if (run.Fight.Status == FightStatus.Playing)
						return Done(run.Status);
					run.FinishFight();
					if (run.Stage >= run.StageCount + endless)
						return Done(run.Status);
					break;
				case RunStatus.Reward or RunStatus.Pack:
					Loot();
					break;
				case RunStatus.Shop:
					ShowShelf();
					if (policy is null)
						Shop(run, focus, picks, taken);
					else
					{
						policy.Visit(ShowShelf);
						if (run.Status == RunStatus.Pack)
							Loot();
						run.Leave();
					}
					if (run.Stage >= run.StageCount + endless && run.Status != RunStatus.Shop)
						return Done(RunStatus.Won);
					break;
			}
		}
		return Done(run.Status);
	}

	static void Shop(Run run, string focus, List<string> picks, Action<Offer>? taken)
	{
		if (run.Hp < run.MaxHp / 2 && run.CanRest)
		{
			run.Rest();
			picks.Add("rest");
		}
		for (var i = 0; i < run.Cards.Count; i++)
		{
			if (run.Cards[i] is { } card && run.CanBuy(i) && card.Zones.Contains(focus) && Wanted(run, card, focus))
			{
				run.Buy(i, Replace(run, card, focus));
				picks.Add($"${card.Id}");
				taken?.Invoke(card);
			}
		}
		if (focus != Kit && run.Pack is { } pack && run.CanOpenPack && (pack.Zone == focus || pack.Zone == "" && run.Gold >= pack.Price + 4))
		{
			picks.Add($"pack:{pack.Id}");
			run.OpenPack();
			return;
		}
		run.Leave();
	}

	static bool Wanted(Run run, Offer offer, string focus) => !run.NeedsReplace(offer) || Replace(run, offer, focus) >= 0;

	static (int Index, int Replace) FocusPick(Run run, string focus)
	{
		var index = Pick(run, run.Offers, focus);
		return (index, index < 0 ? -1 : Replace(run, run.Offers[index], focus));
	}

	static int Pick(Run run, IReadOnlyList<Offer> offers, string focus)
	{
		if (focus == Kit)
			return -1;
		// A legendary bends the run: a player takes it, giving up something outside the focus if needed.
		for (var i = 0; i < offers.Count; i++)
		{
			if (offers[i].Rarity == Rarity.Legendary && Wanted(run, offers[i], focus))
				return i;
		}
		for (var i = 0; i < offers.Count; i++)
		{
			if (offers[i].Upgrade is null && offers[i].Zones.Contains(focus) && Wanted(run, offers[i], focus))
				return i;
		}
		if (offers.Count > 0 && offers[0].Upgrade is not null)
			return 0;
		for (var i = 0; i < offers.Count; i++)
		{
			if (!run.NeedsReplace(offers[i]))
				return i;
		}
		return -1;
	}

	/// <summary>When full, gives up the first spell or relic outside the focus; -1 if there is none to give up.</summary>
	static int Replace(Run run, Offer offer, string focus)
	{
		if (!run.NeedsReplace(offer))
			return -1;
		var zones = offer.IsSpell ? run.Bar.Select(s => s.Zones) : run.Relics.Select(r => r.Zones);
		return zones.ToList().FindIndex(z => !z.Contains(focus));
	}

	/// <summary>Two alternatives using the visible shelf and the same priorities for loot, purchases and swaps.</summary>
	sealed class Alternative(Run run, string focus, Buyer buyer, List<string> picks, Action<Offer>? taken)
	{
		// Refuse a negative priority. Fill spare slots for free at zero. Pay only for positive priorities.
		int Priority(Offer offer)
		{
			if (buyer == Buyer.Cautious)
			{
				if (offer.Spell?.Effect is SpellEffect.Bleed or SpellEffect.Rage ||
					offer.Relic?.Effects.Any(e => e is { Kind: EffectKind.Stat, Stat: Stat.MaxHp, Amount: < 0 }) == true)
					return -1;
				if (offer.Spell is { Effect: SpellEffect.Drain } or { Status: SpellStatus.Slowed } ||
					offer.Relic?.Effects.Any(e => e is { Kind: EffectKind.On, Do: TriggerAction.Heal } or { Kind: EffectKind.BlastSafe }) == true)
					return 5;
			}
			if (offer.Rarity == Rarity.Legendary)
				return 4;
			if (buyer == Buyer.Bold && (offer.Rarity == Rarity.Rare || offer.Upgrade?.Kind is UpgradeKind.Cost or UpgradeKind.Base))
				return 3;
			if (offer.Zones.Contains(focus))
				return 2;
			return offer.Upgrade is not null || offer.Rarity >= Rarity.Rare || buyer == Buyer.Bold && offer.Rarity == Rarity.Uncommon ? 1 : 0;
		}

		public (int Index, int Replace) Select(IReadOnlyList<Offer?> offers, Func<int, bool>? available = null)
		{
			var best = available is null ? -1 : 0;
			var choice = (-1, -1);
			for (var i = 0; i < offers.Count; i++)
			{
				if (offers[i] is not { } offer || available?.Invoke(i) == false)
					continue;
				var score = Priority(offer);
				if (score <= best)
					continue;
				var replace = -1;
				if (run.NeedsReplace(offer))
				{
					// Only trade up. Respect the bar's warnings about losing sources of marks or bombs.
					var held = offer.IsSpell ? run.Bar.Select(s => new Offer(s, null)) : run.Relics.Select(r => new Offer(null, r));
					replace = held.Select((item, slot) => (slot, value: Priority(item)))
						.Where(h => h.value < score && run.LostSource(offer, h.slot) == Requirement.None)
						.OrderBy(h => h.value).Select(h => h.slot).FirstOrDefault(-1);
					if (replace < 0)
						continue;
				}
				if (run.MissingRequirement(offer, replace) != Requirement.None)
					continue;
				best = score;
				choice = (i, replace);
			}
			return choice;
		}

		// One counter purchase per visit. If nothing fits, try one earned reroll, then a hold or a sealed pack.
		public void Visit(Action showShelf)
		{
			var cautious = buyer == Buyer.Cautious;
			var heal = cautious ? run.MaxHp - run.Hp >= run.ShopRules.RestHeal || 4L * run.Hp < 3L * run.MaxHp
				: 3L * run.Hp < run.MaxHp;
			if (heal && run.CanRest)
			{
				run.Rest();
				picks.Add("rest");
			}
			if (!cautious && run.Pact is { } pact && run.CanTakePact)
			{
				run.TakePact();
				picks.Add($"pact:{pact.Id}");
			}
			if (!cautious && run.Engraving is { } engraving && run.CanEngrave)
			{
				run.Engrave();
				picks.Add($"engrave:{engraving.Id}");
				taken?.Invoke(engraving);
			}

			var save = cautious && !run.FinalShopAhead ? run.ShopRules.RestPrice : 0;
			bool Affordable(int i) => run.CanBuy(i) && run.Cards[i]!.Price <= run.Gold - save;
			var choice = Select(run.Cards, Affordable);
			if (choice.Index < 0 && run.FreeReroll && run.CanReroll)
			{
				run.Reroll();
				picks.Add("reroll:free");
				showShelf();
				choice = Select(run.Cards, Affordable);
			}
			if (choice.Index >= 0)
			{
				var card = run.Cards[choice.Index]!;
				run.Buy(choice.Index, choice.Replace);
				picks.Add($"${card.Id}");
				taken?.Invoke(card);
			}
			else if (cautious && !run.FinalShopAhead)
			{
				var (hold, _) = Select(run.Cards, i => run.CanToggleReservation(i) && !run.IsLastChance(run.Cards[i]!)
					&& run.ShortfallAfterWin(run.Cards[i]!) == 0);
				if (hold < 0)
					return;
				run.ToggleReservation(hold);
				picks.Add($"hold:{run.Reserved!.Id}");
			}
			else if (!cautious && run.Pack is { } pack && run.CanOpenPack)
			{
				run.OpenPack();
				picks.Add($"pack:{pack.Id}");
			}
		}
	}
}
