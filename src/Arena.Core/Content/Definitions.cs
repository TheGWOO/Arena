namespace Arena.Core.Content;

/// <summary>The game's basic numbers (prototype defaults, in <c>game/content/rules.json</c>; docs/design/mechanics.md).</summary>
public sealed record Rules(
	int GridSize,
	int FigureMult,
	int CollisionBase,
	int ExplosionBase,
	int ExplosionHeroDamage,
	int HealAfterFight,
	int MaxSpells,
	int MaxRelics,
	int Par,
	int FuryDamage,
	int ChainMult,
	int BlazeMult,
	int GoodTurn,
	int BigTurn,
	int HugeTurn,
	int RecordGain,
	int BleedAp,
	int FarDistance,
	int MissingHpStep);

/// <summary>Where a spell can be cast from: the cells within its range it may aim at (docs/design/mechanics.md §3).</summary>
public enum Pattern
{
	/// <summary>Any cell within the range.</summary>
	Any,

	/// <summary>Only on the hero's row or column.</summary>
	Line,

	/// <summary>Only on the hero's diagonals.</summary>
	Diagonal,
}

/// <summary>What a spell covers around the cell it aims at.</summary>
public enum Area
{
	/// <summary>The cell alone.</summary>
	Cell,

	/// <summary>The cell and its four neighbours.</summary>
	Cross,

	/// <summary>The cell and its eight neighbours (the hero's own cell never counts).</summary>
	Circle,

	/// <summary>Every cell from the hero toward the aimed cell, up to the range's maximum, stopped by rocks.</summary>
	Line,
}

/// <summary>What the aimed cell must hold.</summary>
public enum Aim
{
	/// <summary>A unit (an enemy or an object).</summary>
	Unit,

	/// <summary>Any cell but a rock, empty or not.</summary>
	Cell,

	/// <summary>A free cell (teleport, place).</summary>
	Empty,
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

	/// <summary>Pay <see cref="SpellDef.Amount"/> HP, gain <see cref="Rules.BleedAp"/> AP.</summary>
	Bleed,
}

/// <summary>
/// A spell, in three layers (docs/design/mechanics.md §3): where it is cast from (range, pattern, line of sight, aim),
/// what it covers (area), what it does (Base, effect, turn). <see cref="Uses"/> 0 means as often as the AP allow.
/// </summary>
public sealed record SpellDef(
	string Id,
	string Name,
	int Cost,
	int Uses,
	int RangeMin,
	int RangeMax,
	Pattern Pattern,
	bool LineOfSight,
	Aim Aim,
	Area Area,
	int Base,
	SpellEffect Effect,
	int Amount,
	bool Turns,
	IReadOnlyList<string> Zones,
	string Text)
{
	/// <summary>Cast on the hero's own cell (range 0): an area around the hero, or a spell on the hero.</summary>
	public bool OnSelf => RangeMax == 0;

	/// <summary>No limit per turn: only the AP count.</summary>
	public bool Unlimited => Uses == 0;

	public bool IsArea => Area != Area.Cell;

	/// <summary>Range bonuses (relics, upgrades) reach it: it reaches 2 cells or more (docs/design/spells.md).</summary>
	public bool RangeBoostable => RangeMax >= 2;

	/// <summary>
	/// The figures a cast of it can form, the sources of the turn's Mult: what its sheet shows in place of Dofus's
	/// critical line (docs/design/spells.md §3).
	/// </summary>
	public IReadOnlyList<Fights.Figure> Figures
	{
		get
		{
			var figures = new List<Fights.Figure>();
			if (Base > 0)
				figures.Add(Fights.Figure.Dos);
			if (Effect is SpellEffect.Push or SpellEffect.Pull)
				figures.Add(Fights.Figure.Collision);
			if (Effect == SpellEffect.PlaceBomb)
				figures.Add(Fights.Figure.Explosion);
			return figures;
		}
	}

	/// <summary>A melee spell strikes next to the hero: range 1, or an area around the hero.</summary>
	public bool IsMelee => RangeMax <= 1;

	/// <summary>The tags its hits carry, for modifiers (docs/design/mechanics.md, « Three shapes »).</summary>
	public IReadOnlyList<string> HitTags => Area == Area.Line
		? [IsMelee ? "melee" : "ranged", "line", "area"]
		: [IsMelee ? "melee" : "ranged", IsArea ? "area" : "single"];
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

	/// <summary>+Mult on hits with all of the tags, times the per value (that hit only).</summary>
	Mult,

	/// <summary>×Mult on hits with all of the tags: the hit's Mult is multiplied by the amount.</summary>
	Times,

	/// <summary>+/- a stat: ap, mp, max_hp, push, range.</summary>
	Stat,

	/// <summary>Rule: collisions deal <see cref="RelicEffect.Amount"/> Base per cell lost and raise the turn's Mult once more.</summary>
	CollisionFigure,

	/// <summary>Rule: area spells leave runes; an enemy moved onto one takes <see cref="RelicEffect.Amount"/> Base.</summary>
	Runes,

	/// <summary>Rule: a pushed or pulled unit turns to face the way it was sent, its back to the hero.</summary>
	PushTurns,

	/// <summary>Trigger: when <see cref="RelicEffect.Event"/> happens, do <see cref="RelicEffect.Do"/>.</summary>
	On,
}

/// <summary>A stat a number can scale with.</summary>
public enum Per { None, Distance, MissingHp, MpLeft }

public enum Stat { ActionPoints, MovementPoints, MaxHp, Push, Range }

public enum TriggerEvent
{
	Killed,

	/// <summary>A kill by a hit from the victim's back.</summary>
	KilledFromBehind,
	Teleported,
	Collided,
	Exploded,

	/// <summary>A spell is cast (before its hits).</summary>
	Cast,

	/// <summary>A rune strikes.</summary>
	Rune,
}

public enum TriggerAction
{
	GainAp,
	GainMp,
	PlaceRock,
	PushOn,

	/// <summary>Raises the turn's Mult.</summary>
	AddMult,

	/// <summary>Heals the hero.</summary>
	Heal,
}

public sealed record RelicEffect(
	EffectKind Kind,
	int Amount,
	IReadOnlyList<string> Tags,
	Per Per,
	Stat Stat,
	TriggerEvent Event,
	TriggerAction Do);

public sealed record RelicDef(string Id, string Name, string Text, IReadOnlyList<string> Zones, IReadOnlyList<RelicEffect> Effects, bool Rare = false);

/// <summary>A kind of reward: what a won fight offers, or what a pact gives.</summary>
public enum Reward
{
	None,

	/// <summary>A spell for the bar.</summary>
	Spell,

	/// <summary>A relic.</summary>
	Relic,

	/// <summary>An upgrade of a spell held.</summary>
	Upgrade,
}

/// <summary>
/// One fight's board: one string per row. <c>.</c> floor, <c>#</c> rock, <c>H</c> the hero, any enemy's glyph.
/// Enemies' HP is scaled by <see cref="HpPercent"/>; <see cref="Reward"/> is what winning it offers (none for the
/// last fight); <see cref="Par"/> overrides the rules' par if above 0.
/// </summary>
public sealed record TableauDef(string Id, IReadOnlyList<string> Layout, int HpPercent = 100, bool Boss = false, Reward Reward = Reward.None, int Par = 0);

/// <summary>The run's steps in order; each holds the doors (tableaux) the player picks the next fight from.</summary>
public sealed record RunDef(IReadOnlyList<IReadOnlyList<string>> Steps);

/// <summary>What a pack holds.</summary>
public enum PackKind
{
	/// <summary>Spells and relics.</summary>
	Any,
	Spell,
	Relic,
}

/// <summary>A pack sold in the shop: open it to pick one of <see cref="Size"/> spells or relics, or none.</summary>
/// <param name="Zone">Only items of this zone, or any zone if empty.</param>
public sealed record PackDef(string Id, string Name, int Price, PackKind Kind, string Zone, int Size, bool Rare);

/// <summary>
/// A pact: a sacrifice the shop offers, never forced. It costs HP, max HP or a harder next fight, and gives gold, a
/// relic or an upgrade (<see cref="Gain"/>: never a spell).
/// </summary>
public sealed record PactDef(string Id, string Name, int Hp, int MaxHp, int EnemyHp, int Gold, Reward Gain);

/// <summary>
/// How upgrades are offered: <see cref="Offers"/> of them, on different spells while there are enough. +Base gives
/// <see cref="BasePercent"/> % of the spell's Base (at least <see cref="BaseMin"/>); +1 use stops at
/// <see cref="MaxUses"/>, +1 range at <see cref="MaxRange"/>.
/// </summary>
public sealed record UpgradeRules(int Offers, int BaseMin, int BasePercent, int MaxUses, int MaxRange);

/// <summary>The economy between fights (prototype defaults, in <c>game/content/shop.json</c>).</summary>
/// <param name="LootSize">How many free offers a won fight gives.</param>
/// <param name="RareOdds">A shop's relic card is rare one time in this many.</param>
/// <param name="PactMaxHpFloor">A pact is offered only if it leaves at least this much max HP.</param>
public sealed record ShopDef(
	int GoldStart,
	int GoldPerFight,
	int GoldClean,
	int SpellPrice,
	int RelicPrice,
	int RarePrice,
	int RerollPrice,
	int RerollStep,
	int RestPrice,
	int RestHeal,
	int Cards,
	int LootSize,
	int RareOdds,
	int PactMaxHpFloor,
	UpgradeRules Upgrades,
	IReadOnlyList<PackDef> Packs,
	IReadOnlyList<PactDef> Pacts)
{
	public static readonly ShopDef None = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, new UpgradeRules(0, 0, 0, 0, 0), [], []);
}
