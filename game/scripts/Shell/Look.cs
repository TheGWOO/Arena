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

	/// <summary>Centre overlays on the safe canvas.</summary>
	public const float Mid = 180;

	/// <summary>The shell's one sound, set by Main at launch.</summary>
	public static Audio? Audio { get; set; }

	/// <summary>No focus sound while a screen gives its first focus.</summary>
	static bool quiet;

	public static Label Heading(string text)
	{
		var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
		label.AddThemeFontOverride("font", Ui.Display);
		label.AddThemeFontSizeOverride("font_size", 18);
		label.AddThemeColorOverride("font_color", Ui.Text);
		return label;
	}

	/// <summary>A slab: a named action and an optional shortcut; gold for the way forward. Sounds on focus and press.</summary>
	public static Button Slab(string glyph, string action, Action pressed, bool gold = false, bool back = false, string key = "")
	{
		var slab = new Button
		{
			ThemeTypeVariation = gold ? "MenuGold" : "MenuButtonSlab",
			Icon = Glyphs.Texture(glyph),
			Text = action,
			CustomMinimumSize = new Vector2(gold ? 166 : key == "" ? 106 : 126, SlabHeight),
			IconAlignment = HorizontalAlignment.Left,
			FocusMode = Control.FocusModeEnum.All,
		};
		// Containers own their children's positions, including while the first focus precedes layout.
		slab.AddThemeFontSizeOverride("font_size", gold ? 16 : 11);
		if (key != "")
		{
			var hint = new Label
			{
				Text = key, ThemeTypeVariation = "Pixel", MouseFilter = Control.MouseFilterEnum.Ignore,
				VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right,
			};
			hint.AddThemeColorOverride("font_color", gold ? Ui.Ink : Ui.Dim);
			hint.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
			slab.AddChild(hint);
			hint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			hint.OffsetRight = -8;
			slab.Alignment = HorizontalAlignment.Left;
			if (key == "ESPACE")
			{
				// Space activates whichever button has focus.
				hint.Visible = false;
				slab.FocusEntered += () => hint.Visible = true;
				slab.FocusExited += () => hint.Visible = false;
			}
		}
		slab.MouseEntered += () => slab.GrabFocus();
		slab.FocusEntered += Hover;
		slab.ButtonDown += () => Audio?.Cue("slab_down", 40);
		slab.Pressed += () =>
		{
			Audio?.Cue(back ? "back" : "click");
			pressed();
		};
		return slab;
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
		column.AddChild(Heading("Pause"));
		column.AddThemeConstantOverride("separation", 6);
		foreach (var slab in slabs)
		{
			slab.CustomMinimumSize = new Vector2(206, SlabHeight);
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
