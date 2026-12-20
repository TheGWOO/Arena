using Arena.Core;
using Arena.Core.Content;
using Godot;

namespace Arena.Game;

/// <summary>
/// Entry point: prints the core's banner, loads the content and opens the fight (scenes/fight.tscn). Options (after
/// "--"): <c>--smoke</c> boots, validates all content and quits (non-zero on any problem; used by
/// <c>tools/check.ps1</c>); <c>--tableau N</c> starts the run on that fight (from 1); <c>--seed N</c> fixes the run's
/// seed (the offers); <c>--kit bombe,runes</c> gives spells and relics at the start (playtest); <c>--play "cell:3,4;idle;key:2;cell:3,3"</c>
/// runs scripted input through the real input path (steps listed on <see cref="FightScreen.RunScript"/>);
/// <c>--screen loot|shop|doors</c> plays the first fight out and goes to that screen (before any <c>--play</c>); <c>--trace</c>
/// prints the fight's state at each step; <c>--shot FILE</c> saves a screenshot once the script is done (or shortly
/// after start) and quits; <c>--window 1920x1200</c> sets the window's size (to check a layout at another ratio;
/// <c>--window full</c>: full screen).
/// F11 toggles full screen. How the canvas fills the window: <see cref="Shell.Display"/>.
/// </summary>
public partial class Main : Node
{
	public override void _Ready()
	{
		GD.Print($"{CoreInfo.Name} {CoreInfo.Version}");
		AddChild(new Shell.Display());
		var content = GameContent.Load(new GodotContent());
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

		// A dev option (a capture, a script, a chosen fight) plays in a 1280×720 window, or the one --window gives.
		if (Arg(args, "--window") == "full")
			Shell.Display.FullScreen = true;
		else if (args.Any(DevOptions.Contains))
			Shell.Display.Windowed(Arg(args, "--window") is { } w && w.Split('x') is [var ww, var hh] ? new Vector2I(int.Parse(ww), int.Parse(hh)) : new Vector2I(1280, 720));
		var tableau = int.TryParse(Arg(args, "--tableau"), out var t) ? t - 1 : 0;
		var seed = ulong.TryParse(Arg(args, "--seed"), out var n) ? n : (ulong)Time.GetUnixTimeFromSystem();
		var screen = GD.Load<PackedScene>("res://scenes/fight.tscn").Instantiate<FightScreen>();
		screen.Setup(content, tableau, seed, Arg(args, "--kit")?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? []);
		AddChild(screen);
		Shell.Display.Changed += () => screen.Position = Shell.Display.Safe.Position;
		screen.Position = Shell.Display.Safe.Position;
		var play = string.Join(";", new[] { ScreenScript(Arg(args, "--screen")), Arg(args, "--play") }.Where(s => !string.IsNullOrEmpty(s)));
		_ = Run(screen, play == "" ? null : play, Arg(args, "--shot"));
	}

	/// <summary>The options for working on the game: they skip the menus and play in a window.</summary>
	static readonly string[] DevOptions = ["--screen", "--play", "--shot", "--seed", "--tableau", "--kit", "--trace", "--window"];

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

	async Task Run(FightScreen screen, string? script, string? shot)
	{
		if (script is not null)
		{
			await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
			await screen.RunScript(script);
		}
		if (shot is null)
			return;
		await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GD.Print($"display: window {DisplayServer.WindowGetSize()} canvas {Shell.Display.Size} scale {Shell.Display.Scale} safe {Shell.Display.Safe}");
		GetViewport().GetTexture().GetImage().SavePng(shot);
		GD.Print($"shot: {shot}");
		GetTree().Quit();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventKey { Pressed: true, Keycode: Key.F11 })
			Shell.Display.FullScreen = !Shell.Display.FullScreen;
	}

	static string? Arg(string[] args, string name)
	{
		var i = Array.IndexOf(args, name);
		return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
	}
}
