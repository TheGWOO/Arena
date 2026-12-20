using Godot;

namespace Arena.Game.View;

/// <summary>A number or a glyph that pops on the full-resolution layer, rises a little and fades.</summary>
sealed record Pop(string? Text, string? Glyph, Color Color, Vector2 At, double Start, double Life, float Size, float Rise);

/// <summary>A pixel of dust, a chip or a ring on the stage, in stage pixels.</summary>
sealed record Particle(string Kind, Vector2 At, Vector2 Velocity, float Gravity, double Start, double Life, Color Color);

/// <summary>An ember rising from a brazier or a defeat.</summary>
sealed record Ember(Vector2 At, Vector2 Velocity, double Start, double Life, float Phase);

sealed class Effects
{
	readonly RandomNumberGenerator rng = new();

	public List<Pop> Pops { get; } = [];
	public List<Particle> Particles { get; } = [];
	public List<Ember> Embers { get; } = [];

	/// <summary>Trauma for the board's shake: rises with impacts, decays about 2 per second.</summary>
	public float Trauma { get; private set; }

	public (Color Color, double Start, double Life)? Edge { get; private set; }

	public float R(float a, float b) => rng.RandfRange(a, b);

	public void Shake(float amount) => Trauma = Math.Min(1, Trauma + amount);

	public void FlashEdge(Color color, double now, double life) => Edge = (color, now, life);

	public void Decay(double seconds) => Trauma = Math.Max(0, Trauma - (float)seconds * 2);

	/// <summary>The board's offset this frame, in whole stage pixels so the pixel grid never swims.</summary>
	public Vector2 ShakeOffset()
	{
		var m = Trauma * Trauma * 14 / Layout.Scale;
		return new Vector2(MathF.Round(R(-1, 1) * m), MathF.Round(R(-1, 1) * m));
	}

	public void Number(Vector2 at, string text, Color color, double now, float size, double life = 700, float rise = 22) =>
		Pops.Add(new Pop(text, null, color, at, now, life, size, rise));

	public void Glyph(Vector2 at, string glyph, Color color, double now, float size = 5) =>
		Pops.Add(new Pop(null, glyph, color, at, now, 800, size, 18));

	public void Dust(Vector2 at, int n, Color color, double now)
	{
		for (var i = 0; i < n; i++)
		{
			var a = R(0, Mathf.Tau);
			var s = R(0.008f, 0.035f);
			Particles.Add(new Particle("dust", at, new Vector2(MathF.Cos(a), MathF.Sin(a)) * s, 0, now, R(300, 650), color));
		}
	}

	public void Chips(Vector2 at, int n, Color color, double now)
	{
		for (var i = 0; i < n; i++)
		{
			var a = R(0, Mathf.Tau);
			var s = R(0.04f, 0.1f);
			Particles.Add(new Particle("chip", at, new Vector2(MathF.Cos(a) * s, MathF.Sin(a) * s - 0.04f), 0.00022f, now, R(350, 700), color));
		}
	}

	public void Ring(Vector2 at, Color color, double now) =>
		Particles.Add(new Particle("ring", at, Vector2.Zero, 0, now, 380, color));

	public void EmbersAt(Vector2 at, int n, float spread, double now)
	{
		for (var i = 0; i < n; i++)
		{
			Embers.Add(new Ember(at + new Vector2(R(-spread, spread), R(-2, 2)),
				new Vector2(R(-0.004f, 0.004f), -R(0.006f, 0.02f)), now, R(900, 2200), R(0, 6)));
		}
	}

	public void Prune(double now, double real)
	{
		Pops.RemoveAll(p => now - p.Start > p.Life);
		Particles.RemoveAll(p => now - p.Start > p.Life);
		Embers.RemoveAll(e => real - e.Start > e.Life);
	}
}
