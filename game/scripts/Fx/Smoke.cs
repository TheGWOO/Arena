using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The arena's smoke (<c>shaders/swirl.gdshader</c>) over the whole window, margins included, so a window that is not
/// 16:9 shows more of the place, never a band of another colour. It covers its viewport's visible rect, whatever its
/// parent's offset, even one set after it is ready (the shell lays scenes at <c>Display.Safe</c>), and keeps the ink's
/// sampling grid centred. Put it behind everything; the stage's viewport above it is transparent.
/// Drive it through <see cref="Backdrop"/> (<see cref="Material"/>) and the fight's <c>t</c> and <c>heat</c>.
/// </summary>
[GlobalClass]
public sealed partial class Smoke : ColorRect
{
	public new ShaderMaterial Material => (ShaderMaterial)base.Material;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		base.Material ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/swirl.gdshader") };
	}

	Rect2 fitted;

	// Checked each frame: the window's size and where its parent was laid can both change after _Ready.
	public override void _Process(double delta)
	{
		var rect = GetViewport().GetVisibleRect();
		var parent = GetParentControl()?.GlobalPosition ?? (GetParent() as Node2D)?.GlobalPosition ?? Vector2.Zero;
		var key = new Rect2(rect.Position - parent, rect.Size);
		if (key == fitted)
			return;
		fitted = key;
		Fit(rect);
	}

	void Fit(Rect2 rect)
	{
		// The shader samples four logical pixels per cell on each axis.
		var cells = (rect.Size / 4).Ceil();
		Size = cells * 4;
		GlobalPosition = (rect.Position + (rect.Size - Size) / 2).Round();
		Material.SetShaderParameter("cells", cells);
	}
}
