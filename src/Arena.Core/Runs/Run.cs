using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Random;

namespace Arena.Core.Runs;

public enum RunStatus
{
	/// <summary>A fight is on: play it through <see cref="Run.Fight"/>.</summary>
	Fighting,

	/// <summary>A fight was won: pick one of <see cref="Run.Offers"/>, or rest.</summary>
	Reward,

	Won,
	Lost,
}

/// <summary>One thing offered after a fight: a spell for the bar or a relic.</summary>
public sealed record Offer(SpellDef? Spell, RelicDef? Relic)
{
	public string Id => Spell?.Id ?? Relic!.Id;
	public string Name => Spell?.Name ?? Relic!.Name;
	public string Text => Spell?.Text ?? Relic!.Text;
	public IReadOnlyList<string> Zones => Spell?.Zones ?? Relic!.Zones;
}

/// <summary>
/// A run: the fights of <c>run.json</c> in order, HP carried over, and a pick of one of three offers after each won
/// fight (docs/design/mechanics.md §6–7). Deterministic from its seed and the player's choices.
/// </summary>
public sealed class Run
{
	readonly GameContent content;
	readonly Pcg32 random;
	readonly List<SpellDef> bar;
	readonly List<RelicDef> relics;
	List<Offer> offers = [];

	Run(GameContent content, ulong seed, HeroDef hero)
	{
		this.content = content;
		Seed = seed;
		Hero = hero;
		random = new Pcg32(seed, stream: 7);
		bar = hero.Bar.Select(id => content.Spells[id]).ToList();
		relics = [];
		Hp = hero.Hp;
	}

	public ulong Seed { get; }
	public HeroDef Hero { get; }
	public IReadOnlyList<SpellDef> Bar => bar;
	public IReadOnlyList<RelicDef> Relics => relics;
	public int Hp { get; private set; }
	public int FightIndex { get; private set; }
	public int FightCount => content.Run.Fights.Count;
	public RunStatus Status { get; private set; }
	public Fight Fight { get; private set; } = null!;
	public IReadOnlyList<Offer> Offers => offers;

	/// <summary>The kind of reward the current offers are (<c>spell</c> or <c>relic</c>).</summary>
	public string RewardKind => FightIndex < content.Run.Rewards.Count ? content.Run.Rewards[FightIndex] : "";

	public Loadout Loadout => new(Hero, bar.ToList(), relics.ToList(), Hp);

	public int MaxHp => Loadout.MaxHp;

	public static Run Start(GameContent content, ulong seed, int startAt = 0)
	{
		var run = new Run(content, seed, content.Heroes[0]) { FightIndex = startAt };
		run.StartFight();
		return run;
	}

	void StartFight()
	{
		Status = RunStatus.Fighting;
		Fight = Fight.Start(content, content.Tableau(content.Run.Fights[FightIndex]), Loadout);
	}

	/// <summary>
	/// Gives the hero a spell or a relic of the content by its id, then restarts the current fight with it: a
	/// playtest shortcut (the game's <c>--kit</c> option), not a reward. Unknown or already held ids are ignored.
	/// </summary>
	public bool Grant(string id)
	{
		if (content.Spells.TryGetValue(id, out var spell) && !bar.Contains(spell) && bar.Count < content.Rules.MaxSpells)
			bar.Add(spell);
		else if (content.Relics.TryGetValue(id, out var relic) && !relics.Contains(relic))
			relics.Add(relic);
		else
			return false;
		Hp = Math.Min(Math.Max(Hp, 1), MaxHp);
		if (Status == RunStatus.Fighting)
			StartFight();
		return true;
	}

	/// <summary>Restarts the current fight from its first turn, with the HP the run had when it began.</summary>
	public void RetryFight()
	{
		if (Status == RunStatus.Fighting)
			StartFight();
	}

	/// <summary>Call once the fight is over: carries the HP, then offers the reward, or ends the run.</summary>
	public void FinishFight()
	{
		if (Status != RunStatus.Fighting || Fight.Status == FightStatus.Playing)
			throw new InvalidOperationException("The fight is not over.");
		if (Fight.Status == FightStatus.Lost)
		{
			Hp = 0;
			Status = RunStatus.Lost;
			return;
		}
		Hp = Math.Min(MaxHp, Fight.Hp + content.Rules.HealAfterFight);
		if (FightIndex == FightCount - 1)
		{
			Status = RunStatus.Won;
			return;
		}
		offers = MakeOffers();
		Status = RunStatus.Reward;
	}

	public void Choose(int index)
	{
		if (Status != RunStatus.Reward || index < 0 || index >= offers.Count)
			throw new InvalidOperationException("No such offer.");
		var offer = offers[index];
		if (offer.Spell is { } spell)
			bar.Add(spell);
		else
			relics.Add(offer.Relic!);
		Hp = Math.Min(Hp, MaxHp);
		Next();
	}

	/// <summary>Takes no offer and heals instead.</summary>
	public void Rest()
	{
		if (Status != RunStatus.Reward)
			throw new InvalidOperationException("Not between fights.");
		Hp = Math.Min(MaxHp, Hp + content.Rules.RestHeal);
		Next();
	}

	void Next()
	{
		offers = [];
		FightIndex++;
		StartFight();
	}

	/// <summary>
	/// Three offers of the reward's kind, none already held: one that shares a zone with what the hero holds, one from
	/// a zone the hero has none of, one free (docs/design/mechanics.md §6). Missing kinds fall back to any.
	/// </summary>
	List<Offer> MakeOffers()
	{
		var pool = RewardKind == "spell"
			? content.Spells.Values.Where(s => !bar.Contains(s) && !content.Heroes.Any(h => h.Bar.Contains(s.Id)))
				.Where(_ => bar.Count < content.Rules.MaxSpells).Select(s => new Offer(s, null)).ToList()
			: content.Relics.Values.Where(r => !relics.Contains(r))
				.Where(_ => relics.Count < content.Rules.MaxRelics).Select(r => new Offer(null, r)).ToList();
		pool = pool.OrderBy(o => o.Id, StringComparer.Ordinal).ToList();
		var held = bar.SelectMany(s => s.Zones).Concat(relics.SelectMany(r => r.Zones)).ToHashSet();
		// The starting kit is Force: leaning on it alone would always offer Force, so it only counts once a
		// reward has been taken.
		if (bar.Count == Hero.Bar.Count && relics.Count == 0)
			held.Clear();

		var picks = new List<Offer>();
		void Pick(Func<Offer, bool> wanted)
		{
			var candidates = pool.Where(o => !picks.Contains(o) && wanted(o)).ToList();
			if (candidates.Count == 0)
				candidates = pool.Where(o => !picks.Contains(o)).ToList();
			if (candidates.Count > 0)
				picks.Add(candidates[random.NextBelow(candidates.Count)]);
		}
		Pick(o => held.Count == 0 || o.Zones.Any(held.Contains));
		Pick(o => !o.Zones.Any(held.Contains) && o.Zones.All(z => picks.All(p => !p.Zones.Contains(z))));
		Pick(_ => true);
		return picks;
	}
}
