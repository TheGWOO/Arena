using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Game.View;

/// <summary>One reading for offers, the bar and Tab. Only the fight's bar already includes the range bonus.</summary>
static class CardText
{
	public static SpellDef Effective(SpellDef spell, int range, int push) => spell with
	{
		RangeMax = spell.EffectiveRange(range),
		Amount = spell.Amount + (spell.Effect is SpellEffect.Push or SpellEffect.Pull ? push : 0),
	};

	public static string Range(SpellDef s) => s.RangeMin == s.RangeMax ? $"{s.RangeMax}" : $"{s.RangeMin}-{s.RangeMax}";

	public static string Reach(SpellDef s)
	{
		var target = s.Effect == SpellEffect.Detonate ? "Tes bombes"
			: !s.OnSelf ? $"Portée {Range(s)}" : s.IsArea ? "Autour de toi" : "Sur toi";
		var parts = new List<string> { target };
		if (s.Pattern == Pattern.Line)
			parts.Add("en ligne");
		if (s.Pattern == Pattern.Diagonal)
			parts.Add("en diagonale");
		if (s.RangeMax > 1)
			parts.Add(s.LineOfSight ? "en vue" : "sans ligne de vue");
		if (!s.OnSelf && s.Area is Area.Cross or Area.Circle)
			parts.Add(s.Area == Area.Cross ? "en croix" : "en cercle");
		return string.Join(" · ", parts);
	}

	public static string Uses(SpellDef s) => s.Unlimited ? "À volonté" : s.Uses == 1 ? "1 lancer/tour" : $"{s.Uses} lancers/tour";

	public static string Cells(int count) => count == 1 ? "1 case" : $"{count} cases";

	public static string Engraving(Offer offer) => $"{offer.Name} · {EngravingEffect(offer)} · {offer.Price} or";

	public static string EngravingEffect(Offer offer)
	{
		var spell = offer.Spell!;
		return EngravedAction(spell, Run.Upgraded(spell, offer.Upgrade!)) ?? throw new ArgumentException("Expected a spell engraving.");
	}

	public static string? EngravedAction(SpellDef was, SpellDef now) =>
		was.Area != now.Area ? "Frappe en croix"
		: was.Status != now.Status ? "Marque la proie"
		: was.Turns != now.Turns ? "Expose le dos"
		: was.Effect != now.Effect ? "Ajoute une poussée"
		: null;

	public static string Effect(SpellDef s, Rules rules)
	{
		var action = Action(s, rules);
		return s.Base > 0 ? $"{{teal:{s.Base} Base}} · {action}" : action;
	}

	/// <summary>A large plate already gives the numbers and the footprint. Explain the missing conditions.</summary>
	public static List<string> WideOffer(SpellDef s, Rules rules)
	{
		var detail = s.Effect switch
		{
			SpellEffect.Push when s.Turns => "Expose le {dos} après la poussée. {collision|Collision} si obstacle.",
			SpellEffect.Push when s.IsArea => "Repousse depuis le centre. {collision|Collision} si obstacle.",
			SpellEffect.Push => "Une poussée bloquée provoque une {collision}.",
			SpellEffect.Pull when s.IsArea => s.Amount > 1
				? "Les voisins peuvent dépasser le centre. {collision|Collision} si obstacle."
				: "Les voisins convergent sur la case libre. {collision|Collision} si obstacle.",
			SpellEffect.Pull when s.Status == SpellStatus.Prey => "L’ennemi devient la {proie} après le coup.",
			SpellEffect.Pull => "À ton contact, la cible s’arrête sans choc.",
			SpellEffect.Bleed => "Tu dois garder au moins 1 PV.",
			SpellEffect.Rage => "Tu dois garder au moins 1 PV. Le gain de {mult|Mult du tour} est immédiat.",
			SpellEffect.Rewind => "Reviens où tu as commencé le tour si la case est libre.",
			SpellEffect.PlaceRock => "Pose un {rocher} sur une case libre sans couper le dernier passage.",
			SpellEffect.Drain => "Seul un ennemi touché te rend des PV.",
			SpellEffect.None when s.Aim == Aim.Prey => "Seule la {proie} peut être visée.",
			SpellEffect.None when s.Delay => "La zone frappe au début de ton prochain tour.",
			SpellEffect.None when s.Area == Area.Line => "Traverse les unités. Un rocher ou une caisse arrête le tir.",
			SpellEffect.None when s.OnSelf && s.IsArea => "Frappe les ennemis et les objets sans te toucher.",
			SpellEffect.None when s.IsArea => "Tu peux viser une case vide.",
			SpellEffect.None when s.Aim == Aim.Unit && !s.Turns && s.Status == SpellStatus.None => "Vise un ennemi ou un objet.",
			_ => Action(s, rules),
		};
		var lines = new List<string> { s.Name, detail };
		if (s.RangeMax > 1)
			lines.Add(s.LineOfSight ? "Ligne de vue requise." : "Sans ligne de vue.");
		return lines;
	}

	/// <summary>Quantities that change on an upgrade or with the build cannot come from the original flavour text.</summary>
	static string Action(SpellDef s, Rules rules)
	{
		// Movement is an amount. The rule worth explaining is what happens if the push is blocked.
		var cells = $"{{blue:{Cells(s.Amount).Replace(' ', '\u00a0')}}}";
		var action = s.Effect switch
		{
			SpellEffect.Pull when s.IsArea => $"Vise une case libre. Attire ses voisins de {cells} vers le centre."
				+ (s.Amount > 1 ? " Ils peuvent le dépasser." : ""),
			SpellEffect.Pull when s.Turns => $"Attire de {cells} max. Expose le {{dos}}."
				+ (s.Status == SpellStatus.Prey ? " Marque la {proie}." : ""),
			SpellEffect.Pull when s.Status == SpellStatus.Prey => $"Attire de {cells} max. Marque la {{proie}}.",
			SpellEffect.Pull => $"Attire de {cells} max.",
			SpellEffect.Push when s.Status == SpellStatus.Prey => $"Repousse de {cells} puis marque la {{proie}}.",
			SpellEffect.Push when s.Turns && s.IsArea => $"Repousse de {cells} depuis le centre puis expose les {{dos}}.",
			SpellEffect.Push when s.Turns => $"Repousse de {cells} puis expose le {{dos}}.",
			SpellEffect.Push when s.IsArea => $"Repousse de {cells} depuis le centre.",
			SpellEffect.Push => $"Repousse de {cells}.",
			SpellEffect.None when s.Turns => "L’ennemi te tourne le {dos}.",
			SpellEffect.None when s.Status == SpellStatus.Slowed => "{entrave|Entrave} un ennemi.",
			SpellEffect.None when s.Status == SpellStatus.Prey && s.Base > 0 => "Après le coup, la cible devient la {proie}.",
			SpellEffect.None when s.Status == SpellStatus.Prey => "Marque un ennemi comme {proie}.",
			SpellEffect.None when s.Delay => "Frappe au début de ton prochain tour.",
			SpellEffect.None when s.Area == Area.Line => $"Frappe {Cells(s.RangeMax)} en ligne.",
			SpellEffect.None when s.IsArea => s.Text.Replace("{zone}", "zone"),
			SpellEffect.Bleed => $"Paie {s.Amount} PV pour gagner {rules.BleedAp} PA.",
			SpellEffect.Rage => $"Paie {s.Amount} PV pour gagner +{s.Mult} {{mult|Mult du tour}}.",
			SpellEffect.Drain => $"Rend {s.Amount} PV par ennemi touché.",
			SpellEffect.Swap when s.Status == SpellStatus.None => "Échange ta place avec une unité. Elle garde son orientation.",
			SpellEffect.Teleport => "Téléporte-toi sur une case libre.",
			SpellEffect.PlaceBomb => "Pose une bombe à {meche|mèche}. Frappée ou heurtée, elle {explosion|explose}.",
			_ => s.Text,
		};
		if (s.Effect == SpellEffect.Push)
			action += " {collision|Collision} si obstacle.";
		return action;
	}

	// Use the very same spell test for the hand highlight and the accompanying sentence.
	// The other offers keep the build's broader archetype hint.
	public static Func<SpellDef, bool>? Source(RelicDef? relic) => relic?.Effects switch
	{
		[{ Kind: EffectKind.On, Event: TriggerEvent.Teleported }] =>
			s => s.Effect is SpellEffect.Teleport or SpellEffect.Swap or SpellEffect.Rewind,
		[{ Kind: EffectKind.Base, Per: Per.Distance, Tags: HitTag.Ranged }] => s => s.Base > 0 && !s.IsMelee,
		[{ Tags: HitTag.Prey } or { Kind: EffectKind.PreyExposed or EffectKind.PreyPasses or EffectKind.PreyBlast }
			or { Kind: EffectKind.On, Event: TriggerEvent.KilledPrey }] => s => s.Status == SpellStatus.Prey,
		_ => null,
	};

	public static string Relic(RelicDef relic) => relic.Effects switch
	{
		[{ Kind: EffectKind.ApCarry, Grow: null } e] =>
			$"Garde jusqu’à {e.Amount} PA pour le tour suivant.",
		[{ Kind: EffectKind.On, Event: TriggerEvent.Cast, Do: TriggerAction.AddMult, Grow: null } e] =>
			$"Chaque lancer donne +{e.Amount} {{mult|Mult du tour}} avant les dégâts.",
		[{ Kind: EffectKind.Times, Tags: HitTag.Collision, Grow: null, Per: Per.None } e] =>
			$"Mult ×{e.Amount} sur les {{collision|collisions}} seulement.",
		_ => relic.Text,
	};
}
