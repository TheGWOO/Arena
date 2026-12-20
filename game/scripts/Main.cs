using Arena.Core;
using Arena.Core.Content;
using Arena.Core.Grid;
using Godot;

namespace Arena.Game;

/// <summary>
/// Entry point: prints the core's banner, loads the content and opens the round. Options (after "--"):
/// <c>--smoke</c> boots, validates all content and quits (non-zero on any problem; used by <c>tools/check.ps1</c>);
/// <c>--seed N</c> plays that seed; <c>--play "move:3,5;select:1;cast:0:3,4;hover:2,3;end"</c> runs scripted actions;
/// <c>--shot FILE</c> saves a screenshot shortly after and quits.
/// </summary>
public partial class Main : Node
{
	public static GameContent Content { get; private set; } = null!;

	public override void _Ready()
	{
		GD.Print($"{CoreInfo.Name} {CoreInfo.Version}");
		Content = GameContent.Load(new GodotContent());
		foreach (var problem in Content.Problems)
			GD.PrintErr(problem.ToString());

		var args = OS.GetCmdlineUserArgs();
		if (args.Contains("--smoke"))
		{
			GD.Print($"content: {Content.Problems.Count} problems");
			GetTree().Quit(Content.Problems.Count == 0 ? 0 : 1);
			return;
		}
		if (Content.Problems.Count > 0)
		{
			AddChild(new Label { Text = "Contenu invalide :\n" + string.Join("\n", Content.Problems), Position = new Vector2(40, 40) });
			return;
		}

		var seed = ulong.TryParse(Arg(args, "--seed"), out var s) ? s : (ulong)DateTime.Now.Ticks % 100_000;
		var screen = new ArenaScreen();
		screen.Setup(Content, seed);
		AddChild(screen);

		if (Arg(args, "--play") is { } script)
			Play(screen, script);
		if (Arg(args, "--shot") is { } shot)
			Shoot(shot);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventKey { Pressed: true, Keycode: Key.F11 })
		{
			var full = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
			DisplayServer.WindowSetMode(full ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
		}
	}

	static void Play(ArenaScreen screen, string script)
	{
		foreach (var step in script.Split(';', StringSplitOptions.RemoveEmptyEntries))
		{
			var parts = step.Split(':');
			switch (parts[0])
			{
				case "move":
					screen.Move(ParseCell(parts[1]));
					break;
				case "select":
					screen.Select(int.Parse(parts[1]));
					break;
				case "cast":
					screen.Cast(int.Parse(parts[1]), ParseCell(parts[2]));
					break;
				case "hover":
					screen.Hover(ParseCell(parts[1]));
					break;
				case "end":
					screen.EndTurn();
					break;
				default:
					GD.PrintErr($"--play: unknown step '{step}'");
					break;
			}
		}
	}

	async void Shoot(string file)
	{
		await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
		GetViewport().GetTexture().GetImage().SavePng(file);
		GD.Print($"shot: {file}");
		GetTree().Quit();
	}

	static Cell ParseCell(string text)
	{
		var xy = text.Split(',');
		return new Cell(int.Parse(xy[0]), int.Parse(xy[1]));
	}

	static string? Arg(string[] args, string name)
	{
		var i = Array.IndexOf(args, name);
		return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
	}
}
