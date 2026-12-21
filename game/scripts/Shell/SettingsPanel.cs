using Arena.Game.Fx;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The settings, over the menu or the paused run: a glyph a row, a gold slider (ten steps) or a box, no words; back
/// with Échap. ↑/↓ move, ←/→ change, Entrée flips a box. Changes apply and save at once (<see cref="Settings"/>).
/// </summary>
public partial class SettingsPanel : Control
{
	public event Action? Closed;

	static readonly (string Key, string Glyph)[] Levels = [("master", "speaker"), ("music", "note"), ("effects", "spark"), ("shake", "shake")];
	static readonly (string Key, string Glyph)[] Switches = [("screen_fx", "screen"), ("full_screen", "full")];

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		ProcessMode = ProcessModeEnum.Always;
		var veil = Look.Veil();
		veil.GuiInput += e =>
		{
			if (e is InputEventMouseButton { Pressed: true })
				Close();
		};
		AddChild(veil);
		var area = Look.SafeArea();
		AddChild(area);

		var panel = new PanelContainer { ThemeTypeVariation = "MenuPanel" };
		var rows = new VBoxContainer();
		rows.AddThemeConstantOverride("separation", 8);
		panel.AddChild(rows);
		HSlider? first = null;
		foreach (var (key, glyph) in Levels)
		{
			var slider = Slider(key);
			first ??= slider;
			rows.AddChild(Row(glyph, slider, key == "music" ? "M" : null));
		}
		foreach (var (key, glyph) in Switches)
			rows.AddChild(Row(glyph, Box(key), key == "full_screen" ? "F11" : null));
		rows.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
		rows.AddChild(Look.Slab("back", "ÉCHAP", Close, back: true));
		area.AddChild(panel);
		Look.Middle(panel);
		if (first is not null)
			Look.Focus(first);
	}

	/// <summary>A row: the glyph, the control, and the key that does the same anywhere (M, F11), if any.</summary>
	static HBoxContainer Row(string glyph, Control control, string? key = null)
	{
		// One pitch for every row, slider or box.
		var line = new HBoxContainer { CustomMinimumSize = new Vector2(0, 16) };
		line.AddThemeConstantOverride("separation", 10);
		var icon = new TextureRect
		{
			Texture = Glyphs.Texture(glyph, Ui.Dim),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			CustomMinimumSize = new Vector2(14, 16),
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
		};
		control.FocusEntered += () => icon.Texture = Glyphs.Texture(glyph, Ui.Text);
		control.FocusExited += () => icon.Texture = Glyphs.Texture(glyph, Ui.Dim);
		line.AddChild(icon);
		line.AddChild(control);
		// The keys sit in one column at the right edge, the boxes' rows stretched to reach it.
		line.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
		var chip = new Label
		{
			Text = key ?? "",
			ThemeTypeVariation = "PixelDim",
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Right,
			CustomMinimumSize = new Vector2(18, 0),
		};
		chip.AddThemeFontSizeOverride("font_size", 8);
		line.AddChild(chip);
		return line;
	}

	static HSlider Slider(string key)
	{
		var slider = new HSlider
		{
			MinValue = 0,
			MaxValue = 1,
			Step = 0.1,
			Value = Settings.Get(key).AsDouble(),
			CustomMinimumSize = new Vector2(140, 14),
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
			FocusMode = FocusModeEnum.All,
		};
		slider.MouseEntered += () => slider.GrabFocus();
		slider.FocusEntered += Look.Hover;
		slider.ValueChanged += v =>
		{
			Settings.Set(key, v);
			Look.Audio?.Cue("slider", (int)Math.Round(v * 10));
		};
		// The effects' level is heard on release (the music is its own test).
		if (key == "effects")
			slider.DragEnded += _ => Look.Audio?.Cue("test");
		return slider;
	}

	static CheckBox Box(string key)
	{
		var box = new CheckBox
		{
			ButtonPressed = Settings.Get(key).AsBool(),
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
			FocusMode = FocusModeEnum.All,
		};
		// The focus ring's margins (made for slabs) must not make the row taller than a slider's.
		if (box.GetThemeStylebox("focus").Duplicate() is StyleBox ring)
		{
			ring.ContentMarginTop = ring.ContentMarginBottom = 3;
			ring.ContentMarginLeft = ring.ContentMarginRight = 3;
			box.AddThemeStyleboxOverride("focus", ring);
		}
		// Nor the default theme's disabled style, nor the font's line (the box has no text).
		box.AddThemeStyleboxOverride("disabled", new StyleBoxEmpty());
		box.AddThemeFontSizeOverride("font_size", 1);
		box.AddThemeConstantOverride("check_v_offset", 4);
		box.MouseEntered += () => box.GrabFocus();
		box.FocusEntered += Look.Hover;
		box.Toggled += on =>
		{
			Settings.Set(key, on);
			Look.Audio?.Cue("toggle", on ? 1 : 0);
		};
		// F11 changes the window behind the panel's back.
		Settings.Changed += Sync;
		box.TreeExiting += () => Settings.Changed -= Sync;
		return box;

		void Sync() => box.SetPressedNoSignal(Settings.Get(key).AsBool());
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (!e.IsActionPressed("ui_cancel"))
			return;
		Look.Audio?.Cue("back");
		Close();
		GetViewport().SetInputAsHandled();
	}

	void Close()
	{
		Closed?.Invoke();
		QueueFree();
	}
}
