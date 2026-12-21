using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>The pause, over the frozen run: resume (Échap), settings, back to the menu, quit.</summary>
public partial class PauseMenu : Control
{
	public event Action? Resume;
	public event Action? OpenSettings;
	public event Action? ToMenu;
	public event Action? Quit;

	Button resume = null!;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		ProcessMode = ProcessModeEnum.Always;
		AddChild(Look.Veil(0.6f));
		var column = Look.Column(0, 5);
		var mark = new Label { Text = "II", ThemeTypeVariation = "PixelHuge", HorizontalAlignment = HorizontalAlignment.Center };
		mark.AddThemeColorOverride("font_color", Ui.Gold);
		column.AddChild(mark);
		column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
		resume = Look.Button("REPRENDRE", () => Resume?.Invoke(), gold: true, key: "ÉCHAP");
		column.AddChild(resume);
		column.AddChild(Look.Button("RÉGLAGES", () => OpenSettings?.Invoke()));
		column.AddChild(Look.Button("MENU", () => ToMenu?.Invoke()));
		column.AddChild(Look.Button("QUITTER", () => Quit?.Invoke()));
		AddChild(column);
		Look.Keep(column, 92);
		resume.GrabFocus();
	}

	/// <summary>Gives the keys back to the pause (after the settings closed).</summary>
	public void Focus() => resume.GrabFocus();
}
