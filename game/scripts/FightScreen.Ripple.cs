using Arena.Core.Grid;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

public sealed partial class FightScreen
{
	double rippleAt = double.NegativeInfinity;
	Vector2 origin, path;
	float span;
	float rippleRelease;
	int rippleFlight;
	bool hostile, radial;

	// The guarded pose holds the blade high. Its tip stays to one side of the face.
	internal bool HighGuard => !hostile && rippleFlight > 0 && path.Y < -.7f;
	internal static Vector2 GuardTip(UnitView u) =>
		Stage.ContactPoint(u) + new Vector2(u.LookLeft ? -14 : 14, -24);

	internal float LaunchBeat => !ScreenFx || hostile || rippleFlight == 0 ? 0
		: Beat((float)(Clock.Now - rippleAt) - rippleRelease, WindupMs);

	internal bool Prism => ScreenFx && !hostile && (span >= 2 || radial || Heat > .25f) && Clock.Now - rippleAt < 400;

	void SendRipple(Cell from, Cell target, Core.Content.SpellDef? spell, int flight = 0)
	{
		rippleAt = Clock.Now;
		rippleRelease = WindupMs;
		rippleFlight = flight;
		origin = new Vector2(from.X, from.Y);
		path = new Vector2(target.X, target.Y) - origin;
		span = path.Length();
		path = path.Normalized();
		hostile = spell is null;
		radial = spell?.Area is Core.Content.Area.Circle or Core.Content.Area.Cross;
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
		float fraction = at / Math.Max(span, 1);
		float delay = rippleFlight > 0 ? rippleRelease + rippleFlight * fraction : 52 + 110 * fraction;
		if (radial && strength < .4f && dist <= 1.45f)
		{
			strength = .84f;
			delay = rippleFlight > 0 ? rippleRelease + rippleFlight + 22 * dist : (span == 0 ? 52 : 140) + 44 * dist;
		}
		float u = t - delay;
		// A sharp leading edge under the shot, then the ordinary settling motion behind it.
		float width = rippleFlight > 0 && u < 0 ? 36 : 67;
		return lift + strength * (hostile ? .46f : 1f) * (7.5f * Beat(u, width) - 1.6f * Beat(u - 87, 38) + .55f * Beat(u - 144, 38));
	}
}
