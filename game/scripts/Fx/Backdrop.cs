using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// Stirs the arena's smoke (<c>shaders/swirl.gdshader</c>, the stage's backdrop, whose <c>t</c> and <c>heat</c> the
/// fight drives) for the flow's moments: an extra turn, a spiral twist, a glow at its eye, the antechamber's warmth and
/// lamp between two fights, and a pan as the world slides past. Add one to the tree, give it the smoke's material, and
/// tween its moods on the flow's tween (so a click hurries them too). Real time.
/// </summary>
[GlobalClass]
public sealed partial class Backdrop : Node
{
	/// <summary>
	/// A mood: how fast it turns (radians a second), how much it twists, how much it lights up, how warm it is (0 the
	/// fight's plum, 1 the antechamber's umber) and how bright the antechamber's lamp is.
	/// </summary>
	public readonly record struct Mood(float Spin, float Twist, float Glow, float Warm = 0, float Lamp = 0);

	/// <summary>During a fight: the smoke as the fight drives it.</summary>
	public static readonly Mood Calm = new(0, 0, 0);
	/// <summary>A victory: it spins up and lights, in time with the music opening.</summary>
	public static readonly Mood Victory = new(2.4f, 0.9f, 0.3f);
	/// <summary>Between two fights, in the antechamber: a gentle stir, warm, lamp-lit.</summary>
	public static readonly Mood Between = new(0.4f, 0.4f, 0.1f, 1, 1);
	/// <summary>The cut to a new tableau: drawn into a vortex while the next arena arrives, cooling.</summary>
	public static readonly Mood Vortex = new(5, 2.2f, 0.25f);

	[Export] public float Spin { get; set; }
	[Export] public float Twist { get; set; }
	[Export] public float Glow { get; set; }
	[Export] public float Warm { get; set; }
	[Export] public float Lamp { get; set; }
	/// <summary>How far the smoke has panned, in the stage's pixels (it only grows: the world moves on to the right).</summary>
	[Export] public float Pan { get; set; }

	/// <summary>The smoke's material.</summary>
	public ShaderMaterial? Smoke { get; set; }

	float turn;

	public override void _Ready()
	{
		// The shell has smoke too. Only the run looks out on the stands and visits the counter.
		if (GetParent() is FightScreen screen)
			screen.GetNode<Smoke>("Smoke").AddChild(new Scenery { Screen = screen });
	}

	public override void _Process(double delta)
	{
		turn += Spin * (float)delta;
		if (Smoke == null)
			return;
		Smoke.SetShaderParameter("turn", turn);
		Smoke.SetShaderParameter("twist", Twist);
		Smoke.SetShaderParameter("glow", Glow);
		Smoke.SetShaderParameter("warm", Warm);
		Smoke.SetShaderParameter("lamp", Lamp);
		Smoke.SetShaderParameter("pan", Pan);
	}

	/// <summary>
	/// Eases to <paramref name="mood"/> over <paramref name="ms"/>, after <paramref name="delayMs"/>. The lamp lights a
	/// little after the warmth (<see cref="Kit.LampDelayMs"/>), and goes out quicker.
	/// </summary>
	public void To(Tween t, Mood mood, int ms, int delayMs = 0)
	{
		var time = ms / 1000.0;
		var delay = delayMs / 1000.0;
		Ease(t.TweenProperty(this, "Spin", mood.Spin, time).SetDelay(delay));
		Ease(t.TweenProperty(this, "Twist", mood.Twist, time).SetDelay(delay));
		Ease(t.TweenProperty(this, "Glow", mood.Glow, time).SetDelay(delay));
		Ease(t.TweenProperty(this, "Warm", mood.Warm, time).SetDelay(delay));
		var lighting = mood.Lamp > Lamp;
		Ease(t.TweenProperty(this, "Lamp", mood.Lamp, lighting ? Kit.LampMs / 1000.0 : time * 0.6)
			.SetDelay(delay + (lighting ? Kit.LampDelayMs / 1000.0 : 0)));
	}

	/// <summary>Pans the smoke by <paramref name="pixels"/> (the stage's) over <paramref name="ms"/>: the parallax of a slide.</summary>
	public void PanBy(Tween t, float pixels, int ms) =>
		Ease(t.TweenProperty(this, "Pan", Pan + pixels, ms / 1000.0));

	static void Ease(PropertyTweener p) => p.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
}
