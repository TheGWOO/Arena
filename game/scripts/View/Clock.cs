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
	double slowFrom, slowUntil;
	float slowRate = 1;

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
		// A skip can arrive in the middle of a peak. Its freeze and slow tail end with that order.
		if (Speed > 1)
			frozenUntil = slowUntil = 0;
		if (Frozen)
			return;
		// A slow-down (a peak hit's) runs the timeline slower, never a hurried one.
		var slow = Speed <= 1 && real >= slowFrom && real < slowUntil ? slowRate : 1;
		Now += seconds * 1000 * Speed * slow;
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

	/// <summary>
	/// Runs the timeline at <paramref name="rate"/> for <paramref name="ms"/> of real time, from the end of the current
	/// hit-stop: a peak's slow-down. A hurried timeline ignores it.
	/// </summary>
	public void Slow(double ms, float rate)
	{
		slowFrom = Math.Max(real, frozenUntil);
		slowUntil = slowFrom + ms;
		slowRate = rate;
	}

	/// <summary>Real milliseconds until the current hit-stop ends (0: none).</summary>
	public double FrozenFor => Math.Max(0, frozenUntil - real);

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
