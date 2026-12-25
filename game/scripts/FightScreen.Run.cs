using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Arena.Game.Lab;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

public sealed partial class FightScreen
{
	// ---- The run and its fights ----

	/// <summary>The hero the runs start with (the shell's last choice); null: the first hero.</summary>
	internal HeroDef? ChosenHero { get; set; }

	/// <summary>The archetypes open to this player (docs/design/pool.md §9.2); null: all.</summary>
	internal IReadOnlySet<string>? Open { get; set; }

	/// <summary>The bosses this run has beaten, the endless climb's included: what it adds to the save.</summary>
	internal int BossesBeaten => run.BossesBeaten;

	void NewRun(int at, int door = 0)
	{
		run = Run.Start(content, seed, at, ChosenHero, Open, door);
		if (run.HasDepot)
			run.DepotKnown = DepotKnown;
		stageCued = -1;
		foreach (var id in kit)
		{
			if (!run.Grant(id))
				GD.PrintErr($"--kit: no spell or relic '{id}' to give");
		}
		GD.Print($"run: seed {seed}");
		seed = seed * 6364136223846793005 + 1442695040888963407;
		ShowFight();
	}

	/// <summary>The stage whose opening the sound last played.</summary>
	int stageCued = -1;

	Discoveries onEntry;
	internal Discoveries RoomDiscoveries => Discoveries.Read(run, Draft).Since(onEntry);

	/// <summary>Builds the views of the run's current fight, from its first turn.</summary>
	void ShowFight()
	{
		onEntry = Discoveries.Read(run, Draft);
		if (run.Step == 0 && run.Stage != stageCued)
		{
			stageCued = run.Stage;
			audio.Cue("stage", run.Stage + 1);
		}
		RewardOpen = false;
		victory = false;
		breathAt = -1;
		rippleAt = double.NegativeInfinity;
		GoldInFlight = 0;
		units.Clear();
		foreach (var u in Fight.Units)
			units[u.Id] = ViewOf(u);
		hero = new UnitView(HeroId, Art.HeroSprite(Fight.Loadout.Hero.Id), hero: true) { Name = Fight.Loadout.Hero.Name, Max = Fight.MaxHp };
		Meter = new MeterState();
		MeterOn = 0;
		Pending = null;
		Replacement = null;
		ConfirmSkip = false;
		recordBefore = run.BestTurn;
		CancelInput();
		drawn.Clear();
		vacated.Clear();
		holdThreat = false;
		Busy = false;
		skipping = false;
		RunOpen = false;
		heatTarget = 0;
		IncomingDamage = 0;
		dangerFight = null;
		Fx.Clear();
		hud.Setup(Bar, run.Relics);
		var order = units.Values.Where(v => v.Inert).Concat(units.Values.Where(v => !v.Inert)).Append(hero);
		Flow.Drop(figurines.DropStandIns(order), heroLast: true);
		overlay.Invalidate();
		SyncViews();
		Refresh();
	}

	static UnitView ViewOf(Unit u) => new(u.Id, Art.SpriteOf(u.Def.Id), hero: false)
	{
		Inert = u.IsObject,
		HasGuard = u.Def.Has(Quirk.FrontGuard),
		Order = u.Order,
		Name = u.Def.Name,
		Max = u.MaxHp,
		Hpd = u.Hp,
	};

	internal IEnumerable<UnitView> AllViews() => units.Values.Append(hero);

	/// <summary>The turn's order: the hero, then the enemies in their order, each with its damage and whether it would hit you now.</summary>
	internal List<(UnitView View, int Damage, bool Threat)> QueueViews() =>
		units.Values.Where(v => v.Order > 0).OrderBy(v => v.Order)
			.Select(v => (v, Fight.UnitById(v.Id) is { } u ? Fight.DamageOf(u) : 0, Strikers.Contains(v.Id)))
			.Prepend((hero, 0, false)).ToList();

	/// <summary>Puts every figurine, rock and rune where the core says it is, once a playback is over.</summary>
	void SyncViews()
	{
		foreach (var u in Fight.Units.Where(u => !units.ContainsKey(u.Id)))
			units[u.Id] = ViewOf(u);
		SyncTerrain();
		hero.Put(Fight.Hero);
		hero.Dis = 0;
		(hero.Ox, hero.Oy, hero.Lift) = (0, 0, 0);
		foreach (var (id, v) in units)
		{
			if (Fight.UnitById(id) is not { } u)
			{
				if (!v.Dead)
					(v.Dead, v.Dis) = (true, 1.25f);
				continue;
			}
			v.Put(u.Cell);
			(v.Ox, v.Oy, v.Lift) = (0, 0, 0);
			v.Face = u.Facing;
			v.GuardReady = u.GuardReady;
			v.Hpd = u.Hp;
		}
		HeroHpShown = Fight.Hp;
	}

	void Continue()
	{
		if (Busy || RewardOpen || DoorsOpen || victory || run.Status != RunStatus.Reward && run.Status != RunStatus.Shop && Clock.Real - overAt < 700)
			return;
		switch (run.Status)
		{
			case RunStatus.Reward or RunStatus.Shop:
				RewardOpen = true;
				rewardAt = Clock.Real;
				Refresh();
				break;
			case RunStatus.Won or RunStatus.Lost when Ended is { } ended:
				ended(new RunOutcome(run.Victory, run.Status == RunStatus.Won ? run.FightCount : run.FightIndex,
					run.FightCount, run.BestTurn, run.Gold, run.Seed)
				{
					Discoveries = Discoveries.Read(run, Draft, result: true),
				});
				break;
			case RunStatus.Won or RunStatus.Lost:
				Flow.Cut(() => NewRun(0));
				break;
		}
	}

	/// <summary>The final boss is beaten and the hero alive: the run can go on into the endless climb.</summary>
	internal bool CanClimbOn => run.Status == RunStatus.Won;

	/// <summary>The endless climb's stage the run reached, from 1; 0 before it.</summary>
	internal int EndlessStage => run.Endless ? run.Stage - run.StageCount + 1 : 0;

	/// <summary>Goes on after the final boss: its reward, then the shop and the endless climb.</summary>
	internal void ClimbOn()
	{
		if (!CanClimbOn)
			return;
		Act(new(Verb.Continue));
		audio.Cue("endless");
		Continue();
	}

	/// <summary>
	/// Takes card <paramref name="index"/> of what is on screen: a free offer (after a fight or from a pack), or in the
	/// shop a card, pack, pact or engraving. An offer for a full bar first asks what it replaces.
	/// </summary>
	public void Choose(int index)
	{
		if (!RewardOpen || Pending is not null)
			return;
		ConfirmSkip = false;
		if (run.Status == RunStatus.Shop)
		{
			ShopPick(index);
			return;
		}
		if (index < 0 || index >= run.Offers.Count)
			return;
		if (run.NeedsReplace(run.Offers[index]))
		{
			Pending = (false, index);
			overlay.Invalidate();
			audio.Play("pick");
			return;
		}
		overlay.Take(index, Destination(run.Offers[index]));
		Act(new(Verb.Choose, index));
		AfterReward();
	}

	internal int EngravingIndex => run.Cards.Count + (run.Pack is null ? 0 : 1);

	void ShopPick(int index)
	{
		if (index == EngravingIndex && run.Engraving is { } engraving)
		{
			if (!run.CanEngrave)
			{
				audio.Play("nope");
				return;
			}
			overlay.Take(index, Destination(engraving));
			audio.Play("coin");
			Act(new(Verb.Engrave));
			AfterReward();
			return;
		}
		// With no pack (the forge), the pact takes the pack's key: the keys follow each other.
		if (run.Pack is null && index == run.Cards.Count)
			index = run.Cards.Count + 1;
		if (index == run.Cards.Count)
		{
			if (!run.CanOpenPack)
			{
				audio.Play("nope");
				return;
			}
			overlay.Take(index, null);
			audio.Play("coin");
			Act(new(Verb.OpenPack));
			AfterReward();
			return;
		}
		if (index == run.Cards.Count + 1)
		{
			if (!run.CanTakePact)
			{
				audio.Play("nope");
				return;
			}
			overlay.Take(run.Pack is null ? run.Cards.Count : index, null);
			audio.Play("pay");
			Act(new(Verb.Pact));
			AfterReward();
			return;
		}
		if (!run.CanBuy(index))
		{
			audio.Play("nope");
			return;
		}
		if (run.NeedsReplace(run.Cards[index]!))
		{
			Pending = (true, index);
			overlay.Invalidate();
			audio.Play("pick");
			return;
		}
		overlay.Take(index, Destination(run.Cards[index]!));
		audio.Play("coin");
		Act(new(Verb.Buy, index));
		AfterReward();
	}

	/// <summary>Only a second press on the same slot (or the named confirmation) gives it up.</summary>
	internal int? Replacement { get; private set; }

	internal Offer? PendingOffer => Pending switch
	{
		{ Shop: true } p => run.Cards[p.Index],
		{ } p => run.Offers[p.Index],
		null => null,
	};

	public void Replace(int slot)
	{
		if (Pending is not { } p || PendingOffer is not { } offer)
			return;
		if (slot < 0 || slot >= (offer.IsRelic ? run.Relics.Count : run.Bar.Count))
			return;
		if (Replacement != slot)
		{
			Replacement = slot;
			audio.Play("pick");
			return;
		}
		overlay.Accept(offer.IsRelic ? hud.RelicCentre(slot) : hud.SlotCentre(slot));
		Pending = null;
		Replacement = null;
		if (p.Shop)
		{
			audio.Play("coin");
			Act(new(Verb.Buy, p.Index, slot));
		}
		else
			Act(new(Verb.Choose, p.Index, slot));
		AfterReward();
	}

	/// <summary>Gives up the pending offer.</summary>
	public void CancelReplace()
	{
		Pending = null;
		Replacement = null;
		overlay.Invalidate();
	}

	/// <summary>The lock and Shift + number use the same path. Never fall through to a buy.</summary>
	internal void Reserve(int index)
	{
		if (!RewardOpen || RunOpen || Pending is not null || !run.CanToggleReservation(index))
		{
			audio.Play("nope");
			return;
		}
		Act(new(Verb.Reserve, index));
		audio.Cue(run.Reserved is null ? "back" : "click");
		overlay.UpdateReservation();
	}

	/// <summary>The destination can be changed until the player leaves the forge.</summary>
	internal void ToggleDepot()
	{
		if (!RewardOpen || RunOpen || Pending is not null || !run.CanChooseDepot)
			return;
		Act(new(Verb.Depot));
		audio.Cue("click");
		overlay.UpdateExit();
	}

	/// <summary>Pays gold for new cards in the shop.</summary>
	public void Reroll()
	{
		if (!RewardOpen || Pending is not null || !run.CanReroll)
		{
			audio.Play("nope");
			return;
		}
		Act(new(Verb.Reroll));
		audio.Play("coin");
		overlay.Invalidate(reroll: true);
	}

	/// <summary>A hurried continuation, a click on the old end-turn button or a paid pack requires confirmation.</summary>
	internal bool ConfirmSkip { get; private set; }

	// A key that landed during the deal is likely the player's attempt to hurry the victory.
	const int DealGuardMs = 450;
	double rewardAt;

	/// <summary>Skips the free offers or the pack, or leaves the shop.</summary>
	public void Skip(bool click = false)
	{
		if (!RewardOpen || Pending is not null)
			return;
		if (run.Status != RunStatus.Shop && !ConfirmSkip && (click || run.Status == RunStatus.Pack || Clock.Real - rewardAt < DealGuardMs))
		{
			ConfirmSkip = true;
			audio.Play("pick");
			return;
		}
		if (run.Status == RunStatus.Shop)
			Act(new(Verb.Leave));
		else
			Act(new(Verb.Skip));
		AfterReward();
	}

	/// <summary>The panel's last button: gives up the pending pick, else skips or leaves.</summary>
	public void SkipOrCancel()
	{
		if (Pending is not null)
			CancelReplace();
		else
			Skip(click: true);
	}

	/// <summary>Picks the next fight among the doors.</summary>
	public void ChooseDoor(int index)
	{
		if (!DoorsOpen || Flow.Covering || index < 0 || index >= run.Doors.Count)
			return;
		overlay.Take(index, null);
		audio.Cue("door");
		Flow.Cut(() =>
		{
			Act(new(Verb.Door, index));
			ShowFight();
		});
	}

	/// <summary>Where a taken offer goes on screen: its bar slot (new or upgraded), or its relic tile.</summary>
	Vector2? Destination(Offer offer)
	{
		if (offer.IsRelic)
			return hud.RelicCentre(run.Relics.Count);
		if (offer.Upgrade is { } up)
			return hud.SlotCentre(up.Slot);
		return offer.IsSpell ? hud.SlotCentre(run.Bar.Count) : null;
	}

	/// <summary>Makes the bar's slot a new spell would fill pulse (-1: none).</summary>
	internal void PulseSlot(int slot) => hud.PulseSlot(slot);

	/// <summary>After a pick: the bar shows it; the shop or the pack stays open, else the doors, else the next fight.</summary>
	void AfterReward()
	{
		ConfirmSkip = false;
		hud.Setup(run.Bar, run.Relics);
		overlay.Invalidate();
		if (run.Status is RunStatus.Reward or RunStatus.Shop or RunStatus.Pack)
			return;
		RewardOpen = false;
		if (DoorsOpen)
			Refresh();
		else
			Flow.Cut(ShowFight);
	}

	/// <summary>Pays gold to heal, in the shop.</summary>
	public void Rest()
	{
		if (!RewardOpen || Pending is not null || !run.CanRest)
		{
			audio.Play("nope");
			return;
		}
		Act(new(Verb.Rest));
		audio.Play("win");
		overlay.Invalidate();
	}

	/// <summary>
	/// The offer under the pointer between fights, and the slot or relic it would replace (-1: none): an offer card, or
	/// with a pick pending, the spell or relic it would replace.
	/// </summary>
	internal (Offer Offer, int Replace)? HoverOffer
	{
		get
		{
			if (!RewardOpen)
				return null;
			var tip = HoverUi ?? "";
			if (PendingOffer is { } pending)
			{
				if (Replacement is { } selected)
					return (pending, selected);
				var kind = pending.IsRelic ? "relic" : "spell";
				if (tip.StartsWith(kind) && int.TryParse(tip[5..], out var slot) && slot >= 0 && slot < (pending.IsRelic ? run.Relics.Count : run.Bar.Count))
					return (pending, slot);
				return null;
			}
			return tip.StartsWith("offer") && OfferAt(int.Parse(tip[5..])) is { } offer ? (offer, -1) : null;
		}
	}

	// ---- A fight won mid-run: the kit's victory, then the loot on its own ----

	/// <summary>The victory is playing: the loot opens at its end (a click hurries it).</summary>
	bool victory;

	/// <summary>When the board's breath started (real ms; negative: none), and the last foe's cell, its centre.</summary>
	double breathAt = -1;
	Vector2I lastKill;

	/// <summary>The gold won, still flying to the purse: the purse shows it once it lands.</summary>
	internal int GoldInFlight { get; private set; }

	/// <summary>The hero's stand-in node, for the kit's hop.</summary>
	internal Node2D HeroStandIn => figurines.StandIn(hero);

	/// <summary>Starts the victory's state: the board breathes from the last kill, the gold waits for its tokens.</summary>
	internal void BeginVictory()
	{
		victory = true;
		breathAt = Clock.Real;
		GoldInFlight = run.LastGold;
		if (Fight.Tableau.Boss)
			audio.Cue("heart", 0, HeartCueMs);
	}

	/// <summary>A boss's heart sounds after the victory's word has landed.</summary>
	const int HeartCueMs = 1300;

	internal void GoldLanded() => GoldInFlight = 0;

	internal void VictoryDone()
	{
		if (!victory)
			return;
		victory = false;
		GoldInFlight = 0;
		Continue();
	}

	/// <summary>How a tile is lifted (stage pixels) and lit at a victory's breath.</summary>
	internal (float Lift, float Light) TileBreath(int x, int y)
	{
		if (breathAt < 0)
			return (0, 1);
		var (lift, light) = Kit.Breath(Clock.Real - breathAt, new Vector2I(x, y), lastKill);
		return (MathF.Round(lift / Ui.PX), light);
	}

	Offer? OfferAt(int index)
	{
		if (run.Status == RunStatus.Shop)
			return index < run.Cards.Count ? run.Cards[index] : index == EngravingIndex ? run.Engraving : null;
		return index < run.Offers.Count ? run.Offers[index] : null;
	}
}
