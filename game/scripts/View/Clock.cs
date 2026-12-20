namespace Arena.Game.View;

/// <summary>
/// The presentation's time, in milliseconds: it runs faster when the player holds a button, and stops during a
/// hit-stop, which freezes the cast's timeline but never input or the interface (art direction, 3.5).
/// </summary>
sealed class Clock
{
	sealed record Tween(Action<float> Set, float From, float To, double Start, double Duration, Func<float, float> Ease);

	readonly List<Tween> tweens = [];
	readonly List<(double At, TaskCompletionSource Done)> waits = [];
	double real;
	double frozenUntil;

	public double Now { get; private set; }

	/// <summary>Real time, which never freezes: for idle life and the interface.</summary>
	public double Real => real;

	public float Speed { get; set; } = 1;

	public bool Frozen => real < frozenUntil;

	public static float Out(float p) => 1 - MathF.Pow(1 - p, 3);

	public static float In(float p) => p * p * p;

	public static float Linear(float p) => p;

	public static float OutBack(float p)
	{
		const float c1 = 1.70158f, c3 = c1 + 1;
		return 1 + c3 * MathF.Pow(p - 1, 3) + c1 * MathF.Pow(p - 1, 2);
	}

	public void Update(double seconds)
	{
		real += seconds * 1000;
		if (Frozen)
			return;
		Now += seconds * 1000 * Speed;
		for (var i = tweens.Count - 1; i >= 0; i--)
		{
			var t = tweens[i];
			var p = (float)Math.Clamp((Now - t.Start) / t.Duration, 0, 1);
			t.Set(t.From + (t.To - t.From) * t.Ease(p));
			if (p >= 1)
				tweens.RemoveAt(i);
		}
		for (var i = waits.Count - 1; i >= 0; i--)
		{
			if (Now < waits[i].At)
				continue;
			var done = waits[i].Done;
			waits.RemoveAt(i);
			done.TrySetResult();
		}
	}

	public void HitStop(double ms) => frozenUntil = Math.Max(frozenUntil, real + ms / Math.Max(1, Speed));

	public Task Wait(double ms)
	{
		var done = new TaskCompletionSource();
		waits.Add((Now + ms, done));
		return done.Task;
	}

	public void Animate(Action<float> set, float from, float to, double ms, Func<float, float>? ease = null)
	{
		set(from);
		tweens.Add(new Tween(set, from, to, Now, Math.Max(1, ms), ease ?? Out));
	}

	/// <summary>Ends every animation at once, at its last value (used after a skip).</summary>
	public void Finish()
	{
		foreach (var t in tweens)
			t.Set(t.To);
		tweens.Clear();
	}
}
