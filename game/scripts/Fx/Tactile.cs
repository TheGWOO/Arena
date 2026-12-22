using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A plate held in the hand: a spell's, a relic's, a pack's, a pact's, a door's. Its picture is rendered at double canvas
/// density (a SubViewport) and drawn on the pixel grid by <c>shaders/plate.gdshader</c>, so every motion stays
/// pixel-safe. Hovered, it lifts and its hard shadow lengthens, it leans toward the pointer (a pixel or two of
/// perspective) and the light follows the pointer; pressed, it sinks. A rare plate wears gold foil. Its owner (a card,
/// a preview) says when it is hovered or pressed; the motion is the plate's, by smoothing, so it reacts on the next
/// frame and never blocks anything. Feel and sound listen to <see cref="Touched"/>. See graphic-grammar.md, "Held in
/// the hand".
/// </summary>
[GlobalClass]
public sealed partial class Tactile : Control
{
	/// <summary>What the hand did to a plate, for the sound and the feel.</summary>
	public enum Touch { HoverIn, HoverOut, Press, Release, Reveal, Hurry }

	/// <summary>
	/// The plate's rarity, rising: common (nothing), uncommon (two silver studs, a sheen under the hand), rare (four gold
	/// studs, gold foil, a gold glow), legendary (four prism gems, a prism face, a glow through the hues, a landing).
	/// </summary>
	public enum Tier { Common, Uncommon, Rare, Legendary }

	/// <summary>The plate's tier for the content's rarity: the same four, in the same order.</summary>
	public static Tier TierOf(Arena.Core.Content.Rarity r) => (Tier)(int)r;

	/// <summary>Raised on the frame the hand does something to a plate (never for a preview's fake pointer).</summary>
	public static event Action<Tactile, Touch>? Touched;

	/// <summary>Pixels of lift: hovered, pressed. The shadow lengthens by as much.</summary>
	public const int HoverLift = 3, PressLift = 1;

	/// <summary>Settling times in ms (to ~95%): the lift and the lean follow by smoothing, never a tween.</summary>
	public const int LiftMs = 70, LeanMs = 120;

	/// <summary>How long a plate's landing lasts, by tier, in ms (none on a common): the legendary's is its moment.</summary>
	public static int RevealMs(Tier t) => t switch { Tier.Uncommon => 350, Tier.Rare => 520, Tier.Legendary => 900, _ => 0 };

	/// <summary>
	/// A tier's signature colour, for what the screen draws around a plate: none (transparent) for a common, silver,
	/// gold, and for a legendary the prism's hue at <paramref name="clock"/> seconds (it turns as the plate's does).
	/// </summary>
	public static Color TierColour(Tier t, double clock = 0) => t switch
	{
		Tier.Uncommon => new Color("9cdcf0"),
		Tier.Rare => new Color("ffb81c"),
		Tier.Legendary => Color.FromHsv((float)(clock * 0.12 % 1.0), 0.55f, 1f),
		_ => new Color(1, 1, 1, 0),
	};

	/// <summary>When the legendary's landing peaks: its face's flash, white, after a rise from the reveal; the sound's accent lands on it.</summary>
	public const int LegendaryPeakMs = 120;

	/// <summary>A rare plate at rest glints now and then: every this many ms or so, for <see cref="TwinkleMs"/>.</summary>
	public const int TwinkleEveryMs = 3200, TwinkleMs = 360;

	/// <summary>Room around the plate in its picture, for the lean.</summary>
	const int Margin = 10, Density = 2;

	Vector2 PictureSize => (Vector2)view.Size / Density;

	static Shader? shader, auraShader;

	readonly SubViewport view = new()
	{
		TransparentBg = true,
		Disable3D = true,
		CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
		RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
	};

	readonly ShaderMaterial material = new(), auraMaterial = new();
	readonly TextureRect aura = new() { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
	readonly TextureRect shadow = new() { MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Nearest };
	readonly TextureRect picture = new() { MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Linear };
	Plate? plate;
	float lift, liftVel, hover;
	Vector2 lean;
	double reveal = -1, twinkle = -1, nextTwinkle = 1 + GD.Randf() * 2, clock = GD.Randf() * 20, hurry = 1;
	Vector2 spark;
	bool hovered, pressed;

	public Tier Rarity { get; set; }

	/// <summary>What it is, for the sound: spell, upgrade, relic, pack, pact, door.</summary>
	public string Kind { get; set; } = "spell";

	/// <summary>Its place in its row (key 1 is 0), for the sound's pitch.</summary>
	public int Slot { get; set; }

	/// <summary>The plate under the hand now, if any: the generic hover tick stays quiet over it.</summary>
	public static Tactile? Current { get; private set; }

	/// <summary>How far a held plate turns toward the pointer, in radians at full lean (about two degrees).</summary>
	public const float Turn = 0.035f;

	/// <summary>The rarity's light on the texel grid rather than smooth (the bench's comparison).</summary>
	public bool Crisp { get; set; }

	/// <summary>Leans by light only, never turning (the prototype's comparison).</summary>
	public bool Flat { get; set; }

	/// <summary>A preview's pointer, 0..1 on the plate; also holds it hovered. Raises no <see cref="Touched"/>.</summary>
	public Vector2? Pointer { get; set; }

	public Tactile()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		shader ??= GD.Load<Shader>("res://shaders/plate.gdshader");
		material.Shader = shader;
		auraShader ??= GD.Load<Shader>("res://shaders/aura.gdshader");
		auraMaterial.Shader = auraShader;
		auraMaterial.SetShaderParameter("picture", view.GetTexture());
		aura.Material = auraMaterial;
		aura.Texture = view.GetTexture();
		aura.StretchMode = TextureRect.StretchModeEnum.Scale;
		aura.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		view.Size2DOverrideStretch = true;
		view.OversamplingOverride = Density;
		shadow.ExpandMode = picture.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		AddChild(view);
		AddChild(aura);
		shadow.Texture = view.GetTexture();
		AddChild(shadow);
		picture.Texture = view.GetTexture();
		picture.Material = material;
		AddChild(picture);
	}

	/// <summary>
	/// A plate's rarity mark, read in grey and as a thumbnail by its size and its count: a seal astride the frame's
	/// foot, centred on <paramref name="x"/>, hanging under <paramref name="foot"/> (it breaks the silhouette), holding
	/// one gem for an uncommon (silver), two for a rare (gold), three under a crown for a legendary (prism). A common
	/// has none.
	/// </summary>
	public static void Seal(CanvasItem g, float x, float foot, Tier tier)
	{
		if (tier == Tier.Common)
			return;
		var n = (int)tier;
		var w = n * 10 + 3;
		var left = MathF.Round(x - w / 2f);
		var top = foot - 6;
		var ink = new Color("1a1420");
		var rim = MetalOf(tier);
		if (tier == Tier.Legendary)
		{
			// a crown: three points rising from the seal, the middle one higher
			foreach (var (px, ph) in new[] { (left + 3f, 4f), (left + w / 2f - 2, 6f), (left + w - 7f, 4f) })
			{
				var cx = MathF.Round(px);
				g.DrawRect(new Rect2(cx - 1, top - ph - 1, 6, ph + 2), ink);
				g.DrawRect(new Rect2(cx, top - ph, 4, ph + 1), rim);
				g.DrawRect(new Rect2(cx + 1, top - ph, 2, 1), Colors.White);
			}
		}
		g.DrawRect(new Rect2(left, top, w, 13), ink);
		g.DrawRect(new Rect2(left + 1, top + 1, w - 2, 11), rim);
		g.DrawRect(new Rect2(left + 2, top + 2, w - 4, 9), ink);
		for (var k = 0; k < n; k++)
			Gem(g, left + 2 + k * 10, top + 2, tier);
	}

	/// <summary>
	/// The seal in small, for a thumbnail (a bar's slot): a plaque astride <paramref name="foot"/>, hanging 4 pixels
	/// under it, holding one 3×3 gem a tier, in its metal.
	/// </summary>
	public static void SmallSeal(CanvasItem g, float x, float foot, Tier tier)
	{
		if (tier == Tier.Common)
			return;
		var n = (int)tier;
		var w = n * 4 + 3;
		var left = MathF.Round(x - w / 2f);
		var top = foot - 3;
		var (hi, lo) = tier switch
		{
			Tier.Uncommon => (new Color("ffffff"), new Color("5fa8c8")),
			Tier.Rare => (new Color("ffe9a0"), new Color("e08a0c")),
			_ => (new Color("2ce8f5"), new Color("f6757a")),
		};
		g.DrawRect(new Rect2(left, top, w, 7), new Color("1a1420"));
		g.DrawRect(new Rect2(left + 1, top + 1, w - 2, 5), MetalOf(tier));
		g.DrawRect(new Rect2(left + 2, top + 2, w - 4, 3), new Color("1a1420"));
		for (var k = 0; k < n; k++)
		{
			var gx = left + 2 + k * 4;
			g.DrawRect(new Rect2(gx + 1, top + 1, 1, 1), hi);
			g.DrawRect(new Rect2(gx, top + 2, 3, 1), Colors.White);
			g.DrawRect(new Rect2(gx + 1, top + 3, 1, 1), lo);
		}
	}

	/// <summary>A tier's metal, the colour of its fillet, corners and seal: ice silver, cold against the warm enamels; gold (a legendary's too).</summary>
	static Color MetalOf(Tier tier) => tier == Tier.Uncommon ? new Color("9cdcf0") : new Color("ffb81c");

	/// <summary>A 9×9 diamond, its colours the tier's: silver, gold, or the prism's cyan above and rose below; a lit heart.</summary>
	static void Gem(CanvasItem g, float x, float y, Tier tier)
	{
		var (hi, lo, heart) = tier switch
		{
			Tier.Uncommon => (new Color("ffffff"), new Color("5fa8c8"), new Color("d6f3fb")),
			Tier.Rare => (new Color("ffe9a0"), new Color("e08a0c"), new Color("ffd75e")),
			_ => (new Color("2ce8f5"), new Color("f6757a"), Colors.White),
		};
		for (var row = 0; row < 9; row++)
		{
			var half = row <= 4 ? row : 8 - row;
			g.DrawRect(new Rect2(x + 4 - half, y + row, half * 2 + 1, 1), row < 4 ? hi : row > 4 ? lo : heart);
		}
		g.DrawRect(new Rect2(x + 4, y + 4, 1, 1), Colors.White);
		g.DrawRect(new Rect2(x + 3, y + 2, 1, 1), Colors.White);
	}

	/// <summary>
	/// A two-pixel line inside a frame, <paramref name="r"/>'s edge, in the tier's metal: steel on an uncommon, gold above;
	/// a rare's and a legendary's corners are clad too (<see cref="Corners"/>).
	/// </summary>
	public static void Fillet(CanvasItem g, Rect2 r, Tier tier, int width = 2)
	{
		if (tier == Tier.Common)
			return;
		var c = MetalOf(tier);
		g.DrawRect(new Rect2(r.Position.X, r.Position.Y, r.Size.X, width), c);
		g.DrawRect(new Rect2(r.Position.X, r.End.Y - width, r.Size.X, width), c);
		g.DrawRect(new Rect2(r.Position.X, r.Position.Y, width, r.Size.Y), c);
		g.DrawRect(new Rect2(r.End.X - width, r.Position.Y, width, r.Size.Y), c);
	}

	/// <summary>A rare's and a legendary's clad corners: a gold L at each corner of <paramref name="r"/>, its heart lit.</summary>
	public static void Corners(CanvasItem g, Rect2 r, Tier tier)
	{
		if (tier < Tier.Rare)
			return;
		var ink = new Color("1a1420");
		var gold = new Color("ffd75e");
		const int arm = 10, t = 4;
		foreach (var (cx, cy, sx, sy) in new[] { (r.Position.X, r.Position.Y, 1, 1), (r.End.X, r.Position.Y, -1, 1), (r.Position.X, r.End.Y, 1, -1), (r.End.X, r.End.Y, -1, -1) })
		{
			void L(float inset, Color c)
			{
				var len = arm - inset;
				g.DrawRect(Box(cx + sx * inset, cy + sy * inset, sx * len, sy * (t - inset)), c);
				g.DrawRect(Box(cx + sx * inset, cy + sy * inset, sx * (t - inset), sy * len), c);
			}
			L(0, ink);
			L(1, gold);
			g.DrawRect(Box(cx + sx, cy + sy, sx * 2, sy * 2), Colors.White);
		}
	}

	/// <summary>A rectangle from a corner and a signed size.</summary>
	static Rect2 Box(float x, float y, float w, float h) => new Rect2(new Vector2(w < 0 ? x + w : x, h < 0 ? y + h : y), new Vector2(MathF.Abs(w), MathF.Abs(h)));

	/// <summary>Takes <paramref name="p"/> into the hand: it is drawn here from now on, its shadow the hand's.</summary>
	public T Hold<T>(T p) where T : Plate
	{
		p.Shadow = false;
		plate?.QueueFree();
		plate = p;
		p.Position = new Vector2(Margin, Margin);
		view.AddChild(p);
		Fit();
		return p;
	}

	public bool Hovered
	{
		get => hovered;
		set
		{
			if (hovered == value)
				return;
			hovered = value;
			if (!value)
				pressed = false;
			if (value)
				Current = this;
			else if (Current == this)
				Current = null;
			Touched?.Invoke(this, value ? Touch.HoverIn : Touch.HoverOut);
		}
	}

	public bool Pressed
	{
		get => pressed;
		set
		{
			if (pressed == value)
				return;
			pressed = value;
			Touched?.Invoke(this, value ? Touch.Press : Touch.Release);
		}
	}

	/// <summary>A light sweeps across once: a rare plate standing up, a pick. The feel calls it when it lands.</summary>
	public void Reveal()
	{
		if (Rarity == Tier.Common)
			return;
		reveal = 0;
		hurry = 1;
		Touched?.Invoke(this, Touch.Reveal);
	}

	/// <summary>A click hurries the landing (the flow's ×4): the moment never holds the hand.</summary>
	public void Hurry()
	{
		if (reveal < 0 || hurry > 1)
			return;
		hurry = 4;
		Touched?.Invoke(this, Touch.Hurry);
	}

	void Fit()
	{
		if (plate is null)
			return;
		var size = plate.GetCombinedMinimumSize();
		CustomMinimumSize = size;
		var want = new Vector2I((int)size.X + Margin * 2, (int)size.Y + Margin * 2);
		if (view.Size != want * Density)
		{
			view.Size2DOverride = want;
			view.Size = want * Density;
		}
	}

	public override void _ExitTree()
	{
		if (Current == this)
			Current = null;
	}

	public override void _Process(double delta)
	{
		Fit();
		// a long frame (a load) never throws the spring
		var dt = Math.Min((float)delta, 1 / 30f);
		var on = hovered || Pointer is not null;
		// the lift: a stiff spring, a pixel of overshoot at most once snapped
		var target = pressed ? PressLift : on ? HoverLift : 0;
		const float w = 3f / (LiftMs / 1000f), zeta = 0.4f;
		for (var i = 0; i < 4; i++)
		{
			liftVel += (w * w * (target - lift) - 2 * zeta * w * liftVel) * dt / 4;
			lift += liftVel * dt / 4;
		}
		// the lean toward the pointer, flattened while pressed
		var aim = Vector2.Zero;
		if (on)
		{
			var p = Pointer ?? GetLocalMousePosition() / Size.Max(Vector2.One);
			aim = (p.Clamp(Vector2.Zero, Vector2.One) * 2 - Vector2.One) * (pressed ? 0.4f : 1);
		}
		var k = 1 - MathF.Exp(-dt * 3 / (LeanMs / 1000f));
		lean += (aim - lean) * k;
		hover += ((on ? 1 : 0) - hover) * k;
		clock += delta;
		if (reveal >= 0)
		{
			reveal += delta * hurry * 1000 / Math.Max(1, RevealMs(Rarity));
			if (reveal > 1)
				reveal = -1;
		}
		Twinkle(delta, on);
		Place();
	}

	/// <summary>A rare plate at rest: one glint, somewhere on its face, every few seconds. Nothing while hovered.</summary>
	void Twinkle(double delta, bool on)
	{
		if (Rarity < Tier.Rare || on)
		{
			twinkle = -1;
			return;
		}
		if (twinkle >= 0)
		{
			twinkle += delta * 1000 / TwinkleMs;
			if (twinkle > 1)
			{
				twinkle = -1;
				nextTwinkle = TwinkleEveryMs / 1000.0 * (0.7 + GD.Randf() * 0.6);
			}
			return;
		}
		nextTwinkle -= delta;
		if (nextTwinkle > 0)
			return;
		twinkle = 0;
		spark = new Vector2(0.15f + GD.Randf() * 0.7f, 0.1f + GD.Randf() * 0.8f);
	}

	void Place()
	{
		if (plate is null)
			return;
		var size = CustomMinimumSize;
		// a legendary floats at rest, a pixel up and down, its shadow staying: it is alive
		var up = MathF.Round(Math.Max(0, lift)) + Float();
		// the hard shadow, the plate's own silhouette on the shelf: it stays, the plate rises
		shadow.Position = new Vector2(-Margin, -Margin + 3);
		shadow.Size = PictureSize;
		shadow.SelfModulate = new Color(0, 0, 0, 0.5f - up * 0.04f);
		// the shader's light: the lean, the band, the foil
		material.SetShaderParameter("tilt", lean);
		material.SetShaderParameter("plate", new Vector4(Margin, Margin, size.X, size.Y) * Density);
		material.SetShaderParameter("picture_band", plate.PictureBand * Density);
		material.SetShaderParameter("hover", hover);
		var p = Pointer ?? (GetLocalMousePosition() / Size.Max(Vector2.One));
		material.SetShaderParameter("sheen", hovered || Pointer is not null ? Math.Clamp(p.X * 0.75f + p.Y * 0.25f, -0.2f, 1.2f) : 0.5f);
		material.SetShaderParameter("tier", (int)Rarity);
		material.SetShaderParameter("reveal", (float)reveal);
		material.SetShaderParameter("clock", (float)clock);
		material.SetShaderParameter("crisp", Crisp ? 1f : 0f);
		material.SetShaderParameter("twinkle", twinkle >= 0 ? (float)twinkle : 0f);
		material.SetShaderParameter("spark", spark);
		Aura(up);
		picture.Size = PictureSize;
		picture.Material = material;
		picture.PivotOffset = picture.Size / 2;
		// it turns toward the pointer a degree or two, and follows it by a pixel
		picture.Rotation = Flat ? 0 : lean.X * Turn;
		// the landing's pop: it swells to its peak with the flash and settles
		picture.Scale = Vector2.One * (1 + Pop());
		picture.Position = new Vector2(-Margin + MathF.Round(lean.X * 0.6f), -Margin - up);
	}

	/// <summary>How far a legendary at rest floats, 0..1.5 px, slowly (never under the hand, never mid-landing).</summary>
	float Float()
	{
		if (Rarity != Tier.Legendary || hovered || Pointer is not null)
			return 0;
		var settle = reveal >= 0 ? (float)reveal : 1;
		return (0.75f + 0.75f * MathF.Sin((float)clock * 2.6f)) * settle;
	}

	/// <summary>The landing's swell, by tier: a hair on an uncommon, a beat on a rare, a hit on a legendary.</summary>
	float Pop()
	{
		if (reveal < 0)
			return 0;
		var amp = Rarity switch { Tier.Uncommon => 0.02f, Tier.Rare => 0.045f, Tier.Legendary => 0.08f, _ => 0f };
		var peak = Rarity == Tier.Legendary ? LegendaryPeakMs / (float)RevealMs(Tier.Legendary) : 0.2f;
		var r = (float)reveal;
		var env = r < peak ? MathF.Sin(r / peak * MathF.PI / 2) : 1 - Smooth((r - peak) / (0.55f - peak * 0.5f));
		return amp * Math.Max(0, env);
	}

	static float Smooth(float x)
	{
		x = Math.Clamp(x, 0, 1);
		return x * x * (3 - 2 * x);
	}

	/// <summary>The light around a rare or legendary plate, hugging its silhouette, behind it, rising with it.</summary>
	void Aura(float up)
	{
		aura.Visible = Rarity >= Tier.Rare;
		if (!aura.Visible)
			return;
		var pad = Rarity == Tier.Legendary ? 20 : 16;
		var vs = PictureSize;
		aura.Position = new Vector2(-Margin - pad + MathF.Round(lean.X * 0.6f), -Margin - pad - up);
		aura.Size = vs + new Vector2(pad, pad) * 2;
		auraMaterial.SetShaderParameter("view", vs);
		auraMaterial.SetShaderParameter("pad", (float)pad);
		auraMaterial.SetShaderParameter("tier", (int)Rarity);
		auraMaterial.SetShaderParameter("hover", hover);
		auraMaterial.SetShaderParameter("reveal", (float)reveal);
		auraMaterial.SetShaderParameter("clock", (float)clock);
	}
}
