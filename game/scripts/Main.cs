using Arena.Core;
using Arena.Core.Content;
using Arena.Game.Shell;
using Godot;

namespace Arena.Game;

/// <summary>
/// Entry point and the application's flow (docs/design/flow.md): the splash opening into the menu, a run, the pause,
/// the settings, back to the menu. How the canvas fills the screen: <see cref="Display"/>; the settings:
/// <see cref="Settings"/>. F11 toggles full screen.
/// <para>
/// Options (after "--") for working on the game skip the menus and play in a 1280×720 window: <c>--smoke</c> boots,
/// validates all content and quits (non-zero on any problem; used by <c>tools/check.ps1</c>); <c>--tableau N</c>
/// starts the run on that fight (from 1); <c>--seed N</c> fixes the run's seed (the offers); <c>--kit bombe,runes</c>
/// gives spells and relics at the start (playtest); <c>--play "cell:3,4;idle;key:2;cell:3,3"</c> runs scripted input
/// through the real input path (steps listed on <see cref="FightScreen.RunScript"/>); <c>--screen loot|shop|doors</c>
/// plays the first fight out and goes to that screen (before any <c>--play</c>); <c>--trace</c> prints the fight's
/// state at each step; <c>--shot FILE</c> saves a screenshot once the script is done (or shortly after start) and
/// quits; <c>--window 1920x1200</c> sets the window's size (<c>full</c>: full screen), to check another ratio;
/// <c>--open menu|settings|pause</c> opens a screen of the shell instead (<c>menu</c> with its splash).
/// </para>
/// </summary>
public partial class Main : Node
{
	/// <summary>The options for working on the game: they skip the menus and play in a window.</summary>
	static readonly string[] DevOptions = ["--screen", "--play", "--shot", "--seed", "--tableau", "--kit", "--trace", "--window", "--open"];

	/// <summary>The cut between two screens of the shell: the veil closes, the screens swap, it opens.</summary>
	const double CutSeconds = 0.14;

	GameContent content = null!;
	CanvasLayer layer = null!;
	Menu? menu;
	FightScreen? run;
	PauseMenu? pause;
	SettingsPanel? settings;
	ColorRect veil = null!;
	bool cutting;

	public override void _Ready()
	{
		GD.Print($"{CoreInfo.Name} {CoreInfo.Version}");
		ProcessMode = ProcessModeEnum.Always;
		AddChild(new Display());
		Settings.Load();
		Settings.Changed += Apply;
		content = GameContent.Load(new GodotContent());
		foreach (var problem in content.Problems)
			GD.PrintErr(problem.ToString());

		var args = OS.GetCmdlineUserArgs();
		if (args.Contains("--smoke"))
		{
			GD.Print($"content: {content.Problems.Count} problems");
			GetTree().Quit(content.Problems.Count == 0 ? 0 : 1);
			return;
		}
		if (content.Problems.Count > 0)
		{
			AddChild(new Label { Text = "Contenu invalide :\n" + string.Join("\n", content.Problems), Position = new Vector2(40, 40) });
			return;
		}

		layer = new CanvasLayer { Layer = 50 };
		AddChild(layer);
		veil = Look.Veil(1);
		veil.Visible = false;
		layer.AddChild(veil);

		var dev = args.Any(DevOptions.Contains);
		if (Arg(args, "--window") == "full")
			Display.FullScreen = true;
		else if (dev)
			Display.Windowed(Arg(args, "--window") is { } w && w.Split('x') is [var ww, var hh] ? new Vector2I(int.Parse(ww), int.Parse(hh)) : new Vector2I(1280, 720));
		else
			Display.FullScreen = Settings.FullScreen;
		Apply();

		var open = Arg(args, "--open");
		if (!dev || open is "menu" or "settings")
		{
			ShowMenu(intro: !dev || open == "menu");
			if (open == "settings")
				ShowSettings();
			_ = Shot(Arg(args, "--shot"), open == "menu" ? Menu.IntroMs / 1000.0 + 0.3 : 0.6);
			return;
		}

		var tableau = int.TryParse(Arg(args, "--tableau"), out var t) ? t - 1 : 0;
		var seed = ulong.TryParse(Arg(args, "--seed"), out var n) ? n : (ulong)Time.GetUnixTimeFromSystem();
		var screen = StartRun(tableau, seed, Arg(args, "--kit")?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? []);
		if (open == "pause")
			Pause();
		var play = string.Join(";", new[] { ScreenScript(Arg(args, "--screen")), Arg(args, "--play") }.Where(s => !string.IsNullOrEmpty(s)));
		_ = Script(screen, play == "" ? null : play, Arg(args, "--shot"));
	}

	// ---- The screens ----

	void ShowMenu(bool intro)
	{
		menu = new Menu { Intro = intro };
		menu.Play += () => Cut(() => StartRun(0, (ulong)Time.GetUnixTimeFromSystem(), []));
		menu.OpenSettings += ShowSettings;
		menu.Quit += Quit;
		layer.AddChild(menu);
		layer.MoveChild(menu, 0);
	}

	FightScreen StartRun(int tableau, ulong seed, IReadOnlyList<string> kit)
	{
		menu?.QueueFree();
		menu = null;
		var screen = GD.Load<PackedScene>("res://scenes/fight.tscn").Instantiate<FightScreen>();
		screen.Setup(content, tableau, seed, kit);
		screen.ProcessMode = ProcessModeEnum.Pausable;
		AddChild(screen);
		Place(screen);
		run = screen;
		return screen;
	}

	/// <summary>Keeps the run on the canvas's safe area as the window changes.</summary>
	void Place(FightScreen screen)
	{
		void At() => screen.Position = Display.Safe.Position;
		At();
		Display.Changed += At;
		screen.TreeExiting += () => Display.Changed -= At;
	}

	void Pause()
	{
		if (run is null || pause is not null)
			return;
		GetTree().Paused = true;
		pause = new PauseMenu();
		pause.Resume += Resume;
		pause.OpenSettings += ShowSettings;
		pause.ToMenu += () => Cut(() =>
		{
			Resume();
			run?.QueueFree();
			run = null;
			ShowMenu(intro: false);
		});
		pause.Quit += Quit;
		layer.AddChild(pause);
		layer.MoveChild(veil, -1);
	}

	void Resume()
	{
		pause?.QueueFree();
		pause = null;
		GetTree().Paused = false;
	}

	void ShowSettings()
	{
		if (settings is not null)
			return;
		settings = new SettingsPanel();
		settings.Closed += () =>
		{
			settings = null;
			pause?.Focus();
			menu?.GrabPlay();
		};
		layer.AddChild(settings);
		layer.MoveChild(veil, -1);
	}

	/// <summary>A quick cut through the dark: <paramref name="swap"/> runs while the veil covers the canvas.</summary>
	void Cut(Action swap)
	{
		if (cutting)
			return;
		cutting = true;
		veil.Visible = true;
		veil.Modulate = Colors.Transparent;
		var tween = CreateTween();
		tween.TweenProperty(veil, "modulate", Colors.White, CutSeconds);
		tween.TweenCallback(Callable.From(swap));
		tween.TweenProperty(veil, "modulate", Colors.Transparent, CutSeconds);
		tween.TweenCallback(Callable.From(() =>
		{
			veil.Visible = false;
			cutting = false;
		}));
	}

	void Quit() => GetTree().Quit();

	/// <summary>Applies the settings the shell owns: the window's mode and the master volume.</summary>
	static void Apply()
	{
		if (!OS.GetCmdlineUserArgs().Any(DevOptions.Contains))
			Display.FullScreen = Settings.FullScreen;
		AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Master"), Mathf.LinearToDb(Settings.Master));
	}

	/// <summary>
	/// Échap in a run: the run takes it while it has something to cancel (its run panel, a replacement, a selected
	/// spell); otherwise it opens the pause. Read here, before the run sees the key.
	/// </summary>
	public override void _Input(InputEvent e)
	{
		if (run is null || pause is not null || settings is not null || cutting || !e.IsActionPressed("ui_cancel"))
			return;
		if (run.RunOpen || run.Pending is not null || run.Selected is not null)
			return;
		Pause();
		GetViewport().SetInputAsHandled();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 })
		{
			Display.FullScreen = !Display.FullScreen;
			Settings.Set("full_screen", Display.FullScreen);
			GetViewport().SetInputAsHandled();
			return;
		}
		if (pause is null || settings is not null || cutting || !e.IsActionPressed("ui_cancel"))
			return;
		Resume();
		GetViewport().SetInputAsHandled();
	}

	// ---- Working on the game ----

	/// <summary>The steps that reach a screen after the run's first fight: <c>loot</c>, <c>shop</c> or <c>doors</c>.</summary>
	static string? ScreenScript(string? name)
	{
		const string loot = "auto;idle;wait:0.5";
		const string shop = loot + ";keyname:Space;wait:0.6";
		return name switch
		{
			null => null,
			"loot" => loot,
			"shop" => shop,
			"doors" => shop + ";keyname:Space;wait:0.6",
			_ => throw new ArgumentException($"--screen: unknown screen '{name}' (loot, shop, doors)"),
		};
	}

	async Task Script(FightScreen screen, string? script, string? shot)
	{
		if (script is not null)
		{
			await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
			await screen.RunScript(script);
		}
		await Shot(shot, 0.6);
	}

	async Task Shot(string? shot, double after)
	{
		if (shot is null)
			return;
		await ToSignal(GetTree().CreateTimer(after), SceneTreeTimer.SignalName.Timeout);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GD.Print($"display: window {DisplayServer.WindowGetSize()} canvas {Display.Size} scale {Display.Scale}");
		GetViewport().GetTexture().GetImage().SavePng(shot);
		GD.Print($"shot: {shot}");
		GetTree().Quit();
	}

	static string? Arg(string[] args, string name)
	{
		var i = Array.IndexOf(args, name);
		return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
	}
}
