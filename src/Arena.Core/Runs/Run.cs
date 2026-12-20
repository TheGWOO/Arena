using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Random;

namespace Arena.Core.Runs;

public enum RunStatus
{
	/// <summary>A fight is on: play it through <see cref="Run.Fight"/>.</summary>
	Fighting,

	/// <summary>A fight was won: pick one of <see cref="Run.Offers"/>, reroll them, or rest.</summary>
	Reward,

	/// <summary>Between two fights: pick the next one among <see cref="Run.Doors"/>.</summary>
	Path,

	Won,
	Lost,
}

/// <summary>How a spell can be improved.</summary>
public enum UpgradeKind
{
	/// <summary>+Base (half the spell's Base, at least 4).</summary>
	Base,

	/// <summary>One AP cheaper (never below 1).</summary>
	Cost,

	/// <summary>Once more per turn.</summary>
	Uses,

	/// <summary>One cell further (ranged spells).</summary>
	Range,

	/// <summary>Pushes or pulls one cell further.</summary>
	Amount,
}

/// <summary>An improvement of the spell in one slot of the bar.</summary>
public sealed record SpellUpgrade(int Slot, UpgradeKind Kind, int Amount);

/// <summary>One thing offered after a fight: a spell for the bar, a relic, or an upgrade of a spell held.</summary>
public sealed record Offer(SpellDef? Spell, RelicDef? Relic, SpellUpgrade? Upgrade = null)
{
	public string Id => Spell?.Id ?? Relic!.Id;
	public string Name => Spell?.Name ?? Relic!.Name;
	public string Text => Spell?.Text ?? Relic!.Text;
	public IReadOnlyList<string> Zones => Spell?.Zones ?? Relic!.Zones;
}

/// <summary>
/// A run: the steps of <c>run.json</c> in order, each fight picked among its step's doors, HP carried over, and a pick
/// of one of three offers after each won fight, of the kind its tableau promises (docs/design/mechanics.md §6–7).
/// Deterministic from its seed and the player's choices.
/// </summary>
public sealed class Run
{
	readonly GameContent content;
	readonly Pcg32 random;
	readonly List<SpellDef> bar;
	readonly List<RelicDef> relics;
	List<Offer> offers = [];
	TableauDef tableau = null!;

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

	/// <summary>The step of the run the current (or next) fight belongs to, from 0.</summary>
	public int FightIndex { get; private set; }

	public int FightCount => content.Run.Steps.Count;
	public RunStatus Status { get; private set; }
	public Fight Fight { get; private set; } = null!;
	public IReadOnlyList<Offer> Offers => offers;

	/// <summary>The fights the next step offers, while <see cref="Status"/> is <see cref="RunStatus.Path"/>.</summary>
	public IReadOnlyList<TableauDef> Doors =>
		Status == RunStatus.Path ? content.Run.Steps[FightIndex].Select(content.Tableau).ToList() : [];

	/// <summary>The kind of reward the current offers are: the won tableau's (spell, relic or upgrade).</summary>
	public string RewardKind => tableau.Reward;

	/// <summary>What a reroll of the offers costs, in HP.</summary>
	public int RerollCost => content.Rules.RerollHp;

	public bool CanReroll => Status == RunStatus.Reward && Hp > RerollCost;

	public Loadout Loadout => new(Hero, bar.ToList(), relics.ToList(), Hp);

	public int MaxHp => Loadout.MaxHp;

	/// <summary>Starts a run on its first step (or another, for playtests), on that step's first door.</summary>
	public static Run Start(GameContent content, ulong seed, int startAt = 0)
	{
		var run = new Run(content, seed, content.Heroes[0]) { FightIndex = startAt };
		run.StartFight(content.Tableau(content.Run.Steps[startAt][0]));
		return run;
	}

	void StartFight(TableauDef next)
	{
		tableau = next;
		Status = RunStatus.Fighting;
		Fight = Fight.Start(content, tableau, Loadout);
	}

	/// <summary>Restarts the current fight from its first turn, with the HP the run had when it began.</summary>
	public void RetryFight()
	{
		if (Status == RunStatus.Fighting)
			StartFight(tableau);
	}

	/// <summary>
	/// Gives the hero a spell or a relic of the content by its id, then restarts the current fight with it: a
	/// playtest shortcut (the game's <c>--kit</c> option), not a reward. Unknown or already held ids are ignored.
	/// </summary>
	public bool Grant(string id)
	{
		if (content.Spells.TryGetValue(id, out var spell) && bar.All(s => s.Id != id) && bar.Count < content.Rules.MaxSpells)
			bar.Add(spell);
		else if (content.Relics.TryGetValue(id, out var relic) && !relics.Contains(relic))
			relics.Add(relic);
		else
			return false;
		Hp = Math.Min(Math.Max(Hp, 1), MaxHp);
		if (Status == RunStatus.Fighting)
			StartFight(tableau);
		return true;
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
		Status = RunStatus.Reward;
		offers = MakeOffers();
		if (offers.Count == 0)
			Next();
	}

	public void Choose(int index)
	{
		if (Status != RunStatus.Reward || index < 0 || index >= offers.Count)
			throw new InvalidOperationException("No such offer.");
		var offer = offers[index];
		if (offer.Upgrade is { } upgrade)
			bar[upgrade.Slot] = Upgraded(bar[upgrade.Slot], upgrade);
		else if (offer.Spell is { } spell)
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

	/// <summary>Pays HP for three new offers of the same kind.</summary>
	public void Reroll()
	{
		if (!CanReroll)
			throw new InvalidOperationException("No reroll now.");
		Hp -= RerollCost;
		offers = MakeOffers();
	}

	/// <summary>Picks the next fight among the step's doors.</summary>
	public void ChooseDoor(int index)
	{
		var doors = Doors;
		if (index < 0 || index >= doors.Count)
			throw new InvalidOperationException("No such door.");
		StartFight(doors[index]);
	}

	void Next()
	{
		offers = [];
		FightIndex++;
		var doors = content.Run.Steps[FightIndex];
		if (doors.Count == 1)
			StartFight(content.Tableau(doors[0]));
		else
			Status = RunStatus.Path;
	}

	/// <summary>The spell with one upgrade applied.</summary>
	public static SpellDef Upgraded(SpellDef spell, SpellUpgrade upgrade) => upgrade.Kind switch
	{
		UpgradeKind.Base => spell with { Base = spell.Base + upgrade.Amount },
		UpgradeKind.Cost => spell with { Cost = Math.Max(1, spell.Cost - upgrade.Amount) },
		UpgradeKind.Uses => spell with { Uses = spell.Uses + upgrade.Amount },
		UpgradeKind.Range => spell with { RangeMax = spell.RangeMax + upgrade.Amount },
		_ => spell with { Amount = spell.Amount + upgrade.Amount },
	};

	List<Offer> MakeOffers() => RewardKind switch
	{
		"upgrade" => UpgradeOffers(),
		"spell" => ZoneOffers(content.Spells.Values
			.Where(s => bar.All(held => held.Id != s.Id) && bar.Count < content.Rules.MaxSpells)
			.Select(s => new Offer(s, null))),
		"relic" => ZoneOffers(content.Relics.Values
			.Where(r => !relics.Contains(r) && relics.Count < content.Rules.MaxRelics)
			.Select(r => new Offer(null, r))),
		_ => [],
	};

	/// <summary>
	/// Three offers of spells or relics not already held: one that shares a zone with what the hero holds, one from a
	/// zone the hero has none of, one free (docs/design/mechanics.md §6). Missing kinds fall back to any.
	/// </summary>
	List<Offer> ZoneOffers(IEnumerable<Offer> candidates)
	{
		var pool = candidates.OrderBy(o => o.Id, StringComparer.Ordinal).ToList();
		var held = bar.SelectMany(s => s.Zones).Concat(relics.SelectMany(r => r.Zones)).ToHashSet();
		// The starting kit is Force: leaning on it alone would always offer Force, so it only counts once a
		// reward has been taken.
		if (bar.Count == Hero.Bar.Count && relics.Count == 0)
			held.Clear();

		var picks = new List<Offer>();
		void Pick(Func<Offer, bool> wanted)
		{
			var choices = pool.Where(o => !picks.Contains(o) && wanted(o)).ToList();
			if (choices.Count == 0)
				choices = pool.Where(o => !picks.Contains(o)).ToList();
			if (choices.Count > 0)
				picks.Add(choices[random.NextBelow(choices.Count)]);
		}
		Pick(o => held.Count == 0 || o.Zones.Any(held.Contains));
		Pick(o => !o.Zones.Any(held.Contains) && o.Zones.All(z => picks.All(p => !p.Zones.Contains(z))));
		Pick(_ => true);
		return picks;
	}

	/// <summary>Three upgrades of the spells held, on different spells while there are enough.</summary>
	List<Offer> UpgradeOffers()
	{
		var pool = new List<SpellUpgrade>();
		for (var slot = 0; slot < bar.Count; slot++)
		{
			var s = bar[slot];
			if (s.Base > 0)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Base, Math.Max(4, (int)(s.Base / 2))));
			if (s.Cost > 1)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Cost, 1));
			if (s.Uses < 3)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Uses, 1));
			if (s.Shape == SpellShape.Ranged && s.RangeMax < 6)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Range, 1));
			if (s.Effect is SpellEffect.Push or SpellEffect.Pull)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Amount, 1));
		}
		var picks = new List<SpellUpgrade>();
		while (picks.Count < 3 && pool.Count > 0)
		{
			var fresh = pool.Where(u => picks.All(p => p.Slot != u.Slot)).ToList();
			var from = fresh.Count > 0 ? fresh : pool;
			var pick = from[random.NextBelow(from.Count)];
			picks.Add(pick);
			pool.Remove(pick);
		}
		return picks.Select(u => new Offer(bar[u.Slot], null, u)).ToList();
	}
}
