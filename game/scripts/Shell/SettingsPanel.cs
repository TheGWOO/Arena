using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The settings, over whatever is behind (the menu or the paused run): one row each, its name and its pips
/// (<see cref="Pips"/>). Changes apply and save at once. Échap, a right click outside or "Retour" closes it.
/// </summary>
public partial class SettingsPanel : Control
{
	public event Action? Closed;

	static readonly (string Key, string Name, bool Switch)[] Rows =
	[
		("master", "Volume", false),
		("music", "Musique", false),
		("effects", "Effets", false),
		("full_screen", "Plein écran", true),
		("shake", "Secousses", false),
		("screen_fx", "Filtre écran", true),
	];

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		ProcessMode = ProcessModeEnum.Always;
		var veil = Look.Veil(0.7f);
		veil.GuiInput += e =>
		{
			if (e is InputEventMouseButton { Pressed: true })
				Close();
		};
		AddChild(veil);

		var panel = new PanelContainer();
		panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
		panel.GrowHorizontal = GrowDirection.Both;
		panel.GrowVertical = GrowDirection.Both;
		var margin = new MarginContainer();
		foreach (var side in new[] { "left", "right", "top", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", 12);
		panel.AddChild(margin);
		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 10);
		margin.AddChild(column);

		var grid = new GridContainer { Columns = 2 };
		grid.AddThemeConstantOverride("h_separation", 16);
		grid.AddThemeConstantOverride("v_separation", 7);
		Pips? first = null;
		foreach (var (key, name, isSwitch) in Rows)
		{
			var label = new Label { Text = name, ThemeTypeVariation = "PixelDim", VerticalAlignment = VerticalAlignment.Center };
			var pips = new Pips { Key = key, Switch = isSwitch };
			pips.FocusEntered += () => label.ThemeTypeVariation = "Pixel";
			pips.FocusExited += () => label.ThemeTypeVariation = "PixelDim";
			grid.AddChild(label);
			grid.AddChild(pips);
			first ??= pips;
		}
		column.AddChild(grid);
		var back = Look.Button("RETOUR", Close, key: "ÉCHAP");
		back.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		column.AddChild(back);
		AddChild(panel);
		first?.GrabFocus();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e.IsActionPressed("ui_cancel"))
		{
			Close();
			GetViewport().SetInputAsHandled();
		}
	}

	void Close()
	{
		Closed?.Invoke();
		QueueFree();
	}
}
