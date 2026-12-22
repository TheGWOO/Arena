using Godot;

namespace Arena.Game.View;

/// <summary>
/// The mock-up's effects: pop-ups, particles (dust, chips, rings), embers, the total's flames, the trauma shake and
/// the edge flash. Positions are on the 640×360 canvas, including the embers.
/// </summary>
sealed class Effects
{
	/// <summary>A label that rises and fades. Large numbers arrive oversize and settle to Size.</summary>
	public sealed record Pop(string Text, Color Color, float X, float Y, double T0, double Life, int Size, float Rise, Color? Back = null, bool Fly = false)
	{
		public static int PeakSize(int size) => size >= 30 ? size + 10 : size >= 20 ? size + 6 : size;

		public static float Width(string text, int size) =>
			Ui.Display.GetStringSize(text, HorizontalAlignment.Left, -1, PeakSize(size)).X + 8;

		public Rect2 Bounds()
		{
			var width = Width(Text, Size);
			var height = PeakSize(Size) + 4;
			return new Rect2(X - width / 2, Y - height / 2 - Rise, width, height + Rise);
		}
	}

	public sealed record Part(string Type, float X, float Y, float Vx, float Vy, float G, double T0, double Life, Color Col);

	public sealed record EmberP(float X, float Y, float Vx, float Vy, double T0, double Life, float Ph);

	public sealed record Flame(float X, float Y, float Vy, double T0, double Life);

	public sealed record EdgeFlash(Color Col, double T0, double Life);

	/// <summary>A spell's flight from the hero to its target (canvas points), straight or arcing <paramref name="Arc"/> canvas pixels high.</summary>
	public sealed record Streak(Vector2 From, Vector2 To, double T0, double Life, Color Col, float Arc);

	public List<Pop> Pops { get; } = [];
	public List<Part> Parts { get; } = [];
	public List<EmberP> Embers { get; } = [];
	public List<Flame> Flames { get; } = [];
	public List<Streak> Streaks { get; } = [];
	public EdgeFlash? Edge { get; set; }
	public float Trauma { get; private set; }

	static float Rnd(float a, float b) => a + Random.Shared.NextSingle() * (b - a);

	public void Shake(float t) => Trauma = Math.Min(1, Trauma + t);

	public void Decay(double ms) => Trauma = Math.Max(0, Trauma - (float)(ms / 1000 * 2));

	/// <summary>The shake offset in canvas pixels, snapped to whole stage pixels so the pixel grid never swims.</summary>
	public Vector2 ShakeOffset(double now)
	{
		var tr = Trauma * Trauma;
		var sx = 7 * tr * (MathF.Sin((float)(now * 0.071)) + MathF.Sin((float)(now * 0.113)) * 0.6f) / 1.6f;
		var sy = 7 * tr * (MathF.Sin((float)(now * 0.089) + 1) + MathF.Sin((float)(now * 0.131)) * 0.6f) / 1.6f;
		return new Vector2(MathF.Round(sx / Ui.PX) * Ui.PX, MathF.Round(sy / Ui.PX) * Ui.PX);
	}

	public void PopAt(float x, float y, string text, Color color, double now, int size = 10, float rise = 10, double life = 700, Color? back = null, bool fly = false) =>
		Pops.Add(new Pop(text, color, x, y, now, life, size, rise, back, fly));

	public void Dust(float x, float y, int n, Color col, double now)
	{
		for (var i = 0; i < n; i++)
		{
			var a = Rnd(0, Mathf.Tau);
			var s = Rnd(0.015f, 0.07f);
			Parts.Add(new Part("dust", x, y, MathF.Cos(a) * s, MathF.Sin(a) * s, 0, now, Rnd(300, 650), col));
		}
	}

	public void Chips(float x, float y, int n, Color col, double now)
	{
		for (var i = 0; i < n; i++)
		{
			var a = Rnd(0, Mathf.Tau);
			var s = Rnd(0.075f, 0.2f);
			Parts.Add(new Part("chip", x, y, MathF.Cos(a) * s, MathF.Sin(a) * s - 0.075f, 0.00045f, now, Rnd(350, 700), col));
		}
	}

	public void Ring(float x, float y, Color col, double now) => Parts.Add(new Part("ring", x, y, 0, 0, 0, now, 380, col));

	/// <summary>Embers rise from a point of the stage (640×360 pixels).</summary>
	public void EmberAt(float x, float y, int n, float spread, double now)
	{
		for (var i = 0; i < n; i++)
			Embers.Add(new EmberP(x + Rnd(-spread, spread), y + Rnd(-2, 2), Rnd(-0.004f, 0.004f), -Rnd(0.006f, 0.02f), now, Rnd(900, 2200), Rnd(0, 6)));
	}

	public void Flash(Color col, double life, double now) => Edge = new EdgeFlash(col, now, life);

	public void Fly(Vector2 from, Vector2 to, double ms, Color col, float arc, double now) => Streaks.Add(new Streak(from, to, now, ms, col, arc));

	/// <summary>The total burns: chunky flame pixels rise from its box, more and hotter as the chain heats.</summary>
	public void Burn(float rate, float x, float y, float w, float heat, double now)
	{
		var n = rate;
		while (n > 0)
		{
			if (Random.Shared.NextSingle() < n)
				Flames.Add(new Flame(Rnd(x + 6, x + w - 6), y + 3, -Rnd(0.02f, 0.05f) * (1 + heat), now, Rnd(250, 550)));
			n -= 1;
		}
	}

	public void Prune(double now)
	{
		Pops.RemoveAll(p => now - p.T0 > p.Life);
		Parts.RemoveAll(p => now - p.T0 > p.Life);
		Streaks.RemoveAll(s => now - s.T0 > s.Life + 80);
		Embers.RemoveAll(e => now - e.T0 > e.Life);
		Flames.RemoveAll(f => now - f.T0 > f.Life || now < f.T0);
	}

	public void Clear()
	{
		Pops.Clear();
		Parts.Clear();
		Streaks.Clear();
		Flames.Clear();
		Trauma = 0;
		Edge = null;
	}
}
