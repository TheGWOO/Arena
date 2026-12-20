using Arene.Core.Content;
using Arene.Core.Rounds;

namespace Arene.Game;

/// <summary>The French words the prototype shows for spells, bonuses and intentions, built from the content's data.</summary>
public static class SpellText
{
	public static string Describe(SpellDef spell)
	{
		var parts = new List<string>
		{
			spell.Pattern switch
			{
				SpellPattern.Melee => "Contact",
				SpellPattern.Line => $"Ligne de {spell.Range}, traverse les cibles",
				SpellPattern.Charge => $"Ruée jusqu'à {spell.Range} cases, frappe devant",
				_ => $"Bond de {spell.Range} cases",
			},
		};
		if (spell.Base > 0)
			parts.Add($"{spell.Base} dégâts");
		foreach (var effect in spell.Effects)
		{
			parts.Add(effect.Kind switch
			{
				EffectKind.Push => $"pousse de {effect.Distance}",
				_ => "la cible te tourne le dos",
			});
		}
		return string.Join(" · ", parts);
	}

	public static string Bonus(MultBonus b) => b.Bonus switch
	{
		Arene.Core.Rounds.Bonus.Behind => $"de dos +{b.Amount}",
		Arene.Core.Rounds.Bonus.Aligned => $"alignés +{b.Amount}",
		_ => $"enchaînement +{b.Amount}",
	};

	public static string Formula(Hit hit) => $"{hit.Base} × {hit.Mult} = {hit.Score}";

	public static string Intention(Intention intention) => intention switch
	{
		Arene.Core.Rounds.Intention.Strike => "Frappe !",
		Arene.Core.Rounds.Intention.Step => "Avance",
		Arene.Core.Rounds.Intention.Turn => "Se tourne",
		_ => "",
	};
}
