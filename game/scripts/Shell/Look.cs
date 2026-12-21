using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>The shell's building blocks, on the game's theme: the smoke behind the menus, a dim, a button, a column.</summary>
static class Look
{
	public const int ButtonWidth = 132, ButtonHeight = 22;

	/// <summary>The arena's smoke over the whole canvas, slowly turning (shaders/swirl.gdshader).</summary>
	public static ColorRect Smoke()
	{
		var smoke = new ColorRect
		{
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/swirl.gdshader") },
		};
		smoke.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		return smoke;
	}

	/// <summary>A full-canvas veil (the pause over the game, the cut between screens).</summary>
	public static ColorRect Veil(float alpha)
	{
		var veil = new ColorRect { Color = new Color(0.043f, 0.031f, 0.063f, alpha), MouseFilter = Control.MouseFilterEnum.Stop };
		veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		return veil;
	}

	/// <summary>A menu button: gold for the way forward, slate for the rest. <paramref name="key"/>, its key, is written
	/// beside it.</summary>
	public static Button Button(string text, Action pressed, bool gold = false, string? key = null)
	{
		var button = new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(ButtonWidth, ButtonHeight),
			FocusMode = Control.FocusModeEnum.All,
			ThemeTypeVariation = gold ? "GoldButton" : "",
		};
		button.Pressed += pressed;
		button.MouseEntered += () => button.GrabFocus();
		// Focus is drawn as the hover look, so keys and the mouse show the same thing.
		button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		button.FocusEntered += () => button.AddThemeStyleboxOverride("normal", button.GetThemeStylebox("hover"));
		button.FocusExited += () => button.RemoveThemeStyleboxOverride("normal");
		if (key is not null)
		{
			var badge = new Label
			{
				Text = key,
				ThemeTypeVariation = "PixelDim",
				MouseFilter = Control.MouseFilterEnum.Ignore,
				VerticalAlignment = VerticalAlignment.Center,
				Position = new Vector2(ButtonWidth + 6, 0),
				Size = new Vector2(48, ButtonHeight),
			};
			badge.AddThemeFontSizeOverride("font_size", 8);
			badge.AddThemeColorOverride("font_color", new Color("6f6680"));
			badge.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
			button.AddChild(badge);
		}
		return button;
	}

	/// <summary>A column of controls centred on the canvas at <paramref name="y"/> from the safe area's top.</summary>
	public static VBoxContainer Column(float y, int gap = 6)
	{
		var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
		column.AddThemeConstantOverride("separation", gap);
		column.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
		column.GrowHorizontal = Control.GrowDirection.Both;
		column.OffsetTop = y;
		return column;
	}

	/// <summary>Places a column at <paramref name="y"/> below the top of the safe area, whatever the canvas.</summary>
	public static void Keep(Control column, float y)
	{
		void Place() => column.OffsetTop = Display.Safe.Position.Y + y;
		Place();
		Display.Changed += Place;
		column.TreeExiting += () => Display.Changed -= Place;
	}
}
