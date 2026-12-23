using Arena.Core.Content;
using Arena.Core.Random;

namespace Arena.Core.Runs;

public sealed partial class Run
{
	/// <summary>The hard shop's service. The counter, sealed pack and reservation use their own places.</summary>
	public Offer? Engraving { get; private set; }

	public bool CanEngrave => Status == RunStatus.Shop && Engraving is { } offer && Gold >= offer.Price;

	/// <summary>The exact service ahead with today's bar. Reading a door never consumes a stock draw.</summary>
	public Offer? EngravingFor(TableauDef door) =>
		DrawEngraving(door, Status == RunStatus.Doors ? FightIndex : FightIndex + 1);

	Offer? DrawEngraving(TableauDef door, int index)
	{
		if (door.Boss || door.Reward != Reward.Rare || ShopRules.Engraving is not { } rules
			|| route.Place(index).Stage + 1 < rules.FromStage)
			return null;

		var choices = new List<Offer>();
		for (var slot = 0; slot < bar.Count; slot++)
		{
			var spell = bar[slot];
			if (spell.IsArea || spell.Aim != Aim.Unit || spell.Delay)
				continue;
			// A sweep would suppress a signature. Only widen native shoves.
			var change = spell switch
			{
				{ Effect: SpellEffect.Push, Base: > 0, Status: SpellStatus.None } =>
					new SpellUpgrade(slot, UpgradeKind.Cross, 0),
				{ Effect: SpellEffect.None, Base: > 0, IsMelee: true, Turns: false, Status: SpellStatus.None } =>
					new SpellUpgrade(slot, UpgradeKind.Mark, 0),
				{ Effect: SpellEffect.Pull, Turns: false } =>
					new SpellUpgrade(slot, UpgradeKind.Turn, 0),
				{ Effect: SpellEffect.None, Base: 0, Turns: true } or
				{ Effect: SpellEffect.None, Base: 0, Status: SpellStatus.Prey } =>
					new SpellUpgrade(slot, UpgradeKind.Push, rules.Push),
				_ => null,
			};
			if (change is null || Hero.Supports(spell) && !Hero.Supports(Upgraded(spell, change)))
				continue;
			choices.Add(new Offer(spell, null, change, rules.Price));
		}
		if (choices.Count == 0)
			return null;
		var draw = new Pcg32(Seed, stream: 1000UL + (ulong)index);
		return choices[draw.NextBelow(choices.Count)];
	}

	/// <summary>A returning locked spell can replace the one this service targets.</summary>
	public bool VacatesEngraving(Offer offer, int replace) =>
		offer.IsSpell && NeedsReplace(offer) && Engraving?.Upgrade?.Slot == replace;

	public void Engrave()
	{
		if (!CanEngrave)
			throw new InvalidOperationException("No engraving, or too dear.");
		var offer = Engraving!;
		Take(offer, -1);
		Gold -= offer.Price;
		Engraving = null;
	}
}
