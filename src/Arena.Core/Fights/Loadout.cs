using Arena.Core.Content;

namespace Arena.Core.Fights;

/// <summary>
/// What the hero brings into a fight: the class, the bar, the relics and the HP carried over. The relics' stat
/// trades are folded into <see cref="MaxHp"/>, <see cref="ActionPoints"/> and <see cref="MovementPoints"/>.
/// </summary>
public sealed record Loadout(HeroDef Hero, IReadOnlyList<SpellDef> Bar, IReadOnlyList<RelicDef> Relics, int Hp)
{
	public static Loadout Fresh(GameContent content, HeroDef? hero = null)
	{
		hero ??= content.Heroes[0];
		var bar = hero.Bar.Select(id => content.Spells[id]).ToList();
		return new Loadout(hero, bar, [], hero.Hp);
	}

	public IEnumerable<RelicEffect> Effects => Relics.SelectMany(r => r.Effects);

	int StatBonus(Stat stat) => Effects.Where(e => e.Kind == EffectKind.Stat && e.Stat == stat).Sum(e => e.Amount);

	public int MaxHp => Math.Max(1, Hero.Hp + StatBonus(Stat.MaxHp));
	public int ActionPoints => Math.Max(1, Hero.ActionPoints + StatBonus(Stat.ActionPoints));
	public int MovementPoints => Math.Max(0, Hero.MovementPoints + StatBonus(Stat.MovementPoints));
	public int PushBonus => StatBonus(Stat.Push);
}
