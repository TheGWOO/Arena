namespace Arena.Core.Content;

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

	/// <summary>A rock (a burst).</summary>
	Rock,

	/// <summary>The prey, wherever it stands in range.</summary>
	Prey,
}

/// <summary>A state a spell leaves on the enemies it hits (docs/design/pool.md §2).</summary>
public enum SpellStatus
{
	None,

	/// <summary>It becomes the prey, the only one: its spell hits get +<see cref="Rules.PreyMult"/> Mult.</summary>
	Prey,

	/// <summary>It takes no step in the next enemy phase.</summary>
	Slowed,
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

	/// <summary>Every bomb on the board explodes now, in the order they were laid.</summary>
	Detonate,

	/// <summary>The aimed rock bursts: it is gone, and an explosion strikes around its cell.</summary>
	Burst,

	/// <summary>Each enemy its strike hits heals the hero by <see cref="SpellDef.Amount"/> HP.</summary>
	Drain,

	/// <summary>Pay <see cref="SpellDef.Amount"/> HP, raise the turn's Mult by <see cref="SpellDef.Mult"/>.</summary>
	Rage,

	/// <summary>The hero leaps back to the cell where the turn began.</summary>
	Rewind,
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
	string Text,
	Rarity Rarity = Rarity.Common,
	int Mult = 0,
	SpellStatus Status = SpellStatus.None,
	bool Delay = false)
{
	/// <summary>Rare or above.</summary>
	public bool Rare => Rarity >= Rarity.Rare;

	/// <summary>Effects cast on the hero alone (range [0, 0], one cell).</summary>
	public static bool IsSelfEffect(SpellEffect effect) => effect is SpellEffect.Bleed or SpellEffect.Detonate or SpellEffect.Rage
		or SpellEffect.Rewind;

	/// <summary>Cast on the hero's own cell (range 0): an area around the hero, or a spell on the hero.</summary>
	public bool OnSelf => RangeMax == 0;

	/// <summary>No limit per turn: only the AP count.</summary>
	public bool Unlimited => Uses == 0;

	public bool IsArea => Area != Area.Cell;

	/// <summary>A cast that explicitly targets an occupant, including the hero.</summary>
	public bool TargetsOccupant => OnSelf || Aim is Aim.Unit or Aim.Prey;

	/// <summary>Range bonuses (relics, upgrades) reach it: it reaches 2 cells or more (docs/design/spells.md).</summary>
	public bool RangeBoostable => RangeMax >= 2;

	public int EffectiveRange(int bonus) => RangeMax + (RangeBoostable ? bonus : 0);

	public SpellDef WithRangeBonus(int bonus) =>
		RangeBoostable && bonus != 0 ? this with { RangeMax = EffectiveRange(bonus) } : this;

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
			if (Effect is SpellEffect.PlaceBomb or SpellEffect.Detonate or SpellEffect.Burst)
				figures.Add(Fights.Figure.Explosion);
			return figures;
		}
	}

	/// <summary>A melee spell strikes next to the hero: range 1, or an area around the hero.</summary>
	public bool IsMelee => RangeMax <= 1;

	/// <summary>Only a direct, single-target ranged hit can launch a return shot.</summary>
	public bool CanBounce => Base > 0 && !IsMelee && !IsArea && !Delay;

	/// <summary>Recul pushes on these hits. Native pushes and pulls keep their own distance.</summary>
	public bool TakesRecoil => Base > 0 && !IsMelee && Effect is SpellEffect.None or SpellEffect.Drain;

	/// <summary>The tags its hits carry, for modifiers (docs/design/mechanics.md, « Three shapes »).</summary>
	public HitTag HitTags => HitTag.Spell | (IsMelee ? HitTag.Melee : HitTag.Ranged)
		| (IsArea ? HitTag.Area : HitTag.Single) | (Area == Area.Line ? HitTag.Line : HitTag.None);
}

/// <summary>Conditions on one hit. A modifier requires every tag it names.</summary>
[Flags]
public enum HitTag
{
	None = 0,
	Melee = 1 << 0,
	Ranged = 1 << 1,
	Line = 1 << 2,
	Area = 1 << 3,
	Single = 1 << 4,
	Spell = 1 << 5,
	Collision = 1 << 6,
	Explosion = 1 << 7,
	Rune = 1 << 8,
	Back = 1 << 9,
	Far = 1 << 10,
	Prey = 1 << 11,
	Slowed = 1 << 12,
	Delayed = 1 << 13,
}

/// <summary>
/// An archetype: a zone of the synergy map, its name and its colour (<c>rrggbb</c>). It opens once the player has ended
/// <see cref="Unlock"/> runs (docs/design/pool.md, « Exposure »).
/// </summary>
public sealed record ArchetypeDef(string Id, string Name, string Colour, int Unlock = 0);

/// <summary>
/// A hero: a stat shape, a start bar and, maybe, a trait: a relic built in, which takes no slot and is never offered
/// (docs/design/pool.md §7).
/// </summary>
public sealed record HeroDef(string Id, string Name, int Hp, int ActionPoints, int MovementPoints, IReadOnlyList<string> Bar,
	RelicDef? Trait = null)
{
	/// <summary>One special attack per turn, if the hero has one.</summary>
	public EffectKind? Signature => Trait?.Effects is [{ Kind: EffectKind.Crossing or EffectKind.Ricochet } e] ? e.Kind : null;

	/// <summary>Whether this spell can deliver the hero's special attack, regardless of board position.</summary>
	public bool Supports(SpellDef spell) => Signature switch
	{
		EffectKind.Crossing => spell is { Base: > 0, IsArea: false, Delay: false, RangeMax: 1,
			Effect: SpellEffect.None or SpellEffect.Drain },
		EffectKind.Ricochet => spell.CanBounce,
		_ => false,
	};

	/// <summary>A pull keeps its setup role. A prey-only spell still needs a source of marks.</summary>
	public bool CanReturnUnmarked(SpellDef spell) => Signature == EffectKind.Ricochet && Supports(spell)
		&& spell.Effect != SpellEffect.Pull && spell.Aim != Aim.Prey;

	/// <summary>Is either route to the signature available on this bar, ignoring the current board?</summary>
	public bool CanUseSignature(IReadOnlyList<SpellDef> bar, Rules rules, int rangeBonus = 0, bool impactMark = false)
	{
		var needsDistance = Signature == EffectKind.Ricochet && !impactMark && !bar.Any(s => s.Status == SpellStatus.Prey);
		foreach (var spell in bar)
		{
			var attack = spell.WithRangeBonus(rangeBonus);
			var reach = attack.RangeMax * (attack.Pattern == Pattern.Diagonal ? 2 : 1);
			if (needsDistance ? CanReturnUnmarked(attack) && reach >= rules.FarDistance : Supports(attack))
				return true;
		}
		return false;
	}
}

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

	/// <summary>Rule: an explosion pushes its four orthogonal neighbours <see cref="RelicEffect.Amount"/> cells away.</summary>
	BlastPush,

	/// <summary>Rule: explosions never hurt the hero.</summary>
	BlastSafe,

	/// <summary>Rule: a ranged spell that only strikes pushes what it hits <see cref="RelicEffect.Amount"/> cells away.</summary>
	RangedPush,

	/// <summary>Rule: when the prey dies, the nearest enemy becomes the prey.</summary>
	PreyPasses,

	/// <summary>Rule: every hit on the prey counts as from its back.</summary>
	PreyExposed,

	/// <summary>Rule: the turn's Mult starts the next turn at <see cref="RelicEffect.Amount"/> % of where it ended.</summary>
	MultCarry,

	/// <summary>Rule: AP left unspent come back next turn, at most <see cref="RelicEffect.Amount"/>.</summary>
	ApCarry,

	/// <summary>Once per turn, aim past an adjacent enemy to hit it and step through.</summary>
	Crossing,

	/// <summary>Once per turn, bounce from prey to a neighbour or from a distant enemy to a visible back.</summary>
	Ricochet,

	/// <summary>A collision against a rock or crate spends the obstacle and adds its blast to the queue.</summary>
	ImpactBlast,

	/// <summary>The enemy driven into an obstacle becomes the prey before impact damage.</summary>
	ImpactMark,

	/// <summary>A prey killed by damage explodes once, even if it already carries powder.</summary>
	PreyBlast,
}

/// <summary>A stat a number can scale with.</summary>
public enum Per
{
	None,
	Distance,
	MissingHp,
	MpLeft,

	/// <summary>The enemies next to the hero.</summary>
	AdjacentEnemies,
}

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

	/// <summary>The prey is killed.</summary>
	KilledPrey,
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

/// <summary>When a growing effect grows: on a fight's event, on each fight won, or on each boss beaten.</summary>
public enum GrowOn { Event, Fight, Boss }

/// <summary>
/// How an effect grows while its relic is held, and keeps what it gained (docs/design/pool.md, « Growth »): its amount
/// gains <see cref="By"/> each time, a ×Mult as a +Base or +Mult.
/// </summary>
/// <param name="Event">The event counted, when <see cref="On"/> is <see cref="GrowOn.Event"/>.</param>
/// <param name="CloseAfter">After this many stacks, further growth requires a nearby kill.</param>
/// <param name="Radius">Maximum distance to the hero at the moment of death.</param>
public sealed record Growth(GrowOn On, TriggerEvent Event, int By, int CloseAfter = 0, int Radius = 0);

/// <param name="Grow">How this effect grows while held, if it does.</param>
public sealed record RelicEffect(
	EffectKind Kind,
	int Amount,
	HitTag Tags,
	Per Per,
	Stat Stat,
	TriggerEvent Event,
	TriggerAction Do,
	Growth? Grow = null)
{
	/// <summary>The amount after <paramref name="stacks"/> growths: <see cref="Growth.By"/> more each time.</summary>
	public int Grown(int stacks) =>
		Grow is null || stacks <= 0 ? Amount : (int)Math.Min(int.MaxValue, Amount + (long)Grow.By * stacks);
}

public sealed record RelicDef(string Id, string Name, string Text, IReadOnlyList<string> Zones, IReadOnlyList<RelicEffect> Effects, Rarity Rarity = Rarity.Common)
{
	/// <summary>Rare or above: earned at the hard doors and the bosses.</summary>
	public bool Rare => Rarity >= Rarity.Rare;

	/// <summary>Whether one of its effects grows while held.</summary>
	public bool Grows => Effects.Any(e => e.Grow is not null);
}
