using Arene.Core;
using Arene.Core.Content;
using Godot;

namespace Arene.Game;

/// <summary>
/// Entry point: prints the core's banner and loads the content. Options (after "--"): <c>--smoke</c> boots, loads and
/// validates all content, then quits with a non-zero code on any problem (used by <c>tools/check.ps1</c>).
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

		if (OS.GetCmdlineUserArgs().Contains("--smoke"))
		{
			GD.Print($"content: {Content.Problems.Count} problems");
			GetTree().Quit(Content.Problems.Count == 0 ? 0 : 1);
			return;
		}

		// Placeholder until the first prototype: the arena is not built yet.
		AddChild(new Label
		{
			Text = $"Arène (nom de code) : grille {Content.Rules.GridSize}×{Content.Rules.GridSize}, {Content.Rules.ActionPoints} PA",
			Position = new Vector2(64, 64),
		});
	}
}
