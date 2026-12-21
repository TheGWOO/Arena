using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// How the game fills the screen (docs/design/flow.md, "Display"). The canvas is 640×360 (<see cref="Base"/>) and the
/// window scales it with no bars: by a whole number when that loses little room (every pixel square), else by the exact
/// fraction that fits; the other axis grows (aspect <c>expand</c>). The viewport is thus at least 640×360 and the
/// screens lay out on <see cref="Safe"/>, the 640×360 rectangle at its centre; the margins around it are backdrop.
/// </summary>
public partial class Display : Node
{
	public static readonly Vector2I Base = new(640, 360);

	/// <summary>A whole scale is kept while it shows at least this share of what the exact fit would.</summary>
	const float WholeEnough = 0.85f;

	/// <summary>The visible canvas, in canvas pixels: <see cref="Base"/> or larger along one axis or both.</summary>
	public static Vector2 Size { get; private set; } = Base;

	/// <summary>The 640×360 rectangle every screen must hold, centred in <see cref="Size"/>, on whole pixels.</summary>
	public static Rect2 Safe => new(((Size - (Vector2)Base) / 2).Floor(), Base);

	/// <summary>Window pixels per canvas pixel.</summary>
	public static float Scale { get; private set; } = 1;

	/// <summary>Raised after <see cref="Size"/> or <see cref="Scale"/> changed.</summary>
	public static event Action? Changed;

	static Window? root;
	static Vector2I fitted;

	public override void _EnterTree()
	{
		root = GetTree().Root;
		root.ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;
		root.ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
		ProcessMode = ProcessModeEnum.Always;
		Fit();
	}

	// The window's size is watched every frame: its signal can come late or not at all after a mode change.
	public override void _Process(double delta) => Fit();

	static void Fit()
	{
		if (root is null || root.Size == fitted)
			return;
		var window = fitted = root.Size;
		var exact = Math.Min(window.X / (float)Base.X, window.Y / (float)Base.Y);
		var whole = MathF.Floor(exact);
		var keepWhole = whole >= 1 && whole / exact >= WholeEnough;
		// Godot's own integer stretch leaves its remainder as bars: the canvas is sized to the whole scale instead, and
		// the remainder (under one canvas pixel) is absorbed by the expand.
		root.ContentScaleStretch = Window.ContentScaleStretchEnum.Fractional;
		root.ContentScaleSize = keepWhole ? new Vector2I((int)(window.X / whole), (int)(window.Y / whole)) : Base;
		var scale = keepWhole ? whole : exact;
		var size = root.GetVisibleRect().Size;
		if (size == Size && scale == Scale)
			return;
		Size = size;
		Scale = scale;
		Changed?.Invoke();
	}

	public static bool FullScreen
	{
		get => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
		set
		{
			if (value == FullScreen)
				return;
			DisplayServer.WindowSetMode(value ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
			if (!value)
				Windowed(new Vector2I(1280, 720));
		}
	}

	/// <summary>A window of that size (shrunk to the screen if needed), centred on its screen.</summary>
	public static void Windowed(Vector2I size)
	{
		DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
		var screen = DisplayServer.WindowGetCurrentScreen();
		var area = DisplayServer.ScreenGetUsableRect(screen);
		size = new Vector2I(Math.Min(size.X, area.Size.X), Math.Min(size.Y, area.Size.Y));
		DisplayServer.WindowSetSize(size);
		DisplayServer.WindowSetPosition(OS.GetCmdlineUserArgs().Contains("--shot")
			? new Vector2I(25000, 25000) : area.Position + (area.Size - size) / 2);
	}
}
