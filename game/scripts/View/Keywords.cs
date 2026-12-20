using Arena.Core.Content;

namespace Arena.Game.View;

/// <summary>
/// The game's keywords: short words that name a rule, each with one line that explains it, shown under any tooltip
/// that uses them (as card games do). Their numbers come from the content's rules.
/// </summary>
static class Keywords
{
	public const string Dos = "Dos", Chain = "Chaîne", Push = "Poussée", Pull = "Attraction", Collision = "Collision",
		Explosion = "Explosion", Fuse = "Mèche", Teleport = "Téléport", Swap = "Échange", Rock = "Rocher", Rune = "Rune",
		Sight = "Vue", Area = "Zone", Guard = "Garde", Object = "Objet";

	/// <summary>One keyword's line, as rich text for <see cref="Ui.Rich"/>.</summary>
	public static string Line(string key, Rules r) => $"{{gold:{key}}} {{dim:{Define(key, r)}}}";

	public static string Define(string key, Rules r) => key switch
	{
		Dos => $"frapper une cible par son dos doré : +{r.FigureMult} Mult.",
		Chain => "le Mult gagné reste jusqu'à la fin du sort.",
		Push => "éloigne la cible de toi.",
		Pull => "ramène la cible vers toi, en ligne.",
		Collision => $"une poussée arrêtée par un obstacle : {r.CollisionBase} dégâts aux deux.",
		Explosion => $"Base {r.ExplosionBase} sur les 8 cases autour ; toi aussi, -{r.ExplosionHeroDamage} PV.",
		Fuse => "laissée seule, la bombe explose à la fin du tour ennemi.",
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
		if (s.Shape is SpellShape.Line or SpellShape.Around)
			keys.Add(Area);
		if (s.Shape == SpellShape.Ranged && s.LineOfSight)
			keys.Add(Sight);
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
