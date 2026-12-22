using Arena.Core.Content;

namespace Arena.Core.Fights;

// Keep the evidence on the same event as its result. Another victim may already have changed the build.
public sealed partial class Fight
{
	readonly record struct HitValues(long Base, long Mult, IReadOnlyList<Contribution> Contributions);

	HitValues CalculateHit(Action action, long @base, List<string> tags, int distance = 0, bool prey = false)
	{
		var mult = action.Mult;
		List<Contribution>? steps = null;
		// Slots never put a multiplier before an addition. Most trial hits have no bonus to record.
		foreach (var kind in HitOrder)
		{
			foreach (var (id, effect) in Held)
			{
				if (effect.Kind != kind || !effect.Tags.All(tags.Contains))
					continue;
				var times = kind == EffectKind.Times;
				var amount = times ? effect.Amount : (long)effect.Amount * PerValue(effect.Per, distance);
				if (amount == (times ? 1 : 0))
					continue;
				var charges = effect.Grow is null ? 0 : (stacks ?? Loadout.Stacks)?.GetValueOrDefault(id) ?? 0;
				var bonus = kind == EffectKind.Base ? HitBonus.Base : times ? HitBonus.Times : HitBonus.Mult;
				if (kind == EffectKind.Base)
					@base += amount;
				else
					mult = times ? mult * amount : mult + amount;
				(steps ??= []).Add(new Contribution(id, bonus, amount, kind == EffectKind.Base ? @base : mult, charges));
			}
		}
		if (prey && Rules.PreyMult != 0)
		{
			mult += Rules.PreyMult;
			(steps ??= []).Add(new Contribution(null, HitBonus.Prey, Rules.PreyMult, mult, 0));
		}
		return new HitValues(@base, mult, steps is null ? [] : steps);
	}

	static ReadOnlySpan<EffectKind> HitOrder => [EffectKind.Base, EffectKind.Mult, EffectKind.Times];

	(string Id, RelicEffect Effect)? Source(EffectKind kind)
	{
		foreach (var item in Held)
			if (item.Effect.Kind == kind)
				return item;
		return null;
	}

	int Sum(EffectKind kind)
	{
		var amount = 0;
		foreach (var (_, effect) in Held)
			if (effect.Kind == kind)
				amount = checked(amount + effect.Amount);
		return amount;
	}

	// If a single source already covers the cap (Éternité), an extra half carry stays quiet.
	IReadOnlyList<string> CarrySources(EffectKind kind, int limit)
	{
		var ids = new List<string>();
		foreach (var (id, effect) in Held.Where(pair => pair.Effect.Kind == kind).OrderByDescending(pair => pair.Effect.Amount))
		{
			ids.Add(id);
			limit -= effect.Amount;
			if (limit <= 0)
				break;
		}
		return ids;
	}

	// An echo has its own distance. All other pushes and pulls can also benefit from Élan.
	(int Distance, IReadOnlyList<string> Sources) Push(int distance, EffectKind? by, string? echo)
	{
		if (echo is not null)
			return (distance, [echo]);
		List<string>? ids = null;
		foreach (var (id, effect) in Held)
		{
			if (effect.Amount == 0)
				continue;
			if (effect is { Kind: EffectKind.Stat, Stat: Stat.Push })
				distance += effect.Amount;
			else if (effect.Kind != by)
				continue;
			(ids ??= []).Add(id);
		}
		return (distance, ids is null ? [] : ids);
	}
}
