using Godot;

namespace Arena.Game.Shell;

/// <summary>The pause, a veil over the frozen run and one column of slabs: resume (Échap), settings, menu, quit.</summary>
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
		AddChild(Look.Veil());
		var area = Look.SafeArea();
		AddChild(area);
		resume = Look.Slab("play", "REPRENDRE", () => Resume?.Invoke(), gold: true, back: true, key: "ÉCHAP");
		var column = Look.Column(
			resume,
			Look.Slab("gear", "RÉGLAGES", () => OpenSettings?.Invoke()),
			Look.Slab("home", "MENU PRINCIPAL", () => ToMenu?.Invoke(), back: true),
			Look.Slab("power", "QUITTER", () => Quit?.Invoke(), back: true));
		area.AddChild(column);
		Look.Middle(column);
		Look.Focus(resume);
	}

	/// <summary>Gives the keys back to the pause (after the settings closed).</summary>
	public void Focus() => Look.Focus(resume);
}
