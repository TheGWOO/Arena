using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The title and the main menu, one screen. At launch it opens as the splash: the smoke, the title and the hero rise
/// out of the dark, then the buttons slide in (<see cref="IntroMs"/> in all; any key or click skips to the end). Espace
/// or Entrée plays: the focus starts on "Jouer".
/// </summary>
public partial class Menu : Control
{
	/// <summary>From the first frame to the menu answering keys.</summary>
	public const int IntroMs = 1100;

	public event Action? Play;
	public event Action? OpenSettings;
	public event Action? Quit;

	/// <summary>Whether the menu opens as the splash (at launch), or at once (back from a run).</summary>
	public bool Intro { get; init; }

	ColorRect smoke = null!;
	Control title = null!;
	VBoxContainer buttons = null!;
	Button play = null!;
	Tween? intro;
	float t;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;
		smoke = Look.Smoke();
		AddChild(smoke);

		title = Look.Column(0, 10);
		title.MouseFilter = MouseFilterEnum.Ignore;
		var name = new Label { Text = "ARENA", ThemeTypeVariation = "PixelHuge", HorizontalAlignment = HorizontalAlignment.Center };
		name.AddThemeColorOverride("font_color", Ui.Gold);
		name.AddThemeColorOverride("font_shadow_color", new Color("5a2a12"));
		name.AddThemeConstantOverride("shadow_offset_y", 3);
		title.AddChild(name);
		var hero = new TextureRect
		{
			Texture = Ui.Sprite("hero"),
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			CustomMinimumSize = new Vector2(48, 64),
		};
		title.AddChild(hero);
		AddChild(title);
		Look.Keep(title, 58);

		buttons = Look.Column(0, 5);
		play = Look.Button("JOUER", () => Play?.Invoke(), gold: true, key: "ESPACE");
		buttons.AddChild(play);
		buttons.AddChild(Look.Button("RÉGLAGES", () => OpenSettings?.Invoke()));
		buttons.AddChild(Look.Button("QUITTER", () => Quit?.Invoke()));
		AddChild(buttons);
		Look.Keep(buttons, 206);

		if (Intro)
			RunIntro();
		else
			play.GrabFocus();
	}

	void RunIntro()
	{
		smoke.Modulate = Colors.Black;
		title.Modulate = Colors.Transparent;
		buttons.Modulate = Colors.Transparent;
		buttons.Position += new Vector2(0, 12);
		buttons.MouseFilter = MouseFilterEnum.Ignore;
		intro = CreateTween();
		intro.TweenProperty(smoke, "modulate", Colors.White, 0.5);
		intro.Parallel().TweenProperty(title, "modulate", Colors.White, 0.4).SetDelay(0.15);
		intro.Parallel().TweenProperty(title, "position:y", title.Position.Y, 0.5).From(title.Position.Y + 8)
			.SetDelay(0.15).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		intro.TweenInterval(0.25);
		intro.TweenProperty(buttons, "modulate", Colors.White, 0.2);
		intro.Parallel().TweenProperty(buttons, "position:y", buttons.Position.Y - 12, 0.2)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		intro.TweenCallback(Callable.From(EndIntro));
	}

	void EndIntro()
	{
		if (intro is null)
			return;
		intro = null;
		buttons.MouseFilter = MouseFilterEnum.Pass;
		play.GrabFocus();
	}

	/// <summary>Gives the keys back to the menu (after the settings closed).</summary>
	public void GrabPlay() => play.GrabFocus();

	/// <summary>The splash's skip: any key or click lands on the finished menu (without pressing anything).</summary>
	public override void _Input(InputEvent e)
	{
		if (intro is null || e is not (InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true }))
			return;
		intro.CustomStep(10);
		EndIntro();
		GetViewport().SetInputAsHandled();
	}

	public override void _Process(double delta)
	{
		t += (float)delta * 0.25f;
		((ShaderMaterial)smoke.Material).SetShaderParameter("t", t);
	}
}
