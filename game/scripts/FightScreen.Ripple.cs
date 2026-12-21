using Arena.Core.Grid;
using Godot;

namespace Arena.Game;

public sealed partial class FightScreen
{
	double rippleAt = double.NegativeInfinity;
	Vector2 origin, path;
	float span;
	bool hostile, radial;

	internal bool Prism => ScreenFx && !hostile && (span >= 2 || radial || Heat > .25f) && Clock.Now - rippleAt < 400;

	void SendRipple(Cell from, Cell target, bool enemy = false)
	{
		rippleAt = Clock.Now;
		origin = new Vector2(from.X, from.Y);
		path = new Vector2(target.X, target.Y) - origin;
		span = path.Length();
		path = path.Normalized();
		hostile = enemy;
		radial = !enemy && castSpell?.Area is Core.Content.Area.Circle or Core.Content.Area.Cross;
	}

	static float Beat(float t, float width) => MathF.Abs(t) >= width ? 0f : .5f + .5f * MathF.Cos(MathF.PI * t / width);

	/// <summary>Presentation only. The input plane never bounces with the tile.</summary>
	internal float FloorHeight(int x, int y)
	{
		var (lift, _) = TileBreath(x, y);
		if (Press.Ok && Press.Cell == new Cell(x, y))
			lift -= 1.5f * Beat((float)(Clock.Real - Press.At - 36), 70);
		float t = (float)(Clock.Now - rippleAt);
		if (t > 450 || t < 0) return lift;
		Vector2 rel = new Vector2(x, y) - origin;
		if (rel == Vector2.Zero) return lift - 3 * Beat(t - 55, 55) + Beat(t - 130, 55);
		float at = rel.Dot(path);
		float dist = (rel - path * span).Length();
		float strength = span == 0 || at < 0 || at > span + .05f ? 0 : Mathf.Clamp(1.25f - MathF.Abs(rel.Cross(path)) * 1.6f, 0, 1);
		float delay = 52 + 110 * at / Math.Max(span, 1);
		if (radial && strength < .4f && dist <= 1.45f)
		{
			strength = .84f;
			delay = (span == 0 ? 52 : 140) + 44 * dist;
		}
		float u = t - delay;
		return lift + strength * (hostile ? .46f : 1f) * (7.5f * Beat(u, 67) - 1.6f * Beat(u - 87, 38) + .55f * Beat(u - 144, 38));
	}
}
