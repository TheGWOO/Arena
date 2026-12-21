using Godot;

namespace Arena.Game.Fx;

/// <summary>A plate that can be held: it drops its own shadow, the hand draws one.</summary>
public interface IHeld
{
	bool Shadow { set; }
}

/// <summary>
/// A plate held in the hand: a spell's, a relic's, a pack's, a pact's, a door's. Its picture is rendered at the canvas's
/// own resolution (a SubViewport) and drawn on the pixel grid by <c>shaders/plate.gdshader</c>, so every motion stays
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
	public enum Touch { HoverIn, HoverOut, Press, Release, Reveal }

	/// <summary>The plate's tier: common, or rare (gold studs, gold foil).</summary>
	public enum Tier { Common, Rare }

	/// <summary>Raised on the frame the hand does something to a plate (never for a preview's fake pointer).</summary>
	public static event Action<Tactile, Touch>? Touched;

	/// <summary>Pixels of lift: hovered, pressed. The shadow lengthens by as much.</summary>
	public const int HoverLift = 3, PressLift = 1;

	/// <summary>Settling times in ms (to ~95%): the lift and the lean follow by smoothing, never a tween.</summary>
	public const int LiftMs = 70, LeanMs = 120, RevealMs = 420;

	/// <summary>A rare plate at rest glints now and then: every this many ms or so, for <see cref="TwinkleMs"/>.</summary>
	public const int TwinkleEveryMs = 3200, TwinkleMs = 360;

	/// <summary>Room around the plate in its picture, for the lean.</summary>
	const int Margin = 4;

	static Shader? shader;

	readonly SubViewport view = new()
	{
		TransparentBg = true,
		Disable3D = true,
		CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
		RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
	};

	readonly ShaderMaterial material = new();
	readonly TextureRect shadow = new() { MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Nearest };
	readonly TextureRect picture = new() { MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.Linear };
	Control? plate;
	float lift, liftVel, hover;
	Vector2 lean;
	double reveal = -1, twinkle = -1, nextTwinkle = 1 + GD.Randf() * 2;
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

	/// <summary>Leans by light only, never turning (the prototype's comparison).</summary>
	public bool Flat { get; set; }

	/// <summary>A preview's pointer, 0..1 on the plate; also holds it hovered. Raises no <see cref="Touched"/>.</summary>
	public Vector2? Pointer { get; set; }

	public Tactile()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		shader ??= GD.Load<Shader>("res://shaders/plate.gdshader");
		material.Shader = shader;
		AddChild(view);
		shadow.Texture = view.GetTexture();
		AddChild(shadow);
		picture.Texture = view.GetTexture();
		picture.Material = material;
		AddChild(picture);
	}

	/// <summary>
	/// A rare plate's mark, read in grey too: four gold studs at the corners of <paramref name="r"/>, on its frame, each
	/// with a lit pixel and a dark one; <paramref name="inset"/> moves them in, onto a plate's cut corners.
	/// </summary>
	public static void Studs(CanvasItem g, Rect2 r, float inset = 0)
	{
		r = r.Grow(-inset);
		var gold = new Color("ffb81c");
		foreach (var (x, y) in new[] { (r.Position.X + 1, r.Position.Y + 1), (r.End.X - 6, r.Position.Y + 1), (r.Position.X + 1, r.End.Y - 6), (r.End.X - 6, r.End.Y - 6) })
		{
			g.DrawRect(new Rect2(x, y, 5, 5), new Color("1a1420"));
			g.DrawRect(new Rect2(x + 1, y + 1, 3, 3), gold);
			g.DrawRect(new Rect2(x + 1, y + 1, 1, 1), new Color("fff3c4"));
			g.DrawRect(new Rect2(x + 3, y + 3, 1, 1), new Color("9c6a10"));
		}
	}

	/// <summary>Takes <paramref name="p"/> into the hand: it is drawn here from now on.</summary>
	public T Hold<T>(T p) where T : Control
	{
		if (p is IHeld held)
			held.Shadow = false;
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
		reveal = 0;
		Touched?.Invoke(this, Touch.Reveal);
	}

	void Fit()
	{
		if (plate is null)
			return;
		var size = plate.GetCombinedMinimumSize();
		CustomMinimumSize = size;
		var want = new Vector2I((int)size.X + Margin * 2, (int)size.Y + Margin * 2);
		if (view.Size != want)
			view.Size = want;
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
		if (reveal >= 0)
		{
			reveal += delta * 1000 / RevealMs;
			if (reveal > 1)
				reveal = -1;
		}
		Twinkle(delta, on);
		Place();
	}

	/// <summary>A rare plate at rest: one glint, somewhere on its face, every few seconds. Nothing while hovered.</summary>
	void Twinkle(double delta, bool on)
	{
		if (Rarity == Tier.Common || on)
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
		var up = MathF.Round(Math.Max(0, lift));
		// the hard shadow, the plate's own silhouette on the shelf: it stays, the plate rises
		shadow.Position = new Vector2(-Margin, -Margin + 3);
		shadow.Size = view.Size;
		shadow.SelfModulate = new Color(0, 0, 0, 0.5f - up * 0.04f);
		// the shader's light: the lean, the band, the foil
		material.SetShaderParameter("tilt", lean);
		material.SetShaderParameter("plate", new Vector4(Margin, Margin, size.X, size.Y));
		material.SetShaderParameter("hover", hover);
		var p = Pointer ?? (GetLocalMousePosition() / Size.Max(Vector2.One));
		material.SetShaderParameter("sheen", hovered || Pointer is not null ? Math.Clamp(p.X * 0.75f + p.Y * 0.25f, -0.2f, 1.2f) : 0.5f);
		material.SetShaderParameter("tier", (int)Rarity);
		material.SetShaderParameter("sweep", reveal >= 0 ? (float)(reveal * 1.4 - 0.2) : -1f);
		material.SetShaderParameter("twinkle", twinkle >= 0 ? (float)twinkle : 0f);
		material.SetShaderParameter("spark", spark);
		picture.Size = view.Size;
		picture.Material = material;
		picture.PivotOffset = picture.Size / 2;
		// it turns toward the pointer a degree or two, and follows it by a pixel
		picture.Rotation = Flat ? 0 : lean.X * Turn;
		picture.Position = new Vector2(-Margin + MathF.Round(lean.X * 0.6f), -Margin - up);
	}
}
