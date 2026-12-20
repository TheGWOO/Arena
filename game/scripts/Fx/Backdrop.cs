using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The backdrop behind the whole screen (<c>shaders/backdrop.gdshader</c>): a slow dithered swirl that the flow's
/// moments stir. Put one full-screen, behind everything, mouse-transparent. Its moods are tweened like the kit's
/// moments, on the tween the flow gives (so a click hurries them too). Real time.
/// </summary>
[GlobalClass]
public sealed partial class Backdrop : ColorRect
{
	/// <summary>A mood: how fast it turns (radians a second), how much it twists, how much it lights up.</summary>
	public readonly record struct Mood(float Spin, float Twist, float Glow);

	/// <summary>During a fight: barely moving.</summary>
	public static readonly Mood Calm = new(0.15f, 0.012f, 0);
	/// <summary>A victory: it spins up and lights, in time with the music opening.</summary>
	public static readonly Mood Victory = new(2.6f, 0.06f, 1);
	/// <summary>Between two fights, while choosing: a gentle stir.</summary>
	public static readonly Mood Between = new(0.5f, 0.03f, 0.35f);
	/// <summary>The cut to a new tableau: drawn into a vortex while the tiles turn back.</summary>
	public static readonly Mood Vortex = new(5, 0.14f, 0.8f);

	[Export] public float Spin { get; set; } = Calm.Spin;
	[Export] public float Twist { get; set; } = Calm.Twist;
	[Export] public float Glow { get; set; } = Calm.Glow;

	ShaderMaterial shader = null!;
	float turn;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Color = Colors.White;
		shader = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/backdrop.gdshader") };
		Material = shader;
	}

	public override void _Process(double delta)
	{
		turn += Spin * (float)delta;
		shader.SetShaderParameter("size", Size);
		shader.SetShaderParameter("turn", turn);
		shader.SetShaderParameter("twist", Twist);
		shader.SetShaderParameter("glow", Glow);
	}

	/// <summary>The swirl's eye, in canvas pixels: the board's middle.</summary>
	public void Eye(Vector2 at) => shader.SetShaderParameter("eye", at);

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
