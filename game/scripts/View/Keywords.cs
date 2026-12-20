using Arena.Core.Content;

namespace Arena.Game.View;

/// <summary>
/// The game's keywords: short words that name a rule, each with one line that explains it, shown under any tooltip
/// that uses them (as card games do). Their numbers come from the content's rules.
/// </summary>
static class Keywords
{
	public const string Dos = "Dos", Chain = "Mult du tour", Turn = "Tourner", Fury = "Fureur", Push = "Poussée", Pull = "Attraction", Collision = "Collision",
		Explosion = "Explosion", Fuse = "Mèche", Teleport = "Téléport", Swap = "Échange", Rock = "Rocher", Rune = "Rune",
		Sight = "Vue", Area = "Zone", Guard = "Garde", Object = "Objet";

	/// <summary>One keyword's line, as rich text for <see cref="Ui.Rich"/>.</summary>
	public static string Line(string key, Rules r) => $"{{gold:{key}}} {{dim:{Define(key, r)}}}";

	public static string Define(string key, Rules r) => key switch
	{
		Dos => $"frapper une cible par son dos doré : +{r.FigureMult} Mult.",
		Chain => "dos, collision, explosion : +1 Mult pour tous les coups suivants du tour.",
		Turn => "la cible pivote : son dos te fait face.",
		Fury => $"après le tour {r.Par}, chaque tour : ennemis +1 pas, +{r.FuryDamage} % de dégâts.",
		Push => "éloigne la cible de toi.",
		Pull => "ramène la cible vers toi, en ligne.",
		Collision => $"une poussée arrêtée par un obstacle : +{r.FigureMult} Mult, Base {r.CollisionBase} aux deux.",
		Explosion => $"+{r.FigureMult} Mult, Base {r.ExplosionBase} sur les 8 cases autour ; toi aussi, -{r.ExplosionHeroDamage} PV.",
		Fuse => "laissée seule, la bombe saute à la fin de ton tour.",
		Teleport => "te pose sur la case, sans marcher.",
		Swap => "tu prends la place de l'unité, elle prend la tienne.",
		Rock => "bloque la marche, la vue et les poussées.",
		Rune => "frappe le premier ennemi qui y entre.",
		Sight => "rochers et ennemis la bloquent, pas les objets.",
		Area => "touche chaque case dessinée.",
		Guard => "les sorts de face ne lui font rien.",
		Object => "n'agit pas ; inutile de l'abattre pour gagner.",
		_ => "",
	};

	public static IReadOnlyList<string> Of(SpellDef s)
	{
		var keys = new List<string>();
		if (s.Base > 0)
			keys.Add(Dos);
		if (s.IsArea)
			keys.Add(Area);
		if (s.LineOfSight)
			keys.Add(Sight);
		if (s.Turns)
			keys.Add(Turn);
		keys.AddRange(s.Effect switch
		{
			SpellEffect.Push => [Push, Collision],
			SpellEffect.Pull => [Pull, Collision],
			SpellEffect.Teleport => [Teleport],
			SpellEffect.Swap => [Swap],
			SpellEffect.PlaceRock => [Rock],
			SpellEffect.PlaceBomb => [Explosion, Fuse],
			_ => [],
		});
		return keys;
	}

	public static IReadOnlyList<string> Of(RelicDef relic)
	{
		var keys = new List<string>();
		foreach (var e in relic.Effects)
		{
			if (e.Tags.Contains("dos"))
				keys.Add(Dos);
			if (e.Tags.Contains("collision") || e.Kind == EffectKind.CollisionFigure || e.Event == TriggerEvent.Collided && e.Kind == EffectKind.On)
				keys.Add(Collision);
			if (e.Tags.Contains("explosion"))
				keys.Add(Explosion);
			if (e.Tags.Contains("rune") || e.Kind == EffectKind.Runes)
				keys.Add(Rune);
			if (e.Kind == EffectKind.Stat && e.Stat == Stat.Push || e.Kind == EffectKind.On && e.Do == TriggerAction.PushOn)
				keys.Add(Push);
			if (e.Kind == EffectKind.On && e.Do == TriggerAction.PlaceRock)
				keys.Add(Rock);
			if (e.Kind == EffectKind.On && e.Event == TriggerEvent.Teleported)
				keys.Add(Teleport);
		}
		return keys.Distinct().ToList();
	}

	public static IReadOnlyList<string> Of(EnemyDef d)
	{
		var keys = new List<string>();
		if (d.IsObject)
			keys.Add(Object);
		else
			keys.Add(Dos);
		if (d.Has(Quirk.FrontGuard))
			keys.Add(Guard);
		if (d.Has(Quirk.Explodes))
			keys.Add(Explosion);
		if (d.Fuse > 0)
			keys.Add(Fuse);
		return keys;
	}
}
