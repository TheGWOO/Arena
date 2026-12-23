using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>A unit a cast would hit, its figures and any protection applied to its Base.</summary>
public sealed record PreviewHit(int UnitId, Cell Cell, HitKind Kind, IReadOnlyList<Figure> Figures, Protection Protection)
{
	public bool Prey { get; init; }
	public AttackSide? Side { get; init; }
}

/// <summary>
/// What the player sees before a cast: geometry and figures, its first hit's Base and Mult. Never the damage, the
/// total or the kills (docs/design/mechanics.md). Movement, rebounds and explosions use the real cast order.
/// </summary>
public sealed record CastPreview(
	SpellDef Spell,
	long Base,
	long FirstMult,
	Cell? HeroTo,
	IReadOnlyList<PreviewHit> Hits,
	IReadOnlyList<UnitMoved> Pushes,
	IReadOnlyList<Impact> Impacts,
	IReadOnlyList<Placed> Placed)
{
	/// <summary>Where the cast sets off explosions, including a moving barrel's final cell and chained blasts.</summary>
	public IReadOnlyList<Cell> BlastCentres { get; init; } = [];

	public bool Crossing { get; init; }
	public Ricochet? Ricochet { get; init; }
	public RingShot? ThroughRing { get; init; }

	/// <summary>The first new prey marked on collision. A death passing the mark is a separate effect.</summary>
	public StatusApplied? ImpactMark { get; init; }

	/// <summary>Incoming blast damage during the cast, before any healing and apart from voluntary HP costs.</summary>
	public int SelfDamage { get; init; }

	/// <summary>AP left after this action, including those earned during the cast.</summary>
	public int RemainingAp { get; init; }

	/// <summary>Net HP lost if the hero ends the turn after moving with this spell. Zero without a landing.</summary>
	public int LandingDanger { get; init; }

	IReadOnlyList<MultRaised> Raises { get; init; } = [];

	/// <summary>The first increase due to this figure alone, including any rule changing its value.</summary>
	public long FigureGain(Figure figure)
	{
		foreach (var raise in Raises)
			if (raise.Source == figure)
				return raise.By;
		return 0;
	}

	internal static CastPreview From(SpellDef spell, IReadOnlyList<FightEvent> events, int remainingAp, int landingDanger)
	{
		var hits = new List<PreviewHit>();
		var raises = new List<MultRaised>();
		var pushes = new List<UnitMoved>();
		var impacts = new List<Impact>();
		var placed = new List<Placed>();
		var blasts = new List<Cell>();
		Hit? first = null;
		HeroMoved? move = null;
		Ricochet? bounce = null;
		RingShot? through = null;
		StatusApplied? mark = null;
		var selfDamage = 0;
		foreach (var e in events)
		{
			switch (e)
			{
				case Hit h:
					if (h.Kind == HitKind.Spell)
						first ??= h;
					hits.Add(new PreviewHit(h.UnitId, h.Cell, h.Kind, h.Figures, h.Protection) { Prey = h.Prey, Side = h.Side });
					break;
				case MultRaised { Source: not Figure.Modifier } raise: raises.Add(raise); break;
				case HeroMoved m: move = m; break;
				case UnitMoved { Pushed: true } push: pushes.Add(push); break;
				case Impact impact: impacts.Add(impact); break;
				case Placed item: placed.Add(item); break;
				case Ricochet shot: bounce ??= shot; break;
				case RingShot route: through = route; break;
				case StatusApplied { Status: SpellStatus.Prey, RelicId: not null, PassedFrom: null } prey: mark ??= prey; break;
				case HeroHurt hurt: selfDamage += hurt.Amount; break;
				case SpellCast { Spell: { Effect: SpellEffect.Burst, Aim: Aim.Empty } } burst: blasts.Add(burst.Target); break;
				case RockBurst rock: blasts.Add(rock.Cell); break;
				case Exploded bomb: blasts.Add(bomb.Cell); break;
			}
		}

		return new CastPreview(spell, first?.Base ?? spell.Base, first?.Mult ?? 1, move?.To, hits, pushes, impacts, placed)
		{
			Raises = raises,
			BlastCentres = blasts,
			Crossing = move?.Crossing == true,
			Ricochet = bounce,
			ThroughRing = through,
			ImpactMark = mark,
			SelfDamage = selfDamage,
			RemainingAp = remainingAp,
			LandingDanger = landingDanger,
		};
	}
}
