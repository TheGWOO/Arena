using Arena.Core.Content;

namespace Arena.Game.View;

/// <summary>One reading for offers, the bar and Tab. Only the fight's bar already includes the range bonus.</summary>
static class CardText
{
	public static SpellDef Effective(SpellDef spell, int range, int push) => spell with
	{
		RangeMax = spell.RangeMax + (spell.RangeBoostable ? range : 0),
		Amount = spell.Amount + (spell.Effect is SpellEffect.Push or SpellEffect.Pull ? push : 0),
	};

	public static string Range(SpellDef s) => s.RangeMin == s.RangeMax ? $"{s.RangeMax}" : $"{s.RangeMin}-{s.RangeMax}";

	public static string Reach(SpellDef s)
	{
		var parts = new List<string> { s.OnSelf ? "Portée 0 (sur toi)" : $"Portée {Range(s)}" };
		if (s.Pattern == Pattern.Line)
			parts.Add("en ligne");
		if (s.Pattern == Pattern.Diagonal)
			parts.Add("en diagonale");
		if (s.RangeMax > 1)
			parts.Add(s.LineOfSight ? "en vue" : "sans ligne de vue");
		if (s.Area is Area.Cross or Area.Circle)
			parts.Add(s.Area == Area.Cross ? "en croix" : "en cercle");
		return string.Join(" · ", parts);
	}

	public static string Uses(SpellDef s) => s.Unlimited ? "À volonté" : s.Uses == 1 ? "1 lancer/tour" : $"{s.Uses} lancers/tour";

	/// <summary>Quantities that change on an upgrade or with the build cannot come from the original flavour text.</summary>
	public static string Effect(SpellDef s, Rules rules)
	{
		var cells = s.Amount == 1 ? "1 case" : $"{s.Amount} cases";
		var action = s.Effect switch
		{
			SpellEffect.Pull when s.Status == SpellStatus.Prey => $"Attire de {cells} max. Marque la {{proie}}.",
			SpellEffect.Pull => $"Attire la cible de {cells} max.",
			SpellEffect.Push when s.Turns => $"Repousse de {cells}. La cible te tourne le dos.",
			SpellEffect.None when s.Turns => "La cible te tourne le dos.",
			SpellEffect.Push when s.IsArea => $"Repousse de {cells} depuis le centre.",
			SpellEffect.Push => $"Repousse de {cells}.",
			SpellEffect.Bleed => $"Paie {s.Amount} PV pour gagner {rules.BleedAp} PA.",
			SpellEffect.Rage => $"Paie {s.Amount} PV pour gagner +{s.Mult} {{mult|Mult du tour}}.",
			SpellEffect.Drain => $"Rend {s.Amount} PV par ennemi touché.",
			SpellEffect.Swap => "Échange ta place avec une unité. Elle te tourne le dos.",
			SpellEffect.Teleport => "Téléporte-toi sur une case libre.",
			_ => s.Text,
		};
		return s.Base > 0 ? $"{{teal:{s.Base} Base}} · {action}" : action;
	}

	public static string Relic(RelicDef relic) => relic.Effects switch
	{
		[{ Kind: EffectKind.ApCarry, Grow: null } e] =>
			$"Garde jusqu’à {e.Amount} PA pour le tour suivant.",
		[{ Kind: EffectKind.On, Event: TriggerEvent.Cast, Do: TriggerAction.AddMult, Grow: null } e] =>
			$"Chaque lancer donne +{e.Amount} {{mult|Mult du tour}} avant les dégâts.",
		[{ Kind: EffectKind.Times, Tags: ["collision"], Grow: null, Per: Per.None } e] =>
			$"Mult ×{e.Amount} sur les {{collision|collisions}} seulement.",
		_ => relic.Text,
	};
}
