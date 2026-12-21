using Arena.Game.Fx;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The shell's building blocks, on the look's direction (graphic-grammar.md, "The shell's screens"): slabs with a glyph
/// and a key, the menu panel, the veil; and the sounds every control makes (focus, press, back).
/// </summary>
static class Look
{
	public const int SlabHeight = 32;

	/// <summary>Panels and columns centre on the safe area above the bottom bar (its top 304 rows).</summary>
	public const float Mid = 152;

	/// <summary>The shell's one sound, set by Main at launch.</summary>
	public static Audio? Audio { get; set; }

	/// <summary>No focus sound while a screen gives its first focus.</summary>
	static bool quiet;

	/// <summary>A slab: a glyph and, if any, its key; gold for the way forward. Sounds on focus and press.</summary>
	public static Button Slab(string glyph, string key, Action pressed, bool gold = false, bool back = false)
	{
		var slab = new Button
		{
			ThemeTypeVariation = gold ? "MenuGold" : "MenuButtonSlab",
			Icon = Glyphs.Texture(glyph),
			Text = key,
			CustomMinimumSize = new Vector2(key == "" ? 40 : 0, SlabHeight),
			IconAlignment = key == "" ? HorizontalAlignment.Center : HorizontalAlignment.Left,
			FocusMode = Control.FocusModeEnum.All,
		};
		slab.MouseEntered += () => slab.GrabFocus();
		slab.FocusEntered += Hover;
		// It answers the hand as the plates do: up a pixel when focused, down one while pressed.
		slab.FocusEntered += () => Nudge(slab, -1, LiftMs);
		slab.FocusExited += () => Nudge(slab, 0, LiftMs);
		slab.ButtonDown += () =>
		{
			Nudge(slab, 1, PressMs);
			Audio?.Cue("slab_down", PressMs);
		};
		slab.ButtonUp += () => Nudge(slab, slab.HasFocus() ? -1 : 0, PressMs);
		slab.Pressed += () =>
		{
			Audio?.Cue(back ? "back" : "click");
			pressed();
		};
		return slab;
	}

	/// <summary>A slab's lift on focus and its sink on a press, in ms (as the cards' plates).</summary>
	public const int LiftMs = 70, PressMs = 40;

	/// <summary>
	/// Moves a slab <paramref name="dy"/> canvas pixels from its rest (kept on the slab while it is away from it), so
	/// quick focus changes never drift; a slab still being dealt is left alone.
	/// </summary>
	static void Nudge(Button slab, float dy, int ms)
	{
		if (!slab.IsInsideTree() || slab.Scale != Vector2.One)
			return;
		if (!slab.HasMeta("rest"))
			slab.SetMeta("rest", slab.Position);
		var rest = slab.GetMeta("rest").AsVector2();
		var t = slab.CreateTween();
		t.TweenProperty(slab, "position", rest + new Vector2(0, dy), ms / 1000.0).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		if (dy == 0)
			t.TweenCallback(Callable.From(() => slab.RemoveMeta("rest")));
	}

	public static void Hover()
	{
		if (!quiet)
			Audio?.Play("hover");
	}

	/// <summary>Gives a control the focus without the focus sound (a screen opening).</summary>
	public static void Focus(Control control)
	{
		quiet = true;
		control.GrabFocus();
		quiet = false;
	}

	/// <summary>The veil over the scene (pause, settings, the end of a run).</summary>
	public static Control Veil()
	{
		var veil = new Panel { ThemeTypeVariation = "Veil", MouseFilter = Control.MouseFilterEnum.Stop };
		veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		return veil;
	}

	/// <summary>A column of slabs on the menu panel.</summary>
	public static PanelContainer Column(params Button[] slabs)
	{
		var panel = new PanelContainer { ThemeTypeVariation = "MenuPanel" };
		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 6);
		foreach (var slab in slabs)
		{
			slab.CustomMinimumSize = new Vector2(120, SlabHeight);
			column.AddChild(slab);
		}
		panel.AddChild(column);
		return panel;
	}

	/// <summary>A 640×360 control that stays on <see cref="Display.Safe"/>: lay a screen out in the canvas's base coordinates.</summary>
	public static Control SafeArea()
	{
		var area = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = Display.Base };
		void Place() => area.Position = Display.Safe.Position;
		Place();
		Display.Changed += Place;
		area.TreeExiting += () => Display.Changed -= Place;
		return area;
	}

	/// <summary>Centres <paramref name="control"/> (in a <see cref="SafeArea"/>) at its minimum size, its middle at <paramref name="y"/>.</summary>
	public static void Middle(Control control, float y = Mid)
	{
		control.Size = control.GetCombinedMinimumSize();
		control.Position = (new Vector2(Display.Base.X / 2f, y) - control.Size / 2).Round();
	}
}
