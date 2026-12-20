using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Rounds;

/// <summary>Something that happened in a round, in order. The game animates these; tests read them.</summary>
public abstract record RoundEvent;

public sealed record SpellCast(SpellDef Spell, Cell Cell) : RoundEvent;

public sealed record HeroMoved(Cell From, Cell To) : RoundEvent;

public sealed record TargetMoved(int TargetId, Cell From, Cell To, bool Pushed) : RoundEvent;

public sealed record TargetTurned(int TargetId, Direction Facing) : RoundEvent;

public enum HitKind { Spell, Impact }

/// <summary>A placement bonus added to a hit's Mult.</summary>
public enum Bonus { Behind, Aligned, Chain }

public sealed record MultBonus(Bonus Bonus, int Amount);

/// <summary>One damage instance: it scores <see cref="Base"/> × <see cref="Mult"/>.</summary>
public sealed record Hit(int TargetId, Cell Cell, HitKind Kind, int Base, int Mult, IReadOnlyList<MultBonus> Bonuses)
	: RoundEvent
{
	public int Score => Base * Mult;
}

public sealed record TargetDefeated(int TargetId, Cell Cell) : RoundEvent;

public sealed record TargetSpawned(int TargetId, Cell Cell) : RoundEvent;

public sealed record HeroStruck(int TargetId, int HeartsLeft) : RoundEvent;

public sealed record TurnStarted(int Turn) : RoundEvent;

public sealed record RoundEnded(RoundStatus Status, LossReason Reason) : RoundEvent;
