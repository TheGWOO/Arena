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

	/// <summary>The first new prey marked on collision. A death passing the mark is a separate effect.</summary>
	public StatusApplied? ImpactMark { get; init; }

	/// <summary>Incoming blast damage during the cast, before any healing and apart from voluntary HP costs.</summary>
	public int SelfDamage { get; init; }

	/// <summary>AP left after this action, including those earned during the cast.</summary>
	public int RemainingAp { get; init; }

	internal static CastPreview From(SpellDef spell, IReadOnlyList<FightEvent> events, int remainingAp)
	{
		var hits = events.OfType<Hit>().ToList();
		var first = hits.FirstOrDefault(h => h.Kind == HitKind.Spell);
		var blasts = new List<Cell>();
		foreach (var e in events)
		{
			if (e is SpellCast { Spell: { Effect: SpellEffect.Burst, Aim: Aim.Empty } } burst)
				blasts.Add(burst.Target);
			else if (e is RockBurst rock)
				blasts.Add(rock.Cell);
			else if (e is Exploded bomb)
				blasts.Add(bomb.Cell);
		}
		return new CastPreview(
			spell,
			first?.Base ?? spell.Base,
			first?.Mult ?? 1,
			events.OfType<HeroMoved>().LastOrDefault()?.To,
			hits.Select(h => new PreviewHit(h.UnitId, h.Cell, h.Kind, h.Figures, h.Protection) { Prey = h.Prey, Side = h.Side }).ToList(),
			events.OfType<UnitMoved>().Where(m => m.Pushed).ToList(),
			events.OfType<Impact>().ToList(),
			events.OfType<Placed>().ToList())
		{
			BlastCentres = blasts,
			Crossing = events.OfType<HeroMoved>().Any(m => m.Crossing),
			Ricochet = events.OfType<Ricochet>().FirstOrDefault(),
			ImpactMark = events.OfType<StatusApplied>().FirstOrDefault(e =>
				e is { Status: SpellStatus.Prey, RelicId: not null, PassedFrom: null }),
			SelfDamage = events.OfType<HeroHurt>().Sum(h => h.Amount),
			RemainingAp = remainingAp,
		};
	}
}
