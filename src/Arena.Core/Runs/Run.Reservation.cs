using Arena.Core.Content;

namespace Arena.Core.Runs;

/// <summary>What must already be on the bar for a new offer to work.</summary>
public enum Requirement { None, Prey, Bomb }

public sealed partial class Run
{
	/// <summary>The protected counter card, at its original price. It can cross one shop boundary.</summary>
	public Offer? Reserved { get; private set; }

	// Remember its identity through the whole return visit, even after release and another draw.
	Offer? returned;

	public int FreshSlots => ShopRules.Cards - (Reserved is null ? 0 : 1);

	/// <summary>At the shop or doors, the minimum paid by the next win without the clean bonus.</summary>
	public int NextGold => NextDoors is { Count: > 0 } doors ? doors.Min(ShopRules.GoldFor) : ShopRules.GoldPerFight;

	/// <summary>Gold still missing after a specific door, or on the least profitable route.</summary>
	public int ShortfallAfterWin(Offer offer, TableauDef? door = null) =>
		Math.Max(0, offer.Price - Gold - (door is null ? NextGold : ShopRules.GoldFor(door)));

	/// <summary>Reaching the next shop will require continuing after victory.</summary>
	public bool FinalShopAhead => (Status == RunStatus.Doors ? FightIndex : FightIndex + 1) == FightCount - 1;

	static bool SameItem(Offer? a, Offer b) =>
		a is not null && b.Upgrade is null && a.IsSpell == b.IsSpell && a.Id == b.Id;

	/// <summary>Also true of the same item offered free before this shop opens.</summary>
	public bool IsReserved(Offer offer) => SameItem(Reserved, offer);

	public bool IsLastChance(Offer offer) => SameItem(returned, offer);

	public bool CanToggleReservation(int index) =>
		Status == RunStatus.Shop && index >= 0 && index < cards.Count && cards[index] is { Upgrade: null } card
		&& (IsReserved(card) || !IsLastChance(card));

	public void ToggleReservation(int index)
	{
		if (!CanToggleReservation(index))
			throw new InvalidOperationException("No reservation available for this card.");
		var card = cards[index]!;
		Reserved = IsReserved(card) ? null : card;
	}

	/// <summary>Forge offers targeting the spell that would leave the bar, by counter index.</summary>
	public IReadOnlyList<int> VacatedCards(Offer offer, int replace) =>
		offer.IsSpell && NeedsReplace(offer) && replace >= 0 && replace < bar.Count
			? Enumerable.Range(0, cards.Count).Where(i => cards[i]?.Upgrade?.Slot == replace).ToList()
			: [];

	static Requirement Source(SpellDef spell) => spell switch
	{
		{ Status: SpellStatus.Prey } => Requirement.Prey,
		{ Effect: SpellEffect.PlaceBomb } => Requirement.Bomb,
		_ => Requirement.None,
	};

	static Requirement Needs(SpellDef spell) => spell switch
	{
		{ Aim: Aim.Prey } => Requirement.Prey,
		{ Effect: SpellEffect.Detonate } => Requirement.Bomb,
		_ => Requirement.None,
	};

	static Requirement Needs(RelicDef relic) => relic.Effects.Any(e =>
		e.Tags.HasFlag(HitTag.Prey) || e.Kind is EffectKind.PreyPasses or EffectKind.PreyExposed or EffectKind.PreyBlast
		|| e is { Kind: EffectKind.On, Event: TriggerEvent.KilledPrey }
		|| e.Grow is { On: GrowOn.Event, Event: TriggerEvent.KilledPrey }) ? Requirement.Prey : Requirement.None;

	bool HasSource(Requirement need) => need == Requirement.None || bar.Any(s => Source(s) == need)
		|| need == Requirement.Prey && HasEffect(EffectKind.ImpactMark) && Loadout.ImpactMarker is not null;

	/// <summary>Check again on inspection. A visible card survives losing its source.</summary>
	public Requirement MissingRequirement(Offer offer, int replace = -1)
	{
		var need = offer.Spell is { } spell ? Needs(spell) : Needs(offer.Relic!);
		return need != Requirement.None && (!HasSource(need) || LostSource(offer, replace) == need) ? need : Requirement.None;
	}

	/// <summary>Which last source the proposed spell swap would remove, even if the new spell doesn't need it.</summary>
	public Requirement LostSource(Offer offer, int replace)
	{
		if (!offer.IsSpell || !NeedsReplace(offer) || replace < 0 || replace >= bar.Count)
			return Requirement.None;
		var source = Source(bar[replace]);
		if (source != Requirement.Bomb && HasEffect(EffectKind.ImpactMark))
		{
			var after = LoadoutWith(offer, replace);
			return HasSource(Requirement.Prey) && after.ImpactMarker is null && after.Bar.All(s => Source(s) != Requirement.Prey)
				? Requirement.Prey : Requirement.None;
		}
		return source != Requirement.None && Source(offer.Spell!) != source && bar.Count(s => Source(s) == source) == 1
			? source : Requirement.None;
	}
}
