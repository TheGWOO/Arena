using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Random;

namespace Arena.Core.Runs;

public enum RunStatus
{
	/// <summary>A fight is on: play it through <see cref="Run.Fight"/>.</summary>
	Fighting,

	/// <summary>A fight was won: take one of <see cref="Run.Offers"/> for free, or skip.</summary>
	Reward,

	/// <summary>The shop: buy, open a pack, take the pact, rest, reroll, then leave.</summary>
	Shop,

	/// <summary>A pack is open: take one of <see cref="Run.Offers"/>, or none.</summary>
	Pack,

	/// <summary>Between two fights: pick the next one among <see cref="Run.Doors"/>.</summary>
	Doors,

	/// <summary>The final boss is beaten: the run is won. <see cref="Run.Continue"/> goes on into the endless climb.</summary>
	Won,

	/// <summary>The hero died; a run with <see cref="Run.Victory"/> was still won.</summary>
	Lost,
}

/// <summary>
/// What a won fight opens, from its loot to leaving the shop: one kind of thing at a time (docs/design/pool.md,
/// « Exposure »). The door shows it before the fight.
/// </summary>
public enum Phase
{
	/// <summary>Spells: the loot and the shop's cards and pack are spells.</summary>
	Spells,

	/// <summary>Relics (rare ones after a hard door): the loot and the shop's cards and pack are relics.</summary>
	Relics,

	/// <summary>The forge: upgrades of the spells held, the pact and the rest; no pack.</summary>
	Forge,
}

/// <summary>How a spell can be improved.</summary>
public enum UpgradeKind
{
	/// <summary>+Base (a share of the spell's Base, <see cref="UpgradeRules"/>).</summary>
	Base,

	/// <summary>One AP cheaper (never below 1).</summary>
	Cost,

	/// <summary>Once more per turn.</summary>
	Uses,

	/// <summary>One cell further (ranged spells).</summary>
	Range,

	/// <summary>Pushes or pulls one cell further.</summary>
	Amount,

	// Engravings add a verb to a compatible spell without replacing its other properties.
	Cross,
	Mark,
	Turn,
	Push,
}

/// <summary>An improvement of the spell in one slot of the bar.</summary>
public sealed record SpellUpgrade(int Slot, UpgradeKind Kind, int Amount);

/// <summary>The bar's slots that share an archetype with an offer.</summary>
public sealed record BuildEcho(IReadOnlyList<int> Slots);

/// <summary>One thing offered: a spell for the bar, a relic, or an upgrade of a spell held; free, or at a price in gold.</summary>
public sealed record Offer(SpellDef? Spell, RelicDef? Relic, SpellUpgrade? Upgrade = null, int Price = 0)
{
	public string Id => Spell?.Id ?? Relic!.Id;
	public string Name => Spell?.Name ?? Relic!.Name;
	public string Text => Spell?.Text ?? Relic!.Text;
	public IReadOnlyList<string> Zones => Spell?.Zones ?? Relic!.Zones;
	public bool IsSpell => Upgrade is null && Spell is not null;
	public bool IsRelic => Relic is not null;

	/// <summary>Its tier: the spell's or the relic's; an upgrade is common.</summary>
	public Rarity Rarity => Upgrade is not null ? Rarity.Common : Relic?.Rarity ?? Spell!.Rarity;
}

/// <summary>
/// A run: the stages of <c>run.json</c>, their steps in order, each fight picked among its step's doors, HP carried
/// over. After each won fight: a free pick of the door's kind (or skip), then the shop (docs/design/mechanics.md §7);
/// after a boss, a heart first. Beating the last stage's boss wins the run; the endless climb replays the stages,
/// growing (docs/design/climb.md). Deterministic from its seed and the player's choices.
/// </summary>
public sealed partial class Run
{
	readonly GameContent content;
	readonly Pcg32 random;
	readonly Dictionary<string, string> replacements = [];
	readonly List<SpellDef> bar;
	readonly List<RelicDef> relics;
	readonly Dictionary<int, long> bossHp = [];
	readonly HashSet<int> interceptions = [];

	/// <summary>The archetypes open to this run's offers, or null for all (docs/design/pool.md, « Exposure »).</summary>
	readonly IReadOnlySet<string>? open;

	/// <summary>How many times each growing relic held has grown (docs/design/pool.md, « Growth »).</summary>
	Dictionary<string, int> stacks = [];
	List<Offer> offers = [];
	List<Offer?> cards = [];
	TableauDef tableau = null!;
	int enemyHpNext;
	int rerolls;

	Run(GameContent content, ulong seed, HeroDef hero, IReadOnlySet<string>? open)
	{
		this.content = content;
		this.open = open?.ToHashSet();
		Seed = seed;
		Hero = hero;
		random = new Pcg32(seed, stream: 7);
		// Choose once, independently of loot, shopping and the hero. The base route is also an option.
		var route = new Pcg32(seed, stream: 1030);
		foreach (var group in content.Run.Variations)
		{
			var choice = route.NextBelow(group.Alternatives.Count + 1);
			if (choice > 0)
				foreach (var (id, board) in group.Boards.Zip(group.Alternatives[choice - 1]))
					replacements.Add(id, board);
		}
		bar = hero.Bar.Select(id => content.Spells[id]).ToList();
		relics = [];
		Hp = hero.Hp;
		Gold = content.Shop.GoldStart;
	}

	public ulong Seed { get; }

	/// <summary>The hero as chosen, before the hearts.</summary>
	public HeroDef Hero { get; }

	/// <summary>The bosses beaten before the endless climb (which gives none): each gave <see cref="RunDef.Heart"/> max HP.</summary>
	public int Hearts { get; private set; }

	/// <summary>The bosses beaten in this run, the endless climb's included: they open content (<see cref="Unlocks"/>).</summary>
	public int BossesBeaten { get; private set; }

	/// <summary>The legendaries this run's loot has shown (docs/design/pool.md, « Rarity »).</summary>
	public int LegendariesShown { get; private set; }

	/// <summary>The bosses' loots given in this run.</summary>
	int bossLoots;

	/// <summary>The final boss is beaten: the run is won, whatever happens in the endless climb.</summary>
	public bool Victory { get; private set; }
	public IReadOnlyList<SpellDef> Bar => bar;
	public IReadOnlyList<RelicDef> Relics => relics;
	public int Hp { get; private set; }
	public int Gold { get; private set; }

	/// <summary>Max HP given up to pacts.</summary>
	public int MaxHpLost { get; private set; }

	/// <summary>The best turn's total of the run, across its fights.</summary>
	public long BestTurn { get; private set; }

	/// <summary>The gold the last won fight gave, and whether it was won without losing HP.</summary>
	public int LastGold { get; private set; }
	public bool LastClean { get; private set; }

	/// <summary>The step of the run the current (or next) fight belongs to, from 0; past <see cref="FightCount"/> in the endless climb.</summary>
	public int FightIndex { get; private set; }

	/// <summary>The steps of the stages: the last one is the final boss.</summary>
	public int FightCount => content.Run.Steps.Count;

	/// <summary>The stage of the current (or next) fight, from 0; from <see cref="StageCount"/> on, the endless climb.</summary>
	public int Stage => Place(FightIndex).Stage;

	/// <summary>The step of the current (or next) fight within its stage, from 0, and the stage's steps.</summary>
	public int Step => Place(FightIndex).Step;
	public int StepCount => content.Run.Stages[Place(FightIndex).Defined].Steps.Count;

	public int StageCount => content.Run.Stages.Count;

	public bool Endless => Stage >= StageCount;

	/// <summary>How the current stage grows the enemies, and their titan mark (the stage, from 0).</summary>
	public Scale Scale => ScaleOf(Stage);

	/// <summary>The final boss's total HP at its stage: the titan promised from the first door.</summary>
	public long FinalBossHp => BossHp(StageCount - 1);

	/// <summary>The current stage's boss's total HP at the stage's scale (its first boss door).</summary>
	public long StageBossHp => BossHp(Stage);

	long BossHp(int stage)
	{
		if (bossHp.TryGetValue(stage, out var hp))
			return hp;
		var boss = BossOf(stage);
		hp = boss is null ? 0 : Fight.Start(content, boss, Loadout.Fresh(content), ScaleOf(stage)).StartEnemyHp;
		bossHp[stage] = hp;
		return hp;
	}
	public RunStatus Status { get; private set; }
	public Fight Fight { get; private set; } = null!;
	public IReadOnlyList<Offer> Offers => offers;

	/// <summary>The fights the next step offers, while <see cref="Status"/> is <see cref="RunStatus.Doors"/>.</summary>
	public IReadOnlyList<TableauDef> Doors =>
		Status == RunStatus.Doors ? DoorsAt(FightIndex).Select(content.Tableau).ToList() : [];

	/// <summary>Doors to plan for during a fight or its shop. At the doors themselves, the same choices as Doors.</summary>
	public IReadOnlyList<TableauDef> NextDoors => Status switch
	{
		RunStatus.Lost or RunStatus.Won => [],
		RunStatus.Doors => Doors,
		_ when FightIndex == FightCount - 1 && !Victory => [],
		_ => DoorsAt(FightIndex + 1).Select(content.Tableau).ToList(),
	};

	/// <summary>The boss of this stage, including its replay in the endless climb. Null for a stage without a boss.</summary>
	public TableauDef? StageBoss => BossOf(Stage);

	TableauDef? BossOf(int stage)
	{
		var definition = content.Run.Stages[stage % StageCount];
		if (interceptions.Contains(stage))
			return content.Tableau(definition.Interception!.SoloBoss);
		return definition.Steps.SelectMany(step => step).Select(BoardId).Select(content.Tableau).FirstOrDefault(t => t.Boss);
	}

	/// <summary>Two possible boss totals before a fork. The escort normally reaches the boss.</summary>
	public (string Door, string Escort, long SoloHp)? InterceptionAhead()
	{
		var (stage, step, defined) = Place(Status == RunStatus.Doors ? FightIndex : FightIndex + 1);
		var route = content.Run.Stages[defined];
		if (route.Interception is not { } choice || step != route.Steps.Count - 2 || NextDoors.Count != 2)
			return null;
		var solo = Fight.Start(content, content.Tableau(choice.SoloBoss), Loadout, ScaleOf(stage));
		return (choice.Door, content.Enemies[choice.Enemy].Name, solo.StartEnemyHp);
	}

	/// <summary>What to prepare for. Loot and purchases look ahead, even at a stage boundary.
	/// The live boss keeps its actual starting total. Endless scaling always uses the unmodified totals.</summary>
	public (int Stage, int Step, TableauDef? Boss, long BossHp) ForecastStage()
	{
		var between = Status is RunStatus.Reward or RunStatus.Shop or RunStatus.Pack or RunStatus.Doors;
		var (stage, step, _) = Place(FightIndex + (between && Status != RunStatus.Doors ? 1 : 0));
		var boss = stage == Stage ? StageBoss : BossOf(stage);
		var hp = !between && Fight.Tableau.Boss ? Fight.StartEnemyHp
			: between && enemyHpNext != 0 && boss is not null && NextDoors.Contains(boss) ? DoorHp(boss)
			: BossHp(stage);
		return (stage, step, boss, hp);
	}

	/// <summary>A door's enemy HP before choosing it. Apply a pact before each enemy's two rounding steps.</summary>
	public long DoorHp(TableauDef door)
	{
		var stage = Place(Status == RunStatus.Doors ? FightIndex : FightIndex + 1).Stage;
		var board = Status == RunStatus.Fighting ? door : WithPact(door);
		return Fight.Start(content, board, Loadout, ScaleOf(stage)).StartEnemyHp;
	}

	/// <summary>The kind of reward the current free offers are: the won tableau's; a boss's is rare unless it names one.</summary>
	public Reward RewardKind => tableau.Reward == Reward.None && tableau.Boss ? Reward.Rare : tableau.Reward;

	/// <summary>The kind of thing the won fight opens, loot and shop alike: the reward's kind (a rare one opens relics).</summary>
	public Phase Phase => RewardKind switch
	{
		Reward.Spell => Phase.Spells,
		Reward.Upgrade => Phase.Forge,
		_ => Phase.Relics,
	};

	/// <summary>Whether a thing of these zones can be offered in this run: all its zones are open.</summary>
	public bool IsOpen(IReadOnlyList<string> zones) => open is null || zones.All(open.Contains);

	// ---- The shop ----

	/// <summary>The cards for sale; a sold one is null.</summary>
	public IReadOnlyList<Offer?> Cards => cards;

	/// <summary>The pack for sale this visit, until bought.</summary>
	public PackDef? Pack { get; private set; }

	/// <summary>The pack being opened, while <see cref="Status"/> is <see cref="RunStatus.Pack"/>.</summary>
	public PackDef? OpenedPack { get; private set; }

	/// <summary>The pact offered this visit, until taken.</summary>
	public PactDef? Pact { get; private set; }

	public bool Rested { get; private set; }

	public bool FreeReroll { get; private set; }

	/// <summary>Only paid rerolls raise the price during a visit.</summary>
	public int RerollCost => FreeReroll ? 0 : content.Shop.RerollPrice + rerolls * content.Shop.RerollStep;

	public ShopDef ShopRules => content.Shop;

	public Loadout Loadout => new(Grown, bar.ToList(), relics.ToList(), Hp, MaxHpLost, new Dictionary<string, int>(stacks));

	/// <summary>How many times this growing relic has grown in the run.</summary>
	public int StacksOf(RelicDef relic) => stacks.GetValueOrDefault(relic.Id);

	/// <summary>The hero with the hearts' max HP.</summary>
	HeroDef Grown => Hero with { Hp = Hero.Hp + Hearts * content.Run.Heart };

	public int MaxHp => Loadout.MaxHp;

	/// <summary>
	/// Starts a run with a hero (the first one by default) on its first step (or another, for playtests: with the
	/// hearts of the bosses before it, healed), on that step's first door.
	/// </summary>
	/// <param name="open">The archetypes open to the offers (<see cref="Unlocks.Archetypes"/>); all by default.</param>
	/// <param name="door">Which door of the first step (playtests: the hard one is 1); the first by default.</param>
	public static Run Start(GameContent content, ulong seed, int startAt = 0, HeroDef? hero = null, IReadOnlySet<string>? open = null,
		int door = 0)
	{
		var run = new Run(content, seed, hero ?? content.Heroes[0], open) { FightIndex = startAt };
		run.Hearts = Enumerable.Range(0, Math.Min(startAt, run.FightCount)).Count(i => run.DoorsAt(i).Any(id => content.Tableau(id).Boss));
		run.bossLoots = run.Hearts;
		run.Victory = startAt >= run.FightCount;
		run.Hp = run.MaxHp;
		var doors = run.DoorsAt(startAt);
		run.StartFight(content.Tableau(doors[Math.Clamp(door, 0, doors.Count - 1)]));
		return run;
	}

	/// <summary>The first step of a stage (from 0; past the stages, the endless climb's).</summary>
	public static int StageStart(GameContent content, int stage)
	{
		var stages = content.Run.Stages;
		var index = 0;
		for (var s = 0; s < stage; s++)
			index += stages[s % stages.Count].Steps.Count;
		return index;
	}

	/// <summary>Where a step of the run is: its stage, its step in it, and the defined stage whose doors it uses.</summary>
	(int Stage, int Step, int Defined) Place(int index)
	{
		var stages = content.Run.Stages;
		var stage = 0;
		while (index >= stages[stage % stages.Count].Steps.Count)
			index -= stages[stage++ % stages.Count].Steps.Count;
		return (stage, index, stage % stages.Count);
	}

	string BoardId(string id) => replacements.GetValueOrDefault(id, id);

	IReadOnlyList<string> DoorsAt(int index)
	{
		var (stage, step, defined) = Place(index);
		if (interceptions.Contains(stage) && step == content.Run.Stages[defined].Steps.Count - 1)
			return [content.Run.Stages[defined].Interception!.SoloBoss];
		return content.Run.Stages[defined].Steps[step].Select(BoardId).ToArray();
	}

	/// <summary>
	/// A stage's scale: its own, or in the endless climb, the replayed stage's own HP scale grown so its boss has the
	/// final boss's HP times the endless growth, and the last stage's damage grown by the endless percents. The
	/// tableaux keep the notches made for their stage: stage 1's, at stage 3's scale, would be a wall.
	/// </summary>
	Scale ScaleOf(int stage)
	{
		var run = content.Run;
		var last = run.Stages.Count - 1;
		if (stage <= last)
			return new Scale(run.Stages[stage].HpPercent, run.Stages[stage].DamagePercent, stage);
		double growth = 1;
		long damage = run.Stages[last].DamagePercent;
		for (var s = last; s < stage; s++)
		{
			growth = Math.Min(MaxPercent, growth * run.EndlessHpPercent / 100);
			damage = Math.Min(MaxPercent, damage * run.EndlessDamagePercent / 100);
		}
		var replayed = stage % run.Stages.Count;
		var own = BossHp(replayed);
		var hp = own > 0
			? run.Stages[replayed].HpPercent * (double)BossHp(last) / own * growth
			: run.Stages[last].HpPercent * growth;
		return new Scale((int)Math.Min(MaxPercent, Math.Round(hp)), (int)damage, stage);
	}

	/// <summary>The endless climb's growth stops here, so a fight's numbers stay within an int.</summary>
	const long MaxPercent = 1_000_000;

	TableauDef WithPact(TableauDef board) => enemyHpNext == 0 ? board
		: board with { HpPercent = board.HpPercent * (100 + enemyHpNext) / 100 };

	void StartFight(TableauDef next)
	{
		var (stage, step, defined) = Place(FightIndex);
		var route = content.Run.Stages[defined];
		if (route.Interception is { } choice && step == route.Steps.Count - 2 && next.Id == choice.Door)
		{
			interceptions.Add(stage);
			bossHp.Remove(stage);
		}
		tableau = next;
		Status = RunStatus.Fighting;
		Fight = Fight.Start(content, WithPact(tableau), Loadout, Scale);
	}

	/// <summary>Restarts the current fight from its first turn, with the HP the run had when it began.</summary>
	public void RetryFight()
	{
		if (Status == RunStatus.Fighting)
			Fight = Fight.Start(content, Fight.Tableau, Loadout, Fight.Scale);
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
			RetryFight();
		return true;
	}

	/// <summary>
	/// Call once the fight is over: carries the HP, pays the gold; after a boss, gives its heart and heals in full. Then
	/// offers the reward, or wins the run at the final boss (<see cref="Continue"/> goes on), or ends it.
	/// </summary>
	public void FinishFight() => Finish(Fight.Status);

	/// <summary>
	/// Ends the current fight as won, with the HP the hero has now: a playtest shortcut (the game's captures, tests), not
	/// a rule. Then as <see cref="FinishFight"/>: gold, the boss's heart, the loot of the door's phase.
	/// </summary>
	public void Win()
	{
		if (Status != RunStatus.Fighting)
			throw new InvalidOperationException("No fight to win.");
		Finish(FightStatus.Won);
	}

	void Finish(FightStatus result)
	{
		if (Status != RunStatus.Fighting || result == FightStatus.Playing)
			throw new InvalidOperationException("The fight is not over.");
		BestTurn = Math.Max(BestTurn, Fight.BestTurn);
		if (result == FightStatus.Lost)
		{
			Reserved = null;
			Hp = 0;
			Status = RunStatus.Lost;
			return;
		}
		LastClean = Fight.Hp >= Hp;
		FreeReroll = Fight.ChallengeMet;
		stacks = new Dictionary<string, int>(Fight.Stacks);
		var shop = content.Shop;
		LastGold = (tableau.Boss ? shop.GoldBoss : shop.GoldPerFight) + (LastClean ? shop.GoldClean : 0);
		Gold += LastGold;
		Hp = Math.Min(MaxHp, Fight.Hp + content.Rules.HealAfterFight);
		enemyHpNext = 0;
		if (tableau.Boss)
			BossesBeaten++;
		if (tableau.Boss && !Endless)
		{
			Hearts++;
			Hp = MaxHp;
		}
		if (FightIndex == FightCount - 1)
		{
			Victory = true;
			Status = RunStatus.Won;
			return;
		}
		OfferReward();
	}

	/// <summary>After the final boss: its reward, then the shop and the endless climb's first stage.</summary>
	public void Continue()
	{
		if (Status != RunStatus.Won)
			throw new InvalidOperationException("The run is not won.");
		OfferReward();
	}

	void OfferReward()
	{
		seen.Clear();
		batch = 0;
		Status = RunStatus.Reward;
		offers = MakeOffers();
		if (offers.Count == 0)
			OpenShop();
	}

	/// <summary>Whether taking this offer needs a spell or a relic given up: the bar or the relic slots are full.</summary>
	public bool NeedsReplace(Offer offer) =>
		offer.IsSpell && bar.Count >= content.Rules.MaxSpells || offer.IsRelic && relics.Count >= content.Rules.MaxRelics;

	/// <summary>
	/// Takes one of the free offers (after a fight, or from a pack). When the bar or the relic slots are full,
	/// <paramref name="replace"/> names the spell or relic it replaces.
	/// </summary>
	public void Choose(int index, int replace = -1)
	{
		if (Status is not (RunStatus.Reward or RunStatus.Pack) || index < 0 || index >= offers.Count)
			throw new InvalidOperationException("No such offer.");
		Take(offers[index], replace);
		AfterPick();
	}

	/// <summary>Takes nothing from the free offers or the open pack: no cost.</summary>
	public void Skip()
	{
		if (Status is not (RunStatus.Reward or RunStatus.Pack))
			throw new InvalidOperationException("Nothing to skip.");
		AfterPick();
	}

	void AfterPick()
	{
		Remember(offers);
		offers = [];
		if (Status == RunStatus.Pack)
		{
			OpenedPack = null;
			Status = RunStatus.Shop;
		}
		else
			OpenShop();
	}

	/// <summary>
	/// The build as it would be with this offer taken (replacing <paramref name="replace"/> when full): what a choice
	/// previews, stats before → after (docs/design/mechanics.md §7, « The build during a choice »).
	/// </summary>
	public Loadout LoadoutWith(Offer offer, int replace = -1)
	{
		var newBar = bar.ToList();
		var newRelics = relics.ToList();
		Apply(newBar, newRelics, offer, replace);
		var loadout = new Loadout(Grown, newBar, newRelics, Hp, MaxHpLost, stacks);
		return loadout with { Hp = Math.Min(Hp, loadout.MaxHp) };
	}

	/// <summary>Puts the offer in the bar or the relics; false if they are full and <paramref name="replace"/> names none.</summary>
	bool Apply(List<SpellDef> spells, List<RelicDef> held, Offer offer, int replace)
	{
		if (offer.Upgrade is { } upgrade)
		{
			spells[upgrade.Slot] = Upgraded(spells[upgrade.Slot], upgrade);
			return true;
		}
		return offer.Spell is { } spell
			? Put(spells, spell, replace, content.Rules.MaxSpells)
			: Put(held, offer.Relic!, replace, content.Rules.MaxRelics);
	}

	static bool Put<T>(List<T> list, T item, int replace, int max)
	{
		if (list.Count < max)
			list.Add(item);
		else if (replace >= 0 && replace < list.Count)
			list[replace] = item;
		else
			return false;
		return true;
	}

	/// <summary>
	/// What in the bar shares an archetype with this offer: the slots that light up in the archetype's colour when the
	/// offer is hovered. An upgrade echoes its own slot.
	/// </summary>
	public BuildEcho Echo(Offer offer)
	{
		var zones = offer.Zones;
		bool Shares(IReadOnlyList<string> other) => other.Any(zones.Contains);
		var slots = Enumerable.Range(0, bar.Count)
			.Where(i => offer.Upgrade?.Slot == i || offer.Upgrade is null && Shares(bar[i].Zones) && bar[i].Id != offer.Id)
			.ToList();
		return new BuildEcho(slots);
	}

	void Take(Offer offer, int replace)
	{
		// A relic given up loses what it grew.
		var given = offer.IsRelic && NeedsReplace(offer) && replace >= 0 && replace < relics.Count ? relics[replace].Id : null;
		if (!Apply(bar, relics, offer, replace))
			throw new InvalidOperationException("Full: name what it replaces.");
		if (IsReserved(offer))
			Reserved = null;
		if (given is not null)
			stacks.Remove(given);
		Hp = Math.Min(Hp, MaxHp);
	}

	// ---- The shop ----

	void OpenShop()
	{
		Status = RunStatus.Shop;
		rerolls = 0;
		Rested = false;
		Engraving = DrawEngraving(tableau, FightIndex);
		packContents = [];
		returned = Reserved;
		cards = ShopCards();
		Remember(cards.OfType<Offer>());
		var shop = content.Shop;
		StockPack();
		Pact = Phase == Phase.Forge && shop.Pacts.Count > 0 ? shop.Pacts[random.NextBelow(shop.Pacts.Count)] : null;
	}

	/// <summary>Buys a card of the shop (naming what it replaces if full).</summary>
	public void Buy(int index, int replace = -1)
	{
		if (!CanBuy(index))
			throw new InvalidOperationException("Not for sale, or too dear.");
		var card = cards[index]!;
		var vacated = VacatedCards(card, replace);
		var losesEngraving = VacatesEngraving(card, replace);
		Take(card, replace);
		if (losesEngraving)
			Engraving = null;
		foreach (var stale in vacated)
			cards[stale] = null;
		Gold -= card.Price;
		cards[index] = null;
	}

	public bool CanBuy(int index) =>
		Status == RunStatus.Shop && index >= 0 && index < cards.Count && cards[index] is { } card && card.Price <= Gold;

	public bool CanOpenPack => Status == RunStatus.Shop && Pack is { } pack && pack.Price <= Gold;

	/// <summary>Buys the pack and opens it: pick one of its offers, or none.</summary>
	public void OpenPack()
	{
		if (!CanOpenPack)
			throw new InvalidOperationException("No pack, or too dear.");
		var pack = Pack!;
		Gold -= pack.Price;
		Pack = null;
		OpenedPack = pack;
		offers = packContents;
		packContents = [];
		Status = RunStatus.Pack;
	}

	IEnumerable<RelicDef> PactRelics() => RelicPool(Plain).Where(r => cards.All(c => c?.Relic != r));

	/// <summary>Whether the pact can be taken: it must leave the hero alive, with some max HP.</summary>
	public bool CanTakePact => Status == RunStatus.Shop && Pact is { } p && Hp > p.Hp && MaxHp - p.MaxHp >= content.Shop.PactMaxHpFloor
		&& (p.Gain != Reward.Relic || relics.Count < content.Rules.MaxRelics && PactRelics().Any());

	/// <summary>Takes the pact: pays its cost, gets its gain.</summary>
	public void TakePact()
	{
		if (!CanTakePact)
			throw new InvalidOperationException("No pact to take.");
		var pact = Pact!;
		Pact = null;
		Hp -= pact.Hp;
		MaxHpLost += pact.MaxHp;
		enemyHpNext += pact.EnemyHp;
		Gold += pact.Gold;
		if (pact.Gain == Reward.Relic)
		{
			var pool = PactRelics().ToList();
			relics.Add(pool[random.NextBelow(pool.Count)]);
		}
		else if (pact.Gain == Reward.Upgrade && UpgradeOffers().FirstOrDefault() is { } upgrade)
			Take(upgrade, -1);
		Hp = Math.Min(Hp, MaxHp);
	}

	public bool CanRest => Status == RunStatus.Shop && !Rested && Hp < MaxHp && Gold >= content.Shop.RestPrice;

	/// <summary>Pays gold to heal, once a visit.</summary>
	public void Rest()
	{
		if (!CanRest)
			throw new InvalidOperationException("No rest now.");
		Gold -= content.Shop.RestPrice;
		Hp = Math.Min(MaxHp, Hp + content.Shop.RestHeal);
		Rested = true;
	}

	public bool CanReroll => Status == RunStatus.Shop && Gold >= RerollCost && FreshSlots > 0 && HasStock();

	// Being able to pay for a reroll must not mean paying for the same shelf in a different order.
	bool HasStock() => Phase switch
	{
		Phase.Spells => ForSale(SpellPool()).Any(o => !cards.Contains(o)),
		Phase.Relics => ForSale(RelicOffers(Plain)).Any(o => !cards.Contains(o)),
		_ => ShopRules.Upgrades.Offers > 0 && UpgradePool().Any(u => cards.All(c => c?.Upgrade != u)),
	};

	/// <summary>Pays gold for new cards; each reroll of the visit costs more.</summary>
	public void Reroll()
	{
		if (!CanReroll)
			throw new InvalidOperationException("No reroll now.");
		Gold -= RerollCost;
		if (FreeReroll)
			FreeReroll = false;
		else
			rerolls++;
		cards = ShopCards();
		Remember(cards.OfType<Offer>());
	}

	/// <summary>Leaves the shop: the doors to the next fight, or the next fight.</summary>
	public void Leave()
	{
		if (Status != RunStatus.Shop)
			throw new InvalidOperationException("Not in the shop.");
		if (Reserved is { } held && IsLastChance(held))
			Reserved = null;
		returned = null;
		cards = [];
		packContents = [];
		Pack = null;
		Pact = null;
		FreeReroll = false;
		Engraving = null;
		FightIndex++;
		var doors = DoorsAt(FightIndex);
		if (doors.Count == 1)
			StartFight(content.Tableau(doors[0]));
		else
			Status = RunStatus.Doors;
	}

	/// <summary>Picks the next fight among the step's doors.</summary>
	public void ChooseDoor(int index)
	{
		var doors = Doors;
		if (index < 0 || index >= doors.Count)
			throw new InvalidOperationException("No such door.");
		StartFight(doors[index]);
	}

	/// <summary>The spell with one upgrade applied.</summary>
	public static SpellDef Upgraded(SpellDef spell, SpellUpgrade upgrade) => upgrade.Kind switch
	{
		UpgradeKind.Base => spell with { Base = spell.Base + upgrade.Amount },
		UpgradeKind.Cost => spell with { Cost = Math.Max(1, spell.Cost - upgrade.Amount) },
		UpgradeKind.Uses => spell with { Uses = spell.Uses + upgrade.Amount },
		UpgradeKind.Range => spell with { RangeMax = spell.RangeMax + upgrade.Amount },
		UpgradeKind.Amount => spell with { Amount = spell.Amount + upgrade.Amount },
		UpgradeKind.Cross => spell with { Area = Area.Cross, Aim = Aim.Cell },
		UpgradeKind.Mark => spell with { Status = SpellStatus.Prey },
		UpgradeKind.Turn => spell with { Turns = true },
		UpgradeKind.Push => spell with { Effect = SpellEffect.Push, Amount = upgrade.Amount },
		_ => throw new ArgumentOutOfRangeException(nameof(upgrade)),
	};

	// ---- What is offered ----

	IEnumerable<Offer> SpellPool(string zone = "") => content.Spells.Values
		.Where(s => bar.All(held => held.Id != s.Id) && (zone == "" || s.Zones.Contains(zone)) && IsOpen(s.Zones) && HasSource(Needs(s)))
		.Select(s => new Offer(s, null, Price: content.Shop.PriceOf(spell: true, s.Rarity)));

	/// <summary>Relics below rare: drawn by weight.</summary>
	static bool Plain(RelicDef r) => r.Rarity <= Rarity.Uncommon;

	static bool RareOnly(RelicDef r) => r.Rarity == Rarity.Rare;

	static bool LegendaryOnly(RelicDef r) => r.Rarity == Rarity.Legendary;

	IEnumerable<RelicDef> RelicPool(Func<RelicDef, bool> tier, string zone = "") => content.Relics.Values
		.Where(r => !relics.Contains(r) && tier(r) && (zone == "" || r.Zones.Contains(zone)) && IsOpen(r.Zones))
		.Where(r => HasSource(Needs(r)) && r.Effects.Any(CanTrigger));

	IEnumerable<Offer> RelicOffers(Func<RelicDef, bool> tier, string zone = "") => RelicPool(tier, zone)
		.Select(r => new Offer(null, r, Price: content.Shop.PriceOf(spell: false, r.Rarity)));

	/// <summary>
	/// Whether this door is a boss whose loot will surely show a legendary: none shown yet in the run, and it is the
	/// run's <see cref="RarityRules.LegendaryBy"/>th boss or later.
	/// </summary>
	public bool LegendaryPromised(TableauDef door) => door.Boss && LegendaryDue(bossLoots + 1) && RelicPool(LegendaryOnly).Any();

	bool LegendaryDue(int boss) => LegendariesShown == 0 && content.Shop.Rarity.LegendaryBy > 0 && boss >= content.Shop.Rarity.LegendaryBy;

	/// <summary>The free loot after a win, of the kind the door promised.</summary>
	List<Offer> MakeOffers()
	{
		var size = content.Shop.LootSize;
		switch (RewardKind)
		{
			case Reward.Upgrade:
				return UpgradeOffers();
			case Reward.Spell:
				var spells = ZoneOffers(SpellPool(), size);
				if (Stage > 0 && !Endless && Step == 0)
					OfferAlternative(spells);
				return spells.Select(Free).ToList();
			case Reward.Relic:
				return ZoneOffers(RelicOffers(Plain), size).Select(Free).ToList();
			case Reward.Rare:
				return RareLoot(size).Select(Free).ToList();
			default:
				return [];
		}
	}

	static Offer Free(Offer o) => o with { Price = 0 };

	/// <summary>
	/// The hard door's and the boss's loot: a rare relic, the rest below rare; at a boss, sometimes a legendary first
	/// (one time in <see cref="RarityRules.LegendaryOdds"/>, or surely when due).
	/// </summary>
	List<Offer> RareLoot(int size)
	{
		var picks = new List<Offer>();
		if (tableau.Boss)
		{
			bossLoots++;
			var rules = content.Shop.Rarity;
			var due = LegendaryDue(bossLoots);
			if (size > 0 && RelicPool(LegendaryOnly).Any() && (random.NextBelow(rules.LegendaryOdds) == 0 || due))
			{
				picks.Add(LegendaryOffer());
				LegendariesShown++;
			}
		}
		if (picks.Count < size)
			picks.AddRange(ZoneOffers(RelicOffers(RareOnly), 1));
		picks.AddRange(ZoneOffers(RelicOffers(Plain), size - picks.Count, picks));
		return picks;
	}

	/// <summary>
	/// Fresh cards follow the visit's kind. A reservation occupies one place even across phases.
	/// </summary>
	List<Offer?> ShopCards()
	{
		var count = FreshSlots;
		var picks = new List<Offer>();
		switch (Phase)
		{
			case Phase.Spells:
				picks.AddRange(ZoneOffers(ForSale(SpellPool()), count));
				break;
			case Phase.Relics:
				if (count > 0 && random.NextBelow(content.Shop.Rarity.RareOdds) == 0)
					picks.AddRange(ZoneOffers(ForSale(RelicOffers(RareOnly)).Where(o => LastSeen(o) == 0), 1));
				picks.AddRange(ZoneOffers(ForSale(RelicOffers(Plain)), count - picks.Count, picks));
				break;
			default:
				picks.AddRange(UpgradeOffers().Take(count).Select(o => o with { Price = content.Shop.UpgradePrice }));
				break;
		}
		if (Reserved is { } held)
		{
			var slot = cards.IndexOf(held);
			picks.Insert(slot < 0 ? picks.Count : Math.Min(slot, picks.Count), held);
		}
		return picks.Cast<Offer?>().ToList();
	}

	/// <summary>Whether the shop can sell this pack in the current phase: of its kind (an archetype's pack takes the phase's), never at the forge, and of an open zone.</summary>
	bool PackFits(PackDef pack) => Phase switch
	{
		Phase.Spells => pack.Kind != PackKind.Relic && (pack.Zone == "" || IsOpen([pack.Zone])),
		Phase.Relics => pack.Kind != PackKind.Spell && (pack.Zone == "" || IsOpen([pack.Zone])),
		_ => false,
	};

	/// <summary>
	/// Fresh offers first. One for the build, one outside it, the rest free (docs/design/pool.md §11).
	/// Keep the first pick for the build. Else favour IDs from the oldest visit, then missing moves.
	/// </summary>
	List<Offer> ZoneOffers(IEnumerable<Offer> candidates, int count, IReadOnlyList<Offer>? taken = null)
	{
		var pool = candidates.DistinctBy(o => o.Id).OrderBy(o => o.Id, StringComparer.Ordinal)
			.Where(o => taken is null || taken.All(t => t.Id != o.Id)).ToList();
		var held = HeldZones();
		// The starting kit spans zones: it only counts once a reward has been taken.
		if (bar.Count == Hero.Bar.Count && relics.Count == 0)
			held.Clear();
		var preferred = pool.Count > 0 && NeedsReplace(pool[0]) ? LeadingZones() : held;
		if (!pool.Any(o => o.Zones.Any(preferred.Contains)))
			preferred = held;

		var picks = new List<Offer>();
		void Pick(Func<Offer, bool> wanted)
		{
			if (pool.Count == 0)
				return;
			var oldest = pool.Min(LastSeen);
			var fresh = pool.Where(o => LastSeen(o) == oldest).ToList();
			if (picks.Count > 0)
				fresh = NewActions(LeastRecent(fresh), picks);
			var choices = fresh.Where(wanted).ToList();
			var pick = Weighted(LeastRecent(choices.Count > 0 ? choices : fresh));
			picks.Add(pick);
			pool.Remove(pick);
		}
		for (var i = 0; i < count; i++)
		{
			if (i == 0)
				Pick(o => preferred.Count == 0 || o.Zones.Any(preferred.Contains));
			else if (i == 1)
				Pick(o => !o.Zones.Any(held.Contains) && o.Zones.All(z => picks.All(p => !p.Zones.Contains(z))));
			else
				Pick(_ => true);
		}
		return picks;
	}

	/// <summary>One of the choices, each as likely as its tier's weight (<see cref="RarityRules.Weight"/>).</summary>
	Offer Weighted(IReadOnlyList<Offer> choices)
	{
		var rules = content.Shop.Rarity;
		var roll = random.NextBelow(choices.Sum(o => rules.Weight(o.Rarity)));
		foreach (var offer in choices)
		{
			roll -= rules.Weight(offer.Rarity);
			if (roll < 0)
				return offer;
		}
		return choices[^1];
	}

	List<SpellUpgrade> UpgradePool()
	{
		var rules = content.Shop.Upgrades;
		var pool = new List<SpellUpgrade>();
		for (var slot = 0; slot < bar.Count; slot++)
		{
			var s = bar[slot];
			if (s.Base > 0)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Base, Math.Max(rules.BaseMin, s.Base * rules.BasePercent / 100)));
			if (s.Cost > 1)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Cost, 1));
			if (!s.Unlimited && s.Uses < rules.MaxUses)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Uses, 1));
			if (s.RangeBoostable && s.RangeMax < rules.MaxRange)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Range, 1));
			if (s.Effect is SpellEffect.Push or SpellEffect.Pull)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Amount, 1));
		}
		return pool;
	}

	/// <summary>Upgrades of the spells held, on different spells while there are enough (<see cref="UpgradeRules"/>).</summary>
	List<Offer> UpgradeOffers()
	{
		var rules = content.Shop.Upgrades;
		var pool = UpgradePool();
		int Seen(SpellUpgrade u) => seen.GetValueOrDefault((bar[u.Slot].Id, u.Kind));
		var picks = new List<SpellUpgrade>();
		while (picks.Count < rules.Offers && pool.Count > 0)
		{
			var oldest = pool.Min(Seen);
			var fresh = pool.Where(u => Seen(u) == oldest).ToList();
			var different = fresh.Where(u => picks.All(p => p.Slot != u.Slot)).ToList();
			var from = different.Count > 0 ? different : fresh;
			var pick = from[random.NextBelow(from.Count)];
			picks.Add(pick);
			pool.Remove(pick);
		}
		return picks.Select(u => new Offer(bar[u.Slot], null, u)).ToList();
	}
}
