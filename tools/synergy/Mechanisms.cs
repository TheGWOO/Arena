using Arena.Core.Content;

namespace Arena.Synergy;

internal sealed record Link(string From, string To, string Via, string Kind, int Sign);

/// <summary>Hypotheses for a given catalogue. No board, sequence, lethality or trigger is guaranteed.</summary>
internal static class Mechanisms
{
	// Match a setup or a disruption to a use (mechanics §5). Never infer a use from a shared zone.
	sealed class Item(string id)
	{
		public string Id => id;
		public readonly List<(string Via, int Sign)> Outputs = [];
		public readonly List<(string Via, string Kind)> Inputs = [];

		public void Provides(params string[] facts) => Outputs.AddRange(facts.Select(f => (f, 1)));
		public void Breaks(params string[] facts) => Outputs.AddRange(facts.Select(f => (f, -1)));
		public void Uses(string fact, string kind) => Inputs.Add((fact, kind));
	}

	public static Link[] Build(GameContent content)
	{
		var items = content.Spells.Values.Select(s => Spell(s, content.Rules))
			.Concat(content.Relics.Values.Select(Relic)).ToArray();
		var uses = items.SelectMany(i => i.Inputs.Select(u => (i.Id, u.Via, u.Kind))).ToLookup(u => u.Via);
		var links =
			from item in items
			from output in item.Outputs
			from use in uses[output.Via]
			where item.Id != use.Id
			select new Link(item.Id, use.Id, output.Via, use.Kind, output.Sign);

		return links.Distinct().OrderBy(l => l.From, StringComparer.Ordinal).ThenBy(l => l.To, StringComparer.Ordinal)
			.ThenBy(l => l.Via, StringComparer.Ordinal).ThenBy(l => l.Kind, StringComparer.Ordinal).ThenBy(l => l.Sign).ToArray();
	}

	static Item Spell(SpellDef spell, Rules rules)
	{
		var item = new Item(spell.Id);
		// Prefer distinctive uses over connecting every paid spell to every AP source.
		if (spell.Unlimited && spell.Cost > 0) item.Uses("PA", "ressource");
		if (spell.Unlimited || spell.Cost <= 1) item.Provides("enchaînement de sorts");
		if (spell.Pattern != Pattern.Any) item.Uses("PM", "placement");
		if (spell.RangeBoostable) item.Uses("portée", "ciblage");
		if (spell.LineOfSight && spell.RangeBoostable || spell.Area == Area.Line)
			item.Uses("ligne de vue", "ciblage");
		if (spell.RangeMin > 1 && spell.Aim == Aim.Unit) item.Uses("distance", "placement");
		if (spell.Aim == Aim.Prey)
		{
			item.Uses("marque de proie", "ciblage");
			item.Provides("mort de la proie");
		}
		if (spell.Status == SpellStatus.Prey) item.Provides("marque de proie");
		if (spell.Status == SpellStatus.Slowed) item.Provides("entrave");
		if (spell.Turns) item.Provides("dos");
		if (spell.IsArea) item.Provides("sort de zone");
		if (spell.TakesRecoil) item.Provides("frappe avec recul possible");
		if (spell.Delay)
		{
			item.Provides("frappe différée");
			item.Uses("entrave", "placement");
			item.Uses("Mult conservé", "amplification");
		}

		if (spell.Base > 0)
		{
			item.Provides(spell.IsMelee ? "frappe au contact" : "frappe à distance");
			if (spell.IsMelee && !spell.IsArea) item.Uses("contact", "placement");
			if (spell.IsArea)
			{
				item.Uses(spell.Area == Area.Line ? "alignement" : "groupe", "placement");
				item.Provides("éliminations en série");
			}
			var reach = spell.RangeMax * (spell.Pattern == Pattern.Diagonal ? 2 : 1)
				+ (spell.Area switch { Area.Cross => 1, Area.Circle => 2, _ => 0 });
			if (reach >= rules.FarDistance) item.Provides("frappe lointaine");
		}

		switch (spell.Effect)
		{
			case SpellEffect.Push:
				Push(item, radial: spell.IsArea);
				break;
			case SpellEffect.Pull:
				Displacement(item);
				if (spell.IsArea)
				{
					item.Provides("groupe", "alignement");
					if (spell.Area == Area.Cross && spell.Amount == 1) item.Uses("arrêt au centre", "placement");
				}
				else
				{
					// Objects allow a straight pull through them. A rock blocks the initial aim.
					item.Uses("bombe", "placement");
					if (spell.Amount >= spell.RangeMin - 1) item.Provides("contact");
					item.Breaks("distance");
				}
				break;
			case SpellEffect.Swap:
				item.Provides("groupe", "passage sur une rune");
				goto case SpellEffect.Teleport;
			case SpellEffect.Teleport:
			case SpellEffect.Rewind:
				item.Provides("téléportation", "dos", "contact", "alignement");
				break;
			case SpellEffect.PlaceRock:
				Rock(item);
				break;
			case SpellEffect.PlaceBomb:
				item.Provides("bombe", "explosion", "obstacle");
				break;
			case SpellEffect.Detonate:
				item.Uses("bombe", "déclenchement");
				item.Provides("explosion");
				break;
			case SpellEffect.Burst:
				if (spell.Aim == Aim.Rock) item.Uses("rocher", "ciblage");
				item.Provides("explosion");
				break;
			case SpellEffect.Drain:
				Healing(item);
				break;
			case SpellEffect.Bleed:
			case SpellEffect.Rage:
				item.Provides(spell.Effect == SpellEffect.Bleed ? "PA" : "Mult du tour", "PV manquants");
				item.Uses("soin", "ressource");
				item.Uses("réserve de PV", "ressource");
				break;
		}
		return item;
	}

	static void Displacement(Item item, bool echo = false)
	{
		item.Provides("collision", "passage sur une rune");
		if (!echo)
		{
			item.Uses("allonge", "placement");
			item.Provides("choc contre une unité");
		}
	}

	static void Push(Item item, bool radial, bool echo = false)
	{
		Displacement(item, echo);
		item.Uses("obstacle", "placement");
		item.Provides("poussée", "choc contre un rocher");
		item.Breaks("groupe");
		// A radial blast can scatter a line. Only a shove away from the caster opens a reliable gap.
		if (radial) item.Breaks("alignement");
		else
		{
			item.Provides("distance");
			item.Breaks("contact");
		}
	}

	static void Rock(Item item)
	{
		item.Provides("rocher", "obstacle");
		item.Breaks("ligne de vue");
	}

	static void Healing(Item item)
	{
		item.Provides("soin");
		item.Breaks("PV manquants");
	}

	static Item Relic(RelicDef relic)
	{
		var item = new Item(relic.Id);
		foreach (var effect in relic.Effects)
		{
			if (effect.Grow is { On: GrowOn.Event } growth)
				Trigger(item, growth.Event, "croissance");
			switch (effect.Kind)
			{
				case EffectKind.Base or EffectKind.Mult or EffectKind.Times:
					Modifier(item, effect);
					break;
				case EffectKind.Stat:
					var stat = effect.Stat switch
					{
						Stat.Push => "allonge",
						Stat.Range => "portée",
						Stat.ActionPoints => "PA",
						Stat.MovementPoints => "PM",
						Stat.MaxHp => "réserve de PV",
						_ => throw new ArgumentOutOfRangeException(nameof(effect.Stat)),
					};
					if (effect.Amount > 0) item.Provides(stat);
					if (effect.Amount < 0) item.Breaks(stat);
					if (effect.Stat == Stat.Push && effect.Amount > 0) item.Breaks("arrêt au centre");
					break;
				case EffectKind.On:
					Trigger(item, effect.Event, "déclenchement");
					switch (effect.Do)
					{
						case TriggerAction.GainAp: item.Provides("PA"); break;
						case TriggerAction.GainMp: item.Provides("PM"); break;
						case TriggerAction.AddMult: item.Provides("Mult du tour"); break;
						case TriggerAction.Heal: Healing(item); break;
						case TriggerAction.PlaceRock: Rock(item); break;
						case TriggerAction.PushOn: Push(item, radial: true, echo: true); break;
					}
					break;
				case EffectKind.ApCarry:
					item.Uses("PA", "ressource");
					item.Provides("PA");
					break;
				case EffectKind.MultCarry:
					item.Uses("Mult du tour", "ressource");
					item.Provides("Mult conservé");
					if (effect.Amount >= 100) item.Breaks("marge de report du Mult");
					else item.Uses("marge de report du Mult", "ressource");
					break;
				case EffectKind.Runes:
					item.Uses("sort de zone", "déclenchement");
					item.Uses("passage sur une rune", "placement");
					item.Provides("rune");
					break;
				case EffectKind.CollisionFigure:
					item.Uses("collision", "amplification");
					item.Provides("Mult du tour");
					break;
				case EffectKind.ImpactBlast:
					item.Uses("choc contre un rocher", "déclenchement");
					item.Uses("rocher", "placement");
					item.Provides("explosion");
					break;
				case EffectKind.ImpactMark:
					item.Uses("collision", "déclenchement");
					item.Provides("marque de proie");
					break;
				case EffectKind.PushTurns:
					// Pulled targets face the hero. Only a push sets up the back hit from here.
					item.Uses("poussée", "déclenchement");
					item.Provides("dos");
					break;
				case EffectKind.BlastPush or EffectKind.RangedPush:
					item.Uses(effect.Kind == EffectKind.BlastPush ? "explosion" : "frappe avec recul possible", "déclenchement");
					Push(item, radial: effect.Kind == EffectKind.BlastPush);
					break;
				case EffectKind.BlastSafe:
					item.Uses("explosion", "protection");
					break;
				case EffectKind.PreyExposed:
					item.Uses("marque de proie", "déclenchement");
					item.Provides("dos");
					break;
				case EffectKind.PreyPasses or EffectKind.PreyBlast:
					Trigger(item, TriggerEvent.KilledPrey, "déclenchement");
					item.Provides(effect.Kind == EffectKind.PreyPasses ? "marque de proie" : "explosion");
					break;
			}
		}
		return item;
	}

	static void Trigger(Item item, TriggerEvent when, string kind)
	{
		switch (when)
		{
			case TriggerEvent.Cast: item.Uses("enchaînement de sorts", kind); break;
			case TriggerEvent.Collided: item.Uses("choc contre une unité", kind); break;
			case TriggerEvent.Exploded: item.Uses("explosion", kind); break;
			case TriggerEvent.Teleported: item.Uses("téléportation", kind); break;
			case TriggerEvent.Rune: item.Uses("rune", kind); break;
			case TriggerEvent.Killed: item.Uses("éliminations en série", kind); break;
			case TriggerEvent.KilledFromBehind: item.Uses("dos", kind); break;
			case TriggerEvent.KilledPrey:
				item.Uses("marque de proie", kind);
				item.Uses("mort de la proie", kind);
				break;
		}
	}

	static void Modifier(Item item, RelicEffect effect)
	{
		var fact = effect.Tags switch
		{
			HitTag.Back => "dos",
			HitTag.Melee => "frappe au contact",
			HitTag.Ranged => "frappe à distance",
			HitTag.Far => "frappe lointaine",
			HitTag.Delayed => "frappe différée",
			HitTag.Collision => "collision",
			HitTag.Explosion => "explosion",
			HitTag.Rune => "rune",
			HitTag.Slowed => "entrave",
			HitTag.Prey => "marque de proie",
			_ => null,
		};
		if (fact is not null) item.Uses(fact, "amplification");
		if (effect.Tags == HitTag.Prey) item.Provides("mort de la proie");
		if (effect.Tags == HitTag.Far || effect.Per == Per.Distance) item.Uses("distance", "placement");
		if (effect.Per == Per.MissingHp) item.Uses("PV manquants", "amplification");
		if (effect.Per == Per.AdjacentEnemies) item.Uses("contact", "placement");
		if (effect.Per == Per.MpLeft) item.Uses("PM", "ressource");

		// CalculateHit adds Mult before multiplying. Only pair identical conditions, not every bonus.
		var mult = effect.Tags switch
		{
			HitTag.Prey => "Mult sur la proie",
			HitTag.Back => "Mult de dos",
			HitTag.None when effect.Per == Per.None => "Mult global",
			_ => null,
		};
		if (mult is null) return;
		if (effect.Kind == EffectKind.Mult) item.Provides(mult);
		if (effect.Kind == EffectKind.Times) item.Uses(mult, "amplification");
	}
}
