namespace Arena.Core.Content;

/// <summary>The game's basic numbers (prototype defaults, in <c>game/content/rules.json</c>; docs/design/mechanics.md).</summary>
public sealed record Rules(
	int GridSize,
	bool ChainMult,
	int FigureMult,
	int CollisionBase,
	int ExplosionBase,
	int ExplosionHeroDamage,
	int HealAfterFight,
	int RestHeal,
	int MaxSpells,
	int MaxRelics,
	int RerollHp = 4);

/// <summary>How a spell picks its target (docs/design/mechanics.md, « The five verbs »).</summary>
public enum SpellShape
{
	/// <summary>An adjacent unit.</summary>
	Melee,

	/// <summary>A cell within the range, with line of sight if the spell needs it, aligned if it needs it.</summary>
	Ranged,

	/// <summary>Every unit in a line from the hero, up to the range's maximum, through units, stopped by rocks.</summary>
	Line,

	/// <summary>The eight cells around the hero.</summary>
	Around,

	/// <summary>The hero itself.</summary>
	Self,
}

/// <summary>The verb a spell adds to its strike (if it has a Base).</summary>
public enum SpellEffect
{
	None,
	Push,
	Pull,
	Teleport,
	Swap,
	PlaceRock,
	PlaceBomb,

	/// <summary>Pay <see cref="SpellDef.Amount"/> HP, gain 2 AP.</summary>
	Bleed,
}

public sealed record SpellDef(
	string Id,
	string Name,
	int Cost,
	int Uses,
	SpellShape Shape,
	int RangeMin,
	int RangeMax,
	bool LineOfSight,
	bool Aligned,
	int Base,
	SpellEffect Effect,
	int Amount,
	IReadOnlyList<string> Zones,
	string Text)
{
	/// <summary>The cell a ranged spell aims at must be empty (teleport, place) rather than hold a unit.</summary>
	public bool NeedsEmpty => Effect is SpellEffect.Teleport or SpellEffect.PlaceRock or SpellEffect.PlaceBomb;

	public bool IsArea => Shape is SpellShape.Line or SpellShape.Around;

	/// <summary>The tags its hits carry, for modifiers (docs/design/mechanics.md, « Three shapes »).</summary>
	public IReadOnlyList<string> HitTags => Shape switch
	{
		SpellShape.Melee => ["melee", "single"],
		SpellShape.Ranged => ["ranged", "single"],
		SpellShape.Line => ["line", "area"],
		SpellShape.Around => ["melee", "area"],
		_ => [],
	};
}

/// <summary>What a unit does in the enemy phase.</summary>
public enum Attack
{
	/// <summary>Nothing: an object.</summary>
	None,

	/// <summary>Moves next to the hero, then strikes.</summary>
	Melee,

	/// <summary>Moves to a cell in range with line of sight, then strikes.</summary>
	Ranged,
}

public enum Quirk
{
	/// <summary>Spell hits from its front deal nothing.</summary>
	FrontGuard,

	/// <summary>Explodes when it dies, hurting its eight neighbours.</summary>
	Explodes,
}

public sealed record EnemyDef(
	string Id,
	string Name,
	char Glyph,
	long Hp,
	bool IsObject,
	Attack Attack,
	int Steps,
	int Damage,
	int RangeMin,
	int RangeMax,
	IReadOnlySet<Quirk> Quirks,
	string Text,
	int Fuse = 0)
{
	public bool Has(Quirk quirk) => Quirks.Contains(quirk);
}

public sealed record HeroDef(string Id, string Name, int Hp, int ActionPoints, int MovementPoints, IReadOnlyList<string> Bar);

/// <summary>One modifier's effect, from a closed vocabulary (docs/design/mechanics.md, « Three shapes »).</summary>
public enum EffectKind
{
	/// <summary>+Base on hits with all of <see cref="RelicEffect.Tags"/>, times <see cref="RelicEffect.Per"/>.</summary>
	Base,

	/// <summary>+Mult on hits with all of the tags, times the per value.</summary>
	Mult,

	/// <summary>+/- a stat: ap, mp, max_hp, push.</summary>
	Stat,

	/// <summary>Rule: collisions form a figure (+Mult) and deal <see cref="RelicEffect.Amount"/> Base per cell lost.</summary>
	CollisionFigure,

	/// <summary>Rule: area spells leave runes; an enemy moved onto one takes <see cref="RelicEffect.Amount"/> Base.</summary>
	Runes,

	/// <summary>Trigger: when <see cref="RelicEffect.Event"/> happens, do <see cref="RelicEffect.Do"/>.</summary>
	On,
}

/// <summary>A stat a number can scale with.</summary>
public enum Per { None, Distance, MissingHp, MpLeft }

public enum Stat { ActionPoints, MovementPoints, MaxHp, Push }

public enum TriggerEvent { Killed, Teleported, Collided }

public enum TriggerAction { GainAp, GainMp, PlaceRock, PushOn }

public sealed record RelicEffect(
	EffectKind Kind,
	int Amount,
	IReadOnlyList<string> Tags,
	Per Per,
	Stat Stat,
	TriggerEvent Event,
	TriggerAction Do);

public sealed record RelicDef(string Id, string Name, string Text, IReadOnlyList<string> Zones, IReadOnlyList<RelicEffect> Effects);

/// <summary>
/// An authored fight: one string per row. <c>.</c> floor, <c>#</c> rock, <c>H</c> the hero, any enemy's glyph.
/// Enemies' HP is scaled by <see cref="HpPercent"/>.
/// </summary>
/// <summary>One fight's board; <see cref="Reward"/> is what winning it offers (spell, relic or upgrade; none for the boss).</summary>
public sealed record TableauDef(string Id, IReadOnlyList<string> Layout, int HpPercent = 100, bool Boss = false, string Reward = "");

/// <summary>The run: its fights in order and what each won fight offers.</summary>
/// <summary>The run's steps in order; each holds the doors (tableaux) the player picks the next fight from.</summary>
public sealed record RunDef(IReadOnlyList<IReadOnlyList<string>> Steps);
