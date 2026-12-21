using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// A card's rarity at the screen's scale, around the card as it is dealt between two fights; the card itself is its
/// plate's (<see cref="Tactile"/>). The higher the tier, the further it goes (docs/design/feel.md, "Rarity's moment"):
/// an uncommon card lands with a flash and a few sparks; from the rare tier on, the room darkens around its place and light
/// gathers there before it comes, a ring and more sparks as it lands, an aura stays behind it; the legendary's rays turn
/// behind it. The timeline is the flow's (<see cref="Flow.Deal"/>), so a click hurries it; nothing waits on it.
/// This node is the layer under the cards (the dark, then the light, added); <see cref="Front"/> the one over them.
/// </summary>
sealed partial class RarityFx : Control
{
	/// <summary>The tiers this layer knows: common 0, uncommon 1, rare 2, legendary 3 (the core's <c>Rarity</c>).</summary>
	public const int Top = 3;

	/// <summary>Ms the card waits before it comes: the charge, by tier.</summary>
	static readonly int[] HoldMs = [0, 0, 170, 380];

	/// <summary>Ms the landing lasts (flash, ring, sparks), by tier.</summary>
	static readonly int[] BurstMs = [0, 420, 650, 900];

	/// <summary>How dark the room gets around the card's place during the charge, by tier.</summary>
	static readonly float[] Dark = [0, 0, 0.3f, 0.5f];

	/// <summary>Sparks as it lands, motes during the charge, by tier.</summary>
	static readonly int[] Sparks = [0, 10, 20, 34], Motes = [0, 0, 10, 18];

	/// <summary>The aura's light behind the card at rest, by tier.</summary>
	static readonly float[] Aura = [0, 0, 0.22f, 0.34f];

	static readonly Texture2D Spot = Radial([0, 1], [Colors.White, new Color(1, 1, 1, 0)]);

	/// <summary>The room's dark with a hole: clear within a tenth of its size, full at a third.</summary>
	static readonly Texture2D Hole = Radial([0, 0.09f, 0.34f], [new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), Colors.Black]);

	const float HoleSize = 1800;

	sealed class Moment(Control card, Vector2 at, int tier, int seed)
	{
		public readonly Control Card = card;
		public readonly Vector2 At = at;
		public readonly int Tier = tier, Seed = seed;

		/// <summary>Ms since its start (its card's own start in the deal).</summary>
		public float Ms;

		/// <summary>1 while its card stays on offer, down to 0 once taken or gone.</summary>
		public float Here = 1;

		public bool Played;
	}

	readonly List<Moment> moments = [];
	readonly Control light = new() { MouseFilter = MouseFilterEnum.Ignore };
	int seeds;

	/// <summary>The layer over the cards: the motes, the flash, the ring, the sparks.</summary>
	public Control Front { get; } = new() { MouseFilter = MouseFilterEnum.Ignore };

	/// <summary>Where the cards on offer are: a card no longer in it was taken or left.</summary>
	public Node Offers { get; set; } = null!;

	public RarityFx()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		light.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		Front.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		AddChild(light);
		light.Draw += DrawLight;
		Front.Draw += DrawFront;
	}

	static int Clamp(int tier) => Math.Clamp(tier, 0, Top);

	/// <summary>Ms a card of <paramref name="tier"/> waits before it comes: the cards after it wait as long.</summary>
	public static int Hold(int tier) => HoldMs[Clamp(tier)];

	/// <summary>Whether a card of <paramref name="tier"/> has a moment at all: commons don't.</summary>
	public static bool Plays(int tier) => tier > 0;

	/// <summary>Its whole length: the charge, the card's flight, the landing.</summary>
	public static int LengthMs(int tier) => Hold(tier) + Kit.DealMs + BurstMs[Clamp(tier)];

	/// <summary>
	/// A card of <paramref name="tier"/> is being dealt: its moment plays on <paramref name="t"/> (the flow's), from
	/// <paramref name="delay"/> seconds, the card's own start; the card lands <see cref="Hold"/> + the deal later.
	/// </summary>
	public void Play(Tween t, Control card, int tier, double delay)
	{
		var m = new Moment(card, Centre(card), Clamp(tier), ++seeds);
		moments.Add(m);
		var length = LengthMs(m.Tier);
		t.TweenMethod(Callable.From<float>(ms => m.Ms = ms), 0f, (float)length, length / 1000.0).SetDelay(delay);
		t.Finished += () => m.Played = true;
	}

	/// <summary>A moment is playing (its charge or its landing), not only resting.</summary>
	public bool Playing => moments.Any(m => !m.Played);

	/// <summary>Moments of cards no longer on offer go at once (a new screen, the panel closed).</summary>
	public void Clear()
	{
		moments.Clear();
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		for (var i = moments.Count - 1; i >= 0; i--)
		{
			var m = moments[i];
			if (!OnOffer(m.Card))
				m.Here = Math.Max(0, m.Here - (float)delta * 6);
			// played out: its card's rest is drawn from the cards on offer
			if (m.Here <= 0 || m.Played)
				moments.RemoveAt(i);
		}
		QueueRedraw();
		light.QueueRedraw();
		Front.QueueRedraw();
	}

	bool OnOffer(Control card) => IsInstanceValid(card) && card.GetParent() == Offers;

	/// <summary>A card's centre at rest, in this layer's coordinates (the offers').</summary>
	public static Vector2 Centre(Control card) =>
		card.Position + new Vector2(Plate.PlateSize.X / 2, (card is OfferCard c ? c.Height : card.Size.Y) / 2);

	/// <summary>The tier a card wears, 0 for what is not a card.</summary>
	static int TierOf(Control card) => card is OfferCard c ? Clamp((int)c.Hand.Rarity) : 0;

	/// <summary>The tier's colour; the legendary's runs through the hues.</summary>
	public static Color Colour(int tier, float phase = 0) => Clamp(tier) switch
	{
		0 => new Color("f4ecd8"),
		1 => Ui.Gold,
		2 => new Color("c27bff"),
		_ => Color.FromHsv(Mathf.PosMod(phase, 1), 0.55f, 1),
	};

	static float Smooth(float x) => Mathf.SmoothStep(0, 1, Math.Clamp(x, 0, 1));

	/// <summary>Ms since the card landed (negative before).</summary>
	static float Landed(Moment m) => m.Ms - Hold(m.Tier) - Kit.DealMs;

	/// <summary>0..1 through the charge, 1 after it; 1 for a tier without one.</summary>
	static float Charge(Moment m) => Hold(m.Tier) == 0 ? 1 : Math.Clamp(m.Ms / Hold(m.Tier), 0, 1);

	/// <summary>The room's dark around the card's place: it comes with the charge and goes once the card has landed.</summary>
	public override void _Draw()
	{
		foreach (var m in moments)
		{
			if (Dark[m.Tier] <= 0)
				continue;
			var after = Landed(m);
			var a = after < 0 ? Smooth(m.Ms / Math.Max(1, Hold(m.Tier) + Kit.DealMs * 0.5f)) : 1 - Smooth(after / 420);
			var size = new Vector2(HoleSize, HoleSize);
			DrawTextureRect(Hole, new Rect2(m.At - size / 2, size), false, new Color(1, 1, 1, Dark[m.Tier] * a * m.Here));
		}
	}

	/// <summary>Behind the card: the light gathering during the charge, the legendary's rays, the aura that stays.</summary>
	void DrawLight()
	{
		var now = (float)Time.GetTicksMsec();
		foreach (var m in moments)
		{
			var col = Colour(m.Tier, now / 4000f);
			var after = Landed(m);
			var charge = Charge(m);
			if (Hold(m.Tier) > 0 && after < 0)
			{
				var r = 30 + 60 * charge;
				Disc(light, m.At, r, Ui.A(col, 0.5f * charge * m.Here));
			}
			if (after < 0 && Hold(m.Tier) > 0)
				continue;
			if (Aura[m.Tier] > 0)
			{
				// it swells as the card lands, then settles to its rest
				var swell = Math.Max(0, 1 - after / 300) * 0.5f;
				Disc(light, m.At, 120 + 30 * swell, Ui.A(col, (Aura[m.Tier] + swell) * Math.Max(Smooth(after / 500), 0.4f) * m.Here));
			}
			if (m.Tier >= 3)
				Rays(m.At, Turn(m.Card), col, Math.Max(0, 1 - Math.Abs(after - 120) / 520), m.Here, now);
		}
		// at rest: the cards on offer whose moment is over (or that came without one: a shop rebuilt after a purchase)
		foreach (var card in Offers.GetChildren().OfType<Control>())
		{
			var tier = TierOf(card);
			if (Aura[tier] <= 0 || moments.Any(m => m.Card == card))
				continue;
			var col = Colour(tier, now / 4000f);
			var at = Centre(card);
			Disc(light, at, 120, Ui.A(col, Aura[tier]));
			if (tier >= 3)
				Rays(at, Turn(card), col, 0, 1, now);
		}
	}

	/// <summary>Where a card's rays start their turn: its place, so they don't jump from its moment to its rest.</summary>
	static float Turn(Control card) => card is OfferCard c ? c.Index * 0.7f : 0;

	/// <summary>The legendary's rays: they flare as it lands, then stay faint, turning slowly.</summary>
	void Rays(Vector2 at, float start, Color col, float flare, float here, float now)
	{
		var a = (0.16f + 0.5f * flare) * here;
		var turn = now / 1000f * 0.35f + start;
		const int n = 12;
		var reach = 150 + 50 * flare;
		for (var i = 0; i < n; i++)
		{
			var angle = turn + i * Mathf.Tau / n;
			var w = i % 2 == 0 ? 0.075f : 0.045f;
			var len = reach * (i % 2 == 0 ? 1 : 0.72f);
			var tip = Ui.A(col, 0);
			light.DrawPolygon(
				[at, at + Vector2.FromAngle(angle - w) * len, at + Vector2.FromAngle(angle + w) * len],
				[Ui.A(Colors.White.Lerp(col, 0.4f), a), tip, tip]);
		}
	}

	/// <summary>Over the card: the motes drawn in during the charge, then the flash, the ring and the sparks as it lands.</summary>
	void DrawFront()
	{
		var now = (float)Time.GetTicksMsec();
		foreach (var m in moments)
		{
			var col = Colour(m.Tier, now / 4000f);
			var after = Landed(m);
			if (after < 0)
			{
				MotesIn(m, col);
				continue;
			}
			var burst = BurstMs[m.Tier];
			var u = after / burst;
			if (u > 1)
				continue;
			var big = m.Tier / (float)Top;
			// the flash: white at its heart, the tier's colour around
			var flash = 1 - Smooth(after / (140 + 120 * big));
			Disc(Front, m.At, 40 + 110 * big + 50 * Smooth(after / 200), Ui.A(Colors.White.Lerp(col, 0.35f), (0.55f + 0.4f * big) * flash * m.Here));
			if (m.Tier >= 2)
			{
				var ring = Smooth(after / (300 + 100 * big));
				if (ring < 1)
					Front.DrawArc(m.At, 14 + (100 + 50 * big) * ring, 0, Mathf.Tau, 64, Ui.A(col, 0.85f * (1 - ring) * m.Here), 3 - 2 * ring, true);
			}
			SparksOut(m, col, after, burst);
		}
	}

	/// <summary>Motes drawn in to the card's place during the charge.</summary>
	void MotesIn(Moment m, Color col)
	{
		var n = Motes[m.Tier];
		var p = Charge(m);
		for (var i = 0; i < n; i++)
		{
			// each mote starts a little after the last and spirals in
			var start = Ui.Hash(m.Seed, i, 1) * 0.5f;
			var k = Math.Clamp((p - start) / (1 - start), 0, 1);
			if (k <= 0 || k >= 1)
				continue;
			var angle = Ui.Hash(m.Seed, i, 2) * Mathf.Tau + k * 1.2f;
			var r = (70 + 50 * Ui.Hash(m.Seed, i, 3)) * (1 - Smooth(k));
			var at = m.At + Vector2.FromAngle(angle) * r;
			Front.DrawRect(new Rect2(at.Round(), new Vector2(2, 2)), Ui.A(Colors.White.Lerp(col, 0.5f), k * m.Here));
		}
	}

	/// <summary>Sparks thrown out as the card lands: they fly up and out, fall a little, cool from white to the tier's colour.</summary>
	void SparksOut(Moment m, Color col, float after, int burst)
	{
		var n = Sparks[m.Tier];
		var t = after / 1000f;
		for (var i = 0; i < n; i++)
		{
			var life = burst * (0.55f + 0.45f * Ui.Hash(m.Seed, i, 4));
			var age = after / life;
			if (age >= 1)
				continue;
			var dir = Vector2.FromAngle(Ui.Hash(m.Seed, i, 5) * Mathf.Tau) + new Vector2(0, -0.45f);
			var speed = 70 + (90 + 60 * m.Tier) * Ui.Hash(m.Seed, i, 6);
			// they slow as they fly, and fall
			var flown = dir * speed * t * (1 - 0.45f * age) + new Vector2(0, 120 * t * t);
			var at = m.At + dir.Normalized() * 18 + flown;
			var size = i % 3 == 0 && m.Tier >= 2 ? 3 : 2;
			Front.DrawRect(new Rect2(at.Round(), new Vector2(size, size)), Ui.A(Colors.White.Lerp(col, Smooth(age * 1.6f)), (1 - age * age) * m.Here));
		}
	}

	static void Disc(Control g, Vector2 at, float radius, Color c)
	{
		if (c.A <= 0.001f)
			return;
		g.DrawTextureRect(Spot, new Rect2(at - new Vector2(radius, radius), new Vector2(radius, radius) * 2), false, c);
	}

	static GradientTexture2D Radial(float[] offsets, Color[] colours) => new()
	{
		Width = 128,
		Height = 128,
		Fill = GradientTexture2D.FillEnum.Radial,
		FillFrom = new Vector2(0.5f, 0.5f),
		FillTo = new Vector2(1, 0.5f),
		Gradient = new Gradient { Offsets = offsets, Colors = colours },
	};
}
