using Godot;

namespace Arena.Game.View;

/// <summary>
/// Where a tooltip and its definitions stand: the one rule for every source (docs/design/flow.md, "Tooltips"). The
/// block (the tooltip, its definitions beside it or under it) stands beside the hovered thing, on the screen, over
/// neither the thing nor its neighbours (the other choices of a screen, a bar's other slots). The sides are tried in
/// order: right, left, below, above the thing (beside it top-, bottom- then centre-aligned; over or under it centred,
/// then left-, then right-aligned), then beside the whole group; the first that fits wins, else the one
/// that covers least, never the thing itself where any side spares it.
/// </summary>
static class TipPlace
{
	/// <summary>Between the thing and the block, and between the tooltip and its definitions.</summary>
	public const float Gap = 4, Inner = 2;

	public readonly record struct Placed(Rect2 Tip, Rect2 Defs, float Covered);

	public static Placed Place(Rect2 anchor, Vector2 tip, Vector2 defs, Rect2 bounds, IReadOnlyList<Rect2> neighbours)
	{
		var group = neighbours.Aggregate(anchor, (a, r) => a.Merge(r));
		Placed? best = null;
		foreach (var around in new[] { anchor, group })
		{
			foreach (var side in Sides)
			{
				foreach (var align in Aligns)
				{
					foreach (var under in new[] { false, true })
					{
						var placed = Try(around, side, align, under, tip, defs, bounds, anchor, neighbours);
						if (placed.Covered == 0)
							return placed;
						if (best is null || placed.Covered < best.Value.Covered)
							best = placed;
					}
				}
			}
		}
		return best!.Value;
	}

	enum Side { Right, Left, Below, Above }

	static readonly Side[] Sides = [Side.Right, Side.Left, Side.Below, Side.Above];

	/// <summary>Along the side: its start (top, or left), its end, its middle.</summary>
	enum Align { Start, End, Middle }

	static readonly Align[] Aligns = [Align.Start, Align.End, Align.Middle];

	static Placed Try(Rect2 around, Side side, Align align, bool under, Vector2 tip, Vector2 defs, Rect2 bounds, Rect2 anchor, IReadOnlyList<Rect2> neighbours)
	{
		var none = defs == Vector2.Zero;
		// The block's size, its definitions under the tooltip or beside it.
		var block = none ? tip
			: under ? new Vector2(Math.Max(tip.X, defs.X), tip.Y + Inner + defs.Y)
			: new Vector2(tip.X + Inner + defs.X, Math.Max(tip.Y, defs.Y));
		// Beside: top-aligned, bottom-aligned or centred; over or under: centred, left- or right-aligned.
		float Along(float start, float length, float size) => align switch
		{
			Align.Start => start,
			Align.End => start + length - size,
			_ => start + (length - size) / 2,
		};
		var vertical = side is Side.Right or Side.Left;
		var y = Along(around.Position.Y, around.Size.Y, block.Y);
		// over or under, the middle comes first: the first try is centred, the last left-aligned
		var x = Along(around.Position.X, around.Size.X, block.X);
		if (!vertical && align != Align.End)
			x = align == Align.Start ? around.GetCenter().X - block.X / 2 : around.Position.X;
		var at = side switch
		{
			Side.Right => new Vector2(around.End.X + Gap, y),
			Side.Left => new Vector2(around.Position.X - Gap - block.X, y),
			Side.Below => new Vector2(x, around.End.Y + Gap),
			_ => new Vector2(x, around.Position.Y - Gap - block.Y),
		};
		// Along the side, slid onto the screen; across it, a block that doesn't fit leaves the screen and loses.
		var slid = vertical
			? new Vector2(at.X, Slide(at.Y, block.Y, bounds.Position.Y, bounds.End.Y))
			: new Vector2(Slide(at.X, block.X, bounds.Position.X, bounds.End.X), at.Y);
		slid = slid.Round();
		// The definitions away from the thing: on the left side, they stand left of the tooltip.
		var tipAt = !none && !under && side == Side.Left ? slid + new Vector2(defs.X + Inner, 0) : slid;
		var defsAt = none ? tipAt
			: under ? tipAt + new Vector2(0, tip.Y + Inner)
			: side == Side.Left ? slid : tipAt + new Vector2(tip.X + Inner, 0);
		var tipRect = new Rect2(tipAt, tip);
		var defsRect = new Rect2(defsAt, none ? Vector2.Zero : defs);
		return new Placed(tipRect, defsRect, Cost(tipRect, defsRect, bounds, anchor, neighbours));
	}

	static float Slide(float at, float size, float min, float max) => size > max - min ? min : Math.Clamp(at, min, max - size);

	/// <summary>What a placement covers: off the screen, the thing (worst), its neighbours.</summary>
	static float Cost(Rect2 tip, Rect2 defs, Rect2 bounds, Rect2 anchor, IReadOnlyList<Rect2> neighbours)
	{
		var cost = 0f;
		foreach (var r in new[] { tip, defs })
		{
			if (r.Size == Vector2.Zero)
				continue;
			cost += 1000 * (r.Area - Overlap(r, bounds));
			cost += 100 * Overlap(r, anchor);
			cost += neighbours.Sum(n => Overlap(r, n));
		}
		return cost;
	}

	public static float Overlap(Rect2 a, Rect2 b) => a.Intersection(b) is var i && i.Size.X > 0 && i.Size.Y > 0 ? i.Area : 0;
}
