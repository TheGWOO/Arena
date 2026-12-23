namespace Arena.Core.Content;

// The player's build: spells, relics and their effects, heroes, zones.
public sealed partial class GameContent
{
	/// <summary>The object a <see cref="SpellEffect.PlaceBomb"/> spell creates.</summary>
	public const string BombId = "bomb";

	static readonly Dictionary<string, Pattern> Patterns = new()
	{
		["any"] = Pattern.Any,
		["line"] = Pattern.Line,
		["diagonal"] = Pattern.Diagonal,
	};

	static readonly Dictionary<string, Area> Areas = new()
	{
		["cell"] = Area.Cell,
		["cross"] = Area.Cross,
		["circle"] = Area.Circle,
		["line"] = Area.Line,
	};

	static readonly Dictionary<string, Aim> Aims = new()
	{
		["unit"] = Aim.Unit,
		["cell"] = Aim.Cell,
		["empty"] = Aim.Empty,
		["rock"] = Aim.Rock,
		["prey"] = Aim.Prey,
	};

	static readonly Dictionary<string, SpellStatus> Statuses = new()
	{
		["none"] = SpellStatus.None,
		["prey"] = SpellStatus.Prey,
		["slowed"] = SpellStatus.Slowed,
	};

	static readonly Dictionary<string, SpellEffect> SpellEffects = new()
	{
		["none"] = SpellEffect.None,
		["push"] = SpellEffect.Push,
		["pull"] = SpellEffect.Pull,
		["teleport"] = SpellEffect.Teleport,
		["swap"] = SpellEffect.Swap,
		["place_rock"] = SpellEffect.PlaceRock,
		["place_bomb"] = SpellEffect.PlaceBomb,
		["bleed"] = SpellEffect.Bleed,
		["detonate"] = SpellEffect.Detonate,
		["burst"] = SpellEffect.Burst,
		["drain"] = SpellEffect.Drain,
		["rage"] = SpellEffect.Rage,
		["rewind"] = SpellEffect.Rewind,
	};

	static readonly Dictionary<string, EffectKind> EffectKinds = new()
	{
		["base"] = EffectKind.Base,
		["mult"] = EffectKind.Mult,
		["stat"] = EffectKind.Stat,
		["times"] = EffectKind.Times,
		["collision_figure"] = EffectKind.CollisionFigure,
		["runes"] = EffectKind.Runes,
		["push_turns"] = EffectKind.PushTurns,
		["on"] = EffectKind.On,
		["blast_push"] = EffectKind.BlastPush,
		["blast_safe"] = EffectKind.BlastSafe,
		["ranged_push"] = EffectKind.RangedPush,
		["prey_passes"] = EffectKind.PreyPasses,
		["prey_exposed"] = EffectKind.PreyExposed,
		["mult_carry"] = EffectKind.MultCarry,
		["ap_carry"] = EffectKind.ApCarry,
		["crossing"] = EffectKind.Crossing,
		["ricochet"] = EffectKind.Ricochet,
		["impact_blast"] = EffectKind.ImpactBlast,
		["impact_mark"] = EffectKind.ImpactMark,
		["prey_blast"] = EffectKind.PreyBlast,
	};

	static readonly Dictionary<string, Per> Pers = new()
	{
		["distance"] = Per.Distance,
		["missing_hp"] = Per.MissingHp,
		["mp_left"] = Per.MpLeft,
		["adjacent_enemies"] = Per.AdjacentEnemies,
	};

	static readonly Dictionary<string, Stat> Stats = new()
	{
		["ap"] = Stat.ActionPoints,
		["mp"] = Stat.MovementPoints,
		["max_hp"] = Stat.MaxHp,
		["push"] = Stat.Push,
		["range"] = Stat.Range,
	};

	static readonly Dictionary<string, TriggerEvent> Events = new()
	{
		["killed"] = TriggerEvent.Killed,
		["killed_dos"] = TriggerEvent.KilledFromBehind,
		["teleported"] = TriggerEvent.Teleported,
		["collided"] = TriggerEvent.Collided,
		["exploded"] = TriggerEvent.Exploded,
		["cast"] = TriggerEvent.Cast,
		["rune"] = TriggerEvent.Rune,
		["killed_prey"] = TriggerEvent.KilledPrey,
	};

	static readonly Dictionary<string, TriggerAction> Actions = new()
	{
		["gain_ap"] = TriggerAction.GainAp,
		["gain_mp"] = TriggerAction.GainMp,
		["place_rock"] = TriggerAction.PlaceRock,
		["push_on"] = TriggerAction.PushOn,
		["add_mult"] = TriggerAction.AddMult,
		["heal"] = TriggerAction.Heal,
	};

	/// <summary>The tags a hit can carry; a modifier naming another tag is a content error.</summary>
	static readonly Dictionary<string, HitTag> HitTags = new()
	{
		["melee"] = HitTag.Melee,
		["ranged"] = HitTag.Ranged,
		["line"] = HitTag.Line,
		["area"] = HitTag.Area,
		["single"] = HitTag.Single,
		["spell"] = HitTag.Spell,
		["collision"] = HitTag.Collision,
		["explosion"] = HitTag.Explosion,
		["rune"] = HitTag.Rune,
		["dos"] = HitTag.Back,
		["far"] = HitTag.Far,
		["proie"] = HitTag.Prey,
		["slowed"] = HitTag.Slowed,
		["delayed"] = HitTag.Delayed,
	};

	static HitTag ReadTags(Fields effect)
	{
		var tags = HitTag.None;
		foreach (var word in effect.StringList("tags", required: false))
		{
			if (HitTags.TryGetValue(word, out var tag))
				tags |= tag;
			else
				effect.Error("tags", $"unknown tag '{word}' (expected one of: {string.Join(", ", HitTags.Keys)})");
		}
		return tags;
	}

	static IReadOnlyList<string> ReadZones(Fields f) => f.StringList("zones", required: false);

	static ArchetypeDef ReadArchetype(Fields f)
	{
		var archetype = new ArchetypeDef(f.String("id"), f.String("name"), f.String("colour"), f.Int("unlock", 0, 100, fallback: 0));
		if (archetype.Colour.Length != 6 || !archetype.Colour.All(Uri.IsHexDigit))
			f.Error("colour", "a colour is six hex digits, rrggbb");
		return archetype;
	}

	static SpellDef ReadSpell(Fields f)
	{
		var (min, max) = f.Range("range", 0, 15, (1, 1));
		var effect = f.Choice("effect", SpellEffects, SpellEffect.None);
		var area = f.Choice("area", Areas, Area.Cell);
		var places = effect is SpellEffect.Teleport or SpellEffect.PlaceRock or SpellEffect.PlaceBomb;
		var aim = f.Choice("aim", Aims, effect == SpellEffect.Burst ? Aim.Rock
			: places ? Aim.Empty : area != Area.Cell || max == 0 ? Aim.Cell : Aim.Unit);
		var spell = new SpellDef(
			f.String("id"),
			f.String("name"),
			f.Int("cost", 0, 20),
			f.Int("uses", 0, 5, fallback: 1),
			min,
			max,
			f.Choice("pattern", Patterns, Pattern.Any),
			f.Bool("line_of_sight", fallback: max >= 2),
			aim,
			area,
			f.Int("base", 0, 1_000_000, fallback: 0),
			effect,
			f.Int("amount", 0, 50, fallback: 0),
			f.Bool("turns", fallback: false),
			ReadZones(f),
			f.String("text"),
			f.Choice("rarity", Rarities, Rarity.Common),
			f.Int("mult", 0, 100, fallback: 0),
			f.Choice("status", Statuses, SpellStatus.None),
			f.Bool("delay", fallback: false));
		var self = SpellDef.IsSelfEffect(spell.Effect);
		var amounts = spell.Effect is SpellEffect.Push or SpellEffect.Pull or SpellEffect.Bleed or SpellEffect.Drain or SpellEffect.Rage;
		if (amounts && spell.Amount == 0)
			f.Error("amount", "push, pull, bleed, drain and rage need an amount");
		if (spell.Effect is SpellEffect.Pull && spell.Pattern != Pattern.Line)
			f.Error("pattern", "a pull needs a target in line");
		if (spell.Area == Area.Line && spell.Pattern != Pattern.Line)
			f.Error("pattern", "a line area needs a target in line");
		if (places && (spell.Aim != Aim.Empty || spell.Area != Area.Cell || spell.OnSelf))
			f.Error("aim", "teleporting and placing aim at one free cell");
		if (self != spell.OnSelf && spell.Area == Area.Cell)
			f.Error("range", "bleed, detonate, rage and rewind, and only they, are cast on the hero alone (range [0, 0])");
		if (self && spell.Area != Area.Cell)
			f.Error("area", "bleed, detonate, rage and rewind cover the hero's cell alone");
		if (spell.Aim == Aim.Prey && (spell.Area != Area.Cell || spell.OnSelf || spell.Base == 0))
			f.Error("aim", "a spell aimed at the prey strikes it alone, away from the hero");
		if (spell.Status != SpellStatus.None && (spell.OnSelf && spell.Area == Area.Cell || spell.Aim is Aim.Empty or Aim.Rock))
			f.Error("status", "a status is left on the units a spell hits");
		if (spell.Delay && (spell.Base == 0 || spell.Effect != SpellEffect.None || spell.Status != SpellStatus.None || spell.OnSelf))
			f.Error("delay", "a delayed spell only strikes, away from the hero");
		if (spell.OnSelf && spell.Aim != Aim.Cell)
			f.Error("aim", "a spell cast on the hero aims at its cell");
		if (!spell.OnSelf && min < 1)
			f.Error("range", "a spell cast away from the hero has a minimum of at least 1");
		if (spell.Amount != 0 && !amounts)
			f.Error("amount", "only push, pull, bleed, drain and rage have an amount");
		if (spell.Effect == SpellEffect.Rage != spell.Mult > 0)
			f.Error("mult", "a rage, and only a rage, raises the turn's Mult (mult above 0)");
		if (spell.Aim == Aim.Rock && spell.Effect != SpellEffect.Burst
			|| spell.Effect == SpellEffect.Burst && (spell.Aim is not (Aim.Rock or Aim.Empty) || spell.Area != Area.Cell || spell.OnSelf))
			f.Error("aim", "a burst aims at one rock or one empty cell, and only a burst aims at a rock");
		if (spell.Effect == SpellEffect.Drain && spell.Base == 0)
			f.Error("base", "a drain heals on its hits: it needs a base");
		return spell;
	}

	static HeroDef ReadHero(Fields f)
	{
		var hero = new HeroDef(
			f.String("id"),
			f.String("name"),
			f.Int("hp", 1, 10_000),
			f.Int("action_points", 1, 20),
			f.Int("movement_points", 0, 20),
			f.StringList("bar"));
		if (!f.Has("trait"))
			return hero;
		var t = f.Object("trait");
		var trait = new RelicDef(hero.Id, t.String("name"), t.String("text"), [], ReadEffects(t, trait: true));
		t.RejectUnknown();
		return hero with { Trait = trait };
	}

	static RelicDef ReadRelic(Fields f) =>
		new(f.String("id"), f.String("name"), f.String("text"), ReadZones(f), ReadEffects(f), f.Choice("rarity", Rarities, Rarity.Common));

	/// <summary>A relic's (or a trait's) effects, from the closed vocabulary.</summary>
	static List<RelicEffect> ReadEffects(Fields f, bool trait = false)
	{
		var effects = new List<RelicEffect>();
		foreach (var e in f.Objects("effects", required: true))
		{
			var kind = e.Choice("kind", EffectKinds) ?? EffectKind.Base;
			var effect = new RelicEffect(
				kind,
				e.Int("amount", -1000, 1000, fallback: 0),
				ReadTags(e),
				e.Choice("per", Pers, Per.None),
				kind == EffectKind.Stat ? e.Choice("stat", Stats) ?? Stat.ActionPoints : Stat.ActionPoints,
				kind == EffectKind.On ? e.Choice("event", Events) ?? TriggerEvent.Killed : TriggerEvent.Killed,
				kind == EffectKind.On ? e.Choice("do", Actions) ?? TriggerAction.GainAp : TriggerAction.GainAp,
				e.Has("grow") ? ReadGrowth(e, kind) : null);
			if (kind is EffectKind.Base or EffectKind.Mult or EffectKind.Stat or EffectKind.CollisionFigure or EffectKind.Runes
				&& effect.Amount == 0 && effect.Grow is null)
				e.Error("amount", "this effect needs a non-zero amount");
			if (kind is EffectKind.Times && effect.Amount < (effect.Grow is null ? 2 : 1))
				e.Error("amount", effect.Grow is null ? "a ×Mult needs an amount of at least 2" : "a growing ×Mult starts at 1 or more");
			if (kind is not (EffectKind.Base or EffectKind.Mult) && effect.Per != Per.None)
				e.Error("per", "only base and mult scale with a stat");
			if (kind is not (EffectKind.Base or EffectKind.Mult or EffectKind.Times) && effect.Tags != HitTag.None)
				e.Error("tags", "only base, mult and times pick hits by tags");
			if (kind == EffectKind.On && effect.Do == TriggerAction.PushOn && effect.Event != TriggerEvent.Collided)
				e.Error("event", "push_on needs a collision target and direction (collided)");
			if (kind == EffectKind.On && effect.Do == TriggerAction.PlaceRock
				&& effect.Event is not (TriggerEvent.Killed or TriggerEvent.KilledFromBehind or TriggerEvent.KilledPrey or TriggerEvent.Collided))
				e.Error("event", "place_rock needs a kill or a collision that can leave a cell free");
			if (kind is EffectKind.On && effect.Do is TriggerAction.GainAp or TriggerAction.GainMp or TriggerAction.AddMult
				or TriggerAction.Heal && effect.Amount <= 0)
				e.Error("amount", "this trigger needs an amount above 0");
			if (kind is EffectKind.BlastPush or EffectKind.RangedPush or EffectKind.ApCarry && effect.Amount <= 0)
				e.Error("amount", "this rule needs an amount above 0");
			if (kind is EffectKind.MultCarry && effect.Amount is <= 0 or > 100)
				e.Error("amount", "a Mult carried over is a percentage, 1 to 100");
			if ((kind is EffectKind.PushTurns or EffectKind.BlastSafe or EffectKind.PreyPasses or EffectKind.PreyExposed
				or EffectKind.Crossing or EffectKind.Ricochet or EffectKind.ImpactBlast
				or EffectKind.ImpactMark or EffectKind.PreyBlast
				|| kind is EffectKind.On && effect.Do is TriggerAction.PlaceRock) && effect.Amount != 0)
				e.Error("amount", "this effect takes no amount");
			e.RejectUnknown();
			effects.Add(effect);
		}
		if (effects.Count == 0)
			f.Error("effects", "a relic needs at least one effect");
		if ((!trait || effects.Count != 1) && effects.Any(e => e.Kind is EffectKind.Crossing or EffectKind.Ricochet))
			f.Error("effects", "a signature attack must be the sole effect of a hero trait");
		return effects;
	}

	/// <summary>A growing effect's <c>grow</c>: <c>on</c> a trigger's event, <c>fight</c> or <c>boss</c>; <c>by</c> how much.</summary>
	static Growth ReadGrowth(Fields e, EffectKind kind)
	{
		var g = e.Object("grow");
		var on = g.String("on");
		var growth = on switch
		{
			"fight" => new Growth(GrowOn.Fight, TriggerEvent.Killed, 0),
			"boss" => new Growth(GrowOn.Boss, TriggerEvent.Killed, 0),
			_ when Events.TryGetValue(on, out var @event) => new Growth(GrowOn.Event, @event, 0),
			_ => null,
		};
		if (growth is null)
			g.Error("on", $"unknown growth '{on}' (expected fight, boss or one of: {string.Join(", ", Events.Keys)})");
		var by = g.Int("by", 1, 1000, fallback: 1);
		var after = g.Int("close_after", 1, 1000, fallback: 0);
		var radius = g.Int("radius", 1, 12, fallback: 0);
		if ((after > 0) != (radius > 0))
			g.Error("radius", "use close_after and radius together");
		if (after > 0 && growth is not { On: GrowOn.Event, Event: TriggerEvent.KilledPrey })
			g.Error("close_after", "only marked kills support distance-based growth");
		g.RejectUnknown();
		if (kind is not (EffectKind.Base or EffectKind.Mult or EffectKind.Times))
			e.Error("grow", "only base, mult and times grow");
		return (growth ?? new Growth(GrowOn.Fight, TriggerEvent.Killed, 0)) with { By = by, CloseAfter = after, Radius = radius };
	}

	static void CheckBuild(GameContent content, List<ContentError> problems)
	{
		// The archetypes (zones) things carry must be ones archetypes.json knows.
		var zones = string.Join(", ", content.Archetypes.Keys);
		void Zones(string file, string id, string field, IEnumerable<string> carried)
		{
			foreach (var zone in carried.Where(z => !content.Archetypes.ContainsKey(z)))
				problems.Add(new ContentError(file, id, field, $"unknown zone '{zone}' (expected one of: {zones})"));
		}
		foreach (var spell in content.Spells.Values)
			Zones(SpellsFile, spell.Id, "zones", spell.Zones);
		// A first run needs a hero: one whose bar is all of archetypes open from the start.
		var start = content.Archetypes.Values.Where(a => a.Unlock == 0).Select(a => a.Id).ToHashSet();
		if (problems.Count == 0 && content.Heroes.Count > 0 && content.Heroes.All(h => h.Bar.All(content.Spells.ContainsKey)) && !content.Heroes.Any(h => h.Bar.All(id => content.Spells.TryGetValue(id, out var s) && s.Zones.All(start.Contains))))
			problems.Add(new ContentError(ArchetypesFile, "(file)", "unlock", "no hero's bar is open from the start"));
		foreach (var relic in content.Relics.Values)
		{
			Zones(RelicsFile, relic.Id, "zones", relic.Zones);
			// A relic's stacks count one thing: its growing effects grow on the same.
			if (relic.Effects.Select(e => e.Grow).OfType<Growth>().Select(g => (g.On, g.Event, g.CloseAfter, g.Radius)).Distinct().Count() > 1)
				problems.Add(new ContentError(RelicsFile, relic.Id, "effects", "a relic's effects grow on one same thing"));
		}
		foreach (var pack in content.Shop.Packs.Where(p => p.Zone != ""))
			Zones(ShopFile, pack.Id, "zone", [pack.Zone]);

		foreach (var hero in content.Heroes)
		{
			if (hero.Bar.Count == 0 || hero.Bar.Count > content.Rules.MaxSpells)
				problems.Add(new ContentError(HeroesFile, hero.Id, "bar", $"must hold one to {content.Rules.MaxSpells} spells"));
			foreach (var spell in hero.Bar.Where(s => !content.Spells.ContainsKey(s)))
				problems.Add(new ContentError(HeroesFile, hero.Id, "bar", $"unknown spell '{spell}'"));
			foreach (var reason in hero.Trait is { } trait ? KeywordText.Problems(trait.Text) : [])
				problems.Add(new ContentError(HeroesFile, hero.Id, "trait.text", reason));
		}
		if (content.Spells.Values.Any(s => s.Effect == SpellEffect.PlaceBomb) && content.Enemies.GetValueOrDefault(BombId) is not { IsObject: true })
			problems.Add(new ContentError(EnemiesFile, BombId, "id", "a bomb spell needs an object with id 'bomb'"));
		if (content.Heroes.Count == 0)
			problems.Add(new ContentError(HeroesFile, "heroes", "(list)", "at least one hero is needed"));
	}
}
