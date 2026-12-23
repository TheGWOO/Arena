using Arena.Core.Content;

namespace Arena.Core.Fights;

/// <summary>
/// What the hero brings into a fight: the class, the bar, the relics and the HP carried over. The relics' stat
/// trades are folded into <see cref="MaxHp"/>, <see cref="ActionPoints"/> and <see cref="MovementPoints"/>.
/// </summary>
/// <param name="MaxHpLost">Max HP given up to pacts, on top of the relics' trades.</param>
/// <param name="Stacks">How many times each growing relic (by id) has grown so far in the run.</param>
public sealed record Loadout(HeroDef Hero, IReadOnlyList<SpellDef> Bar, IReadOnlyList<RelicDef> Relics, int Hp, int MaxHpLost = 0,
	IReadOnlyDictionary<string, int>? Stacks = null)
{
	/// <summary>The first hero's start: its bar, no relic, full HP.</summary>
	public static Loadout Fresh(GameContent content)
	{
		var hero = content.Heroes[0];
		var bar = hero.Bar.Select(id => content.Spells[id]).ToList();
		return new Loadout(hero, bar, [], hero.Hp);
	}

	/// <summary>Every modifier held, grown by <see cref="Stacks"/>: the relics', then the hero's trait.</summary>
	public IEnumerable<RelicEffect> Effects => EffectsWith(Stacks);

	/// <summary>Every modifier held, each growing effect at its amount after these stacks.</summary>
	public IEnumerable<RelicEffect> EffectsWith(IReadOnlyDictionary<string, int>? stacks) =>
		SourcedEffects(stacks).Select(pair => pair.Effect);

	internal IEnumerable<(string Id, RelicEffect Effect)> SourcedEffects(IReadOnlyDictionary<string, int>? stacks) =>
		Held.SelectMany(r => r.Effects.Select(e => (r.Id, e.Grow is null ? e : e with { Amount = e.Grown(StacksOf(r, stacks)) })));

	/// <summary>The relics held, then the hero's trait (a relic built in).</summary>
	public IEnumerable<RelicDef> Held => Hero.Trait is { } trait ? Relics.Append(trait) : Relics;

	/// <summary>How many times this relic has grown.</summary>
	public int StacksOf(RelicDef relic) => StacksOf(relic, Stacks);

	static int StacksOf(RelicDef relic, IReadOnlyDictionary<string, int>? stacks) => stacks?.GetValueOrDefault(relic.Id) ?? 0;

	// Stats never grow. Reading a gauge need not materialise the combat effects or their stacks.
	int StatBonus(Stat stat)
	{
		var bonus = 0;
		foreach (var relic in Held)
			foreach (var effect in relic.Effects)
				if (effect.Kind == EffectKind.Stat && effect.Stat == stat)
					bonus = checked(bonus + effect.Amount);
		return bonus;
	}

	public bool CanUseSignature(Rules rules) => Hero.CanUseSignature(Bar, rules, RangeBonus, ImpactMarker is not null);

	public int MaxHp => Math.Max(1, Hero.Hp + StatBonus(Stat.MaxHp) - MaxHpLost);
	public int ActionPoints => Math.Max(1, Hero.ActionPoints + StatBonus(Stat.ActionPoints));
	public int MovementPoints => Math.Max(0, Hero.MovementPoints + StatBonus(Stat.MovementPoints));
	public int PushBonus => StatBonus(Stat.Push);
	public int RangeBonus => StatBonus(Stat.Range);

	/// <summary>Can this kit produce a mark from a collision without needing a marked target first?</summary>
	public RelicDef? ImpactMarker
	{
		get
		{
			var marker = Relics.FirstOrDefault(r => r.Effects.Any(e => e.Kind == EffectKind.ImpactMark));
			if (marker is null)
				return null;
			// Like a pull through a barrel, a blast push can still depend on the room.
			return Bar.Any(s => s.Effect is SpellEffect.Push or SpellEffect.Pull)
				|| Effects.Any(e => e.Kind == EffectKind.RangedPush) && Bar.Any(s => s.TakesRecoil && s.Aim != Aim.Prey)
				|| Effects.Any(e => e.Kind == EffectKind.BlastPush) ? marker : null;
		}
	}
}
