using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// Stirs the arena's smoke (<c>shaders/swirl.gdshader</c>, the stage's backdrop, whose <c>t</c> and <c>heat</c> the
/// fight drives) for the flow's moments: an extra turn, a spiral twist, a glow at its eye. Add one to the tree, give
/// it the smoke's material, and tween its moods on the flow's tween (so a click hurries them too). Real time.
/// </summary>
[GlobalClass]
public sealed partial class Backdrop : Node
{
	/// <summary>A mood: how fast it turns (radians a second), how much it twists, how much it lights up.</summary>
	public readonly record struct Mood(float Spin, float Twist, float Glow);

	/// <summary>During a fight: the smoke as the fight drives it.</summary>
	public static readonly Mood Calm = new(0, 0, 0);
	/// <summary>A victory: it spins up and lights, in time with the music opening.</summary>
	public static readonly Mood Victory = new(2.4f, 0.9f, 0.3f);
	/// <summary>Between two fights, while choosing: a gentle stir.</summary>
	public static readonly Mood Between = new(0.4f, 0.4f, 0.1f);
	/// <summary>The cut to a new tableau: drawn into a vortex while the tiles turn back.</summary>
	public static readonly Mood Vortex = new(5, 2.2f, 0.25f);

	[Export] public float Spin { get; set; }
	[Export] public float Twist { get; set; }
	[Export] public float Glow { get; set; }

	/// <summary>The smoke's material.</summary>
	public ShaderMaterial? Smoke { get; set; }

	float turn;

	public override void _Process(double delta)
	{
		turn += Spin * (float)delta;
		if (Smoke == null)
			return;
		Smoke.SetShaderParameter("turn", turn);
		Smoke.SetShaderParameter("twist", Twist);
		Smoke.SetShaderParameter("glow", Glow);
	}

	/// <summary>Eases to <paramref name="mood"/> over <paramref name="ms"/>, after <paramref name="delayMs"/>.</summary>
	public void To(Tween t, Mood mood, int ms, int delayMs = 0)
	{
		var time = ms / 1000.0;
		var delay = delayMs / 1000.0;
		t.TweenProperty(this, "Spin", mood.Spin, time).SetDelay(delay).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		t.TweenProperty(this, "Twist", mood.Twist, time).SetDelay(delay).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		t.TweenProperty(this, "Glow", mood.Glow, time).SetDelay(delay).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
	}
}
