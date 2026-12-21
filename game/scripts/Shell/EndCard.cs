using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The run's end, over its last picture: the tableaux reached as pips (gold when won, red where it fell), then play
/// again (Espace) or back to the menu (Échap). It answers keys after <see cref="LockMs"/>, so a key held from the
/// last fight does not skip it.
/// </summary>
public partial class EndCard : Control
{
	public const int LockMs = 350;

	public event Action? Again;
	public event Action? ToMenu;

	public bool Won { get; init; }

	/// <summary>The tableaux in the run, and how many were cleared.</summary>
	public int Tableaux { get; init; }
	public int Cleared { get; init; }

	Button again = null!;
	ulong openedAt;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		ProcessMode = ProcessModeEnum.Always;
		openedAt = Time.GetTicksMsec();
		var veil = Look.Veil(0.55f);
		AddChild(veil);
		var column = Look.Column(0, 5);
		var track = new Track { Tableaux = Tableaux, Cleared = Cleared, Won = Won, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
		column.AddChild(track);
		column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
		again = Look.Button("REJOUER", () => Press(Again), gold: true, key: "ESPACE");
		column.AddChild(again);
		column.AddChild(Look.Button("MENU", () => Press(ToMenu), key: "ÉCHAP"));
		AddChild(column);
		Look.Keep(column, 120);
		Modulate = Colors.Transparent;
		CreateTween().TweenProperty(this, "modulate", Colors.White, 0.2);
		again.GrabFocus();
	}

	void Press(Action? action)
	{
		if (Time.GetTicksMsec() - openedAt < LockMs)
			return;
		action?.Invoke();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (!e.IsActionPressed("ui_cancel"))
			return;
		Press(ToMenu);
		GetViewport().SetInputAsHandled();
	}

	/// <summary>The run's path: a pip per tableau, the cleared ones gold, the one it fell on red.</summary>
	sealed partial class Track : Control
	{
		const int Pip = 10, Gap = 6;

		public int Tableaux, Cleared;
		public bool Won;

		public override void _Ready() => CustomMinimumSize = new Vector2(Tableaux * (Pip + Gap) - Gap, Pip);

		public override void _Draw()
		{
			for (var i = 0; i < Tableaux; i++)
			{
				var r = new Rect2(i * (Pip + Gap), 0, Pip, Pip);
				if (i < Cleared)
					DrawRect(r, Ui.Gold);
				else if (i == Cleared && !Won)
					DrawRect(r, Ui.Red);
				else
					DrawRect(r.Grow(-0.5f), new Color("4a4256"), filled: false, width: 1);
			}
		}
	}
}
