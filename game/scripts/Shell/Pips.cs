using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// One setting as a row of pips, after the hero's AP: ten for a level (volume, shake), one for a switch. Click a pip,
/// or ←/→ (Entrée flips a switch). Focus brightens the row; ↑/↓ move between rows.
/// </summary>
public partial class Pips : Control
{
	const int Pip = 7, Gap = 3, Steps = 10;

	public string Key { get; init; } = "";
	public bool Switch { get; init; }

	float Value => Switch ? (Settings.Get(Key).AsBool() ? 1 : 0) : (float)Settings.Get(Key).AsDouble();

	int Count => Switch ? 1 : Steps;

	public override void _Ready()
	{
		FocusMode = FocusModeEnum.All;
		MouseFilter = MouseFilterEnum.Stop;
		CustomMinimumSize = new Vector2(Steps * (Pip + Gap) - Gap, Pip + 4);
		FocusEntered += QueueRedraw;
		FocusExited += QueueRedraw;
		MouseEntered += () => GrabFocus();
		Settings.Changed += QueueRedraw;
	}

	public override void _ExitTree() => Settings.Changed -= QueueRedraw;

	public override void _Draw()
	{
		var lit = HasFocus();
		var on = Switch ? (Value > 0 ? 1 : 0) : (int)MathF.Round(Value * Steps);
		var y = (Size.Y - Pip) / 2;
		for (var i = 0; i < Count; i++)
		{
			var r = new Rect2(i * (Pip + Gap), y, Pip, Pip);
			var full = i < on;
			var c = full ? Ui.Gold : new Color("4a4256");
			if (!lit)
				c = Ui.Shade(c, full ? 0.8f : 0.85f);
			DrawRect(r, full ? c : Ui.A(c, 0.6f), filled: full);
			if (!full)
				DrawRect(r.Grow(-0.5f), c, filled: false, width: 1);
		}
	}

	public override void _GuiInput(InputEvent e)
	{
		switch (e)
		{
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click:
				if (Switch)
					Flip();
				else
					Settings.Set(Key, Math.Clamp(MathF.Floor(click.Position.X / (Pip + Gap)) + 1, 0, Steps) / Steps);
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } when !Switch:
				Settings.Set(Key, 0f);
				break;
			default:
				if (e.IsActionPressed("ui_left", allowEcho: true))
					Step(-1);
				else if (e.IsActionPressed("ui_right", allowEcho: true))
					Step(1);
				else if (Switch && e.IsActionPressed("ui_accept"))
					Flip();
				else
					return;
				break;
		}
		AcceptEvent();
	}

	void Step(int by)
	{
		if (Switch)
			Settings.Set(Key, by > 0);
		else
			Settings.Set(Key, Math.Clamp(MathF.Round(Value * Steps) + by, 0, Steps) / Steps);
	}

	void Flip() => Settings.Set(Key, Value <= 0);
}
