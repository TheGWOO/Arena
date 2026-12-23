using Arena.Core.Content;

namespace Arena.Core.Runs;

public sealed partial class Run
{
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

	// A pact or another card can upgrade this slot while its offers are still on the shelf.
	// Keep the quoted price and amount. Drop capped upgrades without drawing anything new.
	void RefreshForge(int slot)
	{
		var available = UpgradePool();
		for (var index = 0; index < cards.Count; index++)
		{
			if (cards[index] is not { Upgrade: { } upgrade } card || upgrade.Slot != slot)
				continue;
			cards[index] = available.Any(u => u.Slot == slot && u.Kind == upgrade.Kind)
				? card with { Spell = bar[slot] } : null;
		}
	}

	List<SpellUpgrade> UpgradePool()
	{
		var rules = content.Shop.Upgrades;
		var pool = new List<SpellUpgrade>();
		for (var slot = 0; slot < bar.Count; slot++)
		{
			var s = bar[slot];
			var gain = Math.Max(rules.BaseMin, s.Base * rules.BasePercent / 100);
			if (s.Base > 0 && gain > 0)
				pool.Add(new SpellUpgrade(slot, UpgradeKind.Base, gain));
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
