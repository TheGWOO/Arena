using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A rare or a legendary card in flight (Kit.Pick): a trail of its tier's light behind it, added to what is under it,
/// then a burst where it lands, as its new home catches it: a flash and a ring, gold for a rare, through the hues for a
/// legendary. Lives on the card's layer and frees itself; the pick's tween is the trail's clock, the burst has its own
/// (it outlives the pick by <see cref="BurstMs"/> and holds nothing). See graphic-grammar.md, "Rarity".
/// </summary>
public sealed partial class Catch : Node2D
{
	/// <summary>How long the burst at the landing lasts, ms.</summary>
	public const int BurstMs = 320;

	/// <summary>How long a place of the card stays in its trail, s.</summary>
	const double Life = 0.14;

	readonly List<(Vector2 At, double Time)> points = [];
	Tactile.Tier tier;
	double clock;
	float burst = -1;
	Vector2 at;

	/// <summary>A trail on <paramref name="layer"/>, under <paramref name="card"/>, for a card of <paramref name="tier"/>.</summary>
	public static Catch Trail(CanvasItem layer, Control card, Tactile.Tier tier)
	{
		var c = new Catch { tier = tier, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
		layer.AddChild(c);
		if (card.GetParent() == layer)
			layer.MoveChild(c, card.GetIndex());
		return c;
	}

	/// <summary>The card is at <paramref name="p"/> (the layer's coordinates), <paramref name="k"/> of its flight.</summary>
	public void Follow(Vector2 p, float k)
	{
		points.Add((p, clock));
		QueueRedraw();
	}

	/// <summary>The card lands at <paramref name="p"/>: the trail fades and the burst plays there.</summary>
	public void Land(Vector2 p)
	{
		at = p;
		burst = 0;
		var t = CreateTween();
		t.TweenMethod(Callable.From((float b) =>
		{
			burst = b;
			QueueRedraw();
		}), 0f, 1f, BurstMs / 1000.0);
		t.Finished += QueueFree;
	}

	public override void _Process(double delta)
	{
		clock += delta;
		points.RemoveAll(p => clock - p.Time > Life);
		QueueRedraw();
		// a pick that never lands (no target) lets its trail go
		if (burst < 0 && clock > 0.6)
			QueueFree();
	}

	Color Tone(float along) => tier == Tactile.Tier.Legendary
		? Color.FromHsv((float)((clock * 0.6 + along * 0.5) % 1.0), 0.55f, 1f)
		: Tactile.TierColour(tier);

	public override void _Draw()
	{
		// the trail: thick and bright where the card just was, thinning and fading with its age
		for (var i = 1; i < points.Count; i++)
		{
			var fresh = 1 - (float)((clock - points[i].Time) / Life);
			var c = Tone(i * 0.15f) with { A = 0.8f * fresh };
			DrawLine(points[i - 1].At, points[i].At, c, 1 + 7 * fresh);
		}
		if (burst < 0)
			return;
		// the catch: a flash that shrinks, a ring that runs out, four short rays
		var tone = Tone(burst);
		var fade = 1 - burst;
		DrawCircle(at, 10 * (1 - burst * 0.6f), Colors.White with { A = 0.7f * fade * fade });
		DrawArc(at, 6 + 22 * burst, 0, Mathf.Tau, 32, tone with { A = 0.9f * fade }, 2 + 2 * fade);
		var ray = (tier == Tactile.Tier.Legendary ? 26 : 16) * (0.4f + burst);
		for (var j = 0; j < 4; j++)
		{
			var dir = Vector2.Right.Rotated(j * Mathf.Pi / 2 + Mathf.Pi / 4 * (tier == Tactile.Tier.Legendary ? burst : 0));
			DrawLine(at + dir * ray * 0.3f, at + dir * ray, tone with { A = fade }, 2);
		}
	}
}
