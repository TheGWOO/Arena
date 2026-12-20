using Arena.Core.Content;
using Arena.Core.Rounds;

namespace Arena.Game;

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
		Arena.Core.Rounds.Bonus.Behind => $"de dos +{b.Amount}",
		Arena.Core.Rounds.Bonus.Aligned => $"alignés +{b.Amount}",
		_ => $"enchaînement +{b.Amount}",
	};

	public static string Formula(Hit hit) => $"{hit.Base} × {hit.Mult} = {hit.Score}";

	public static string Intention(Intention intention) => intention switch
	{
		Arena.Core.Rounds.Intention.Strike => "Frappe !",
		Arena.Core.Rounds.Intention.Step => "Avance",
		Arena.Core.Rounds.Intention.Turn => "Se tourne",
		_ => "",
	};
}
