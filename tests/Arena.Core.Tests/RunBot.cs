using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>
/// Plays whole runs with <see cref="FightBot"/>, taking what leans toward one archetype (free picks, the shop's cards
/// and packs), resting when low, to see whether each direction can reach and beat the boss, and how high it scores.
/// </summary>
static class RunBot
{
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

	/// <param name="Victory">The final boss was beaten; <paramref name="Stage"/> is the last stage played, from 0.</param>
	public sealed record Report(string Focus, ulong Seed, RunStatus Status, int Reached, long BestTurn,
		IReadOnlyList<Encounter> Fights, IReadOnlyList<string> Picks, bool Victory = false, int Stage = 0);

	/// <param name="endless">How many stages of the endless climb to play after a win (0: stop at the win).</param>
	/// <param name="hero">The hero (the first by default).</param>
	/// <param name="open">The archetypes open to the offers (<see cref="Unlocks"/>); all by default.</param>
	/// <param name="seen">Told what the run shows: a source ("loot", "shop", "pack") and its offers, with the run.</param>
	/// <param name="combat">Optional alternative combat policy for the paired difficulty study.</param>
	/// <param name="alternateAt">Take the next door instead at this one-based fight number.</param>
	/// <param name="stageDoors">Optional door indices by stage for studies with one fork per stage.</param>
	public static Report Play(GameContent content, ulong seed, string focus, List<FightEvent>? log = null, int endless = 0,
		HeroDef? hero = null, IReadOnlySet<string>? open = null, Action<Run, string, IReadOnlyList<Offer>>? seen = null,
		Func<Fight, List<FightEvent>?, FightBot.Result>? combat = null, int? alternateAt = null,
		IReadOnlyList<int>? stageDoors = null)
	{
		var run = Run.Start(content, seed, hero: hero, open: open);
		var fights = new List<Encounter>();
		var picks = new List<string>();
		Report Done(RunStatus status) => new(focus, seed, status, run.FightIndex, run.BestTurn, fights, picks, run.Victory, run.Stage);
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
					var door = stageDoors?[run.Stage] ?? (int)((seed + (ulong)run.FightIndex) % (ulong)doors.Count);
					if (run.FightIndex + 1 == alternateAt)
						door = (door + 1) % doors.Count;
					picks.Add($"door:{doors[door].Id}");
					run.ChooseDoor(door);
					break;
				case RunStatus.Fighting:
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
					seen?.Invoke(run, run.Status == RunStatus.Pack ? "pack" : "loot", run.Offers);
					var index = Pick(run, run.Offers, focus);
					if (index < 0)
					{
						picks.Add("skip");
						run.Skip();
					}
					else
					{
						picks.Add(run.Offers[index].Id);
						run.Choose(index, Replace(run, run.Offers[index], focus));
					}
					break;
				case RunStatus.Shop:
					seen?.Invoke(run, "shop", run.Cards.OfType<Offer>().ToList());
					Shop(run, focus, picks);
					if (run.Stage >= run.StageCount + endless && run.Status != RunStatus.Shop)
						return Done(RunStatus.Won);
					break;
			}
		}
		return Done(run.Status);
	}

	static void Shop(Run run, string focus, List<string> picks)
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
}
