using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Fights;

/// <summary>A unit a cast would hit, the figures that hit would form, and whether its guard would block it.</summary>
public sealed record PreviewHit(int UnitId, Cell Cell, HitKind Kind, IReadOnlyList<Figure> Figures, bool Blocked);

/// <summary>
/// What the player sees before a cast: geometry and figures, its first hit's Base and Mult. Never the damage, the
/// total or the kills (docs/design/mechanics.md). Enemies survive the preview's hits, breakable objects do not.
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

	public static CastPreview From(SpellDef spell, IReadOnlyList<FightEvent> events)
	{
		var hits = events.OfType<Hit>().ToList();
		var first = hits.FirstOrDefault(h => h.Kind == HitKind.Spell);
		var blasts = events.OfType<Exploded>().Select(e => e.Cell).ToList();
		if (spell.Effect == SpellEffect.Burst && events.FirstOrDefault() is SpellCast burst)
			blasts.Insert(0, burst.Target);
		return new CastPreview(
			spell,
			first?.Base ?? spell.Base,
			first?.Mult ?? 1,
			events.OfType<HeroMoved>().LastOrDefault()?.To,
			hits.Select(h => new PreviewHit(h.UnitId, h.Cell, h.Kind, h.Figures, h.Blocked)).ToList(),
			events.OfType<UnitMoved>().Where(m => m.Pushed).ToList(),
			events.OfType<Impact>().ToList(),
			events.OfType<Placed>().ToList())
		{
			BlastCentres = blasts,
		};
	}
}
