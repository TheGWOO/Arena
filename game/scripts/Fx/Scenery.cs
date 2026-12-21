using Arena.Core.Runs;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The still scenery behind the moving board. Its edges fade into the smoke. The pennants are in stage pixels
/// and stay with the stands during a shake. A change of room never holds up a deal or the next input.
/// </summary>
sealed partial class Scenery : Node2D
{
	static readonly (string Sky, Color Thread)[] Stands =
	[
		("crescent", new Color("f6ae66")),
		("eclipse", new Color("97cc9e")),
		("sun", new Color("f7a16d")),
	];

	public FightScreen Screen { get; set; } = null!;

	readonly Sprite2D painting = new() { Centered = false, ShowBehindParent = true };
	(string Room, int Stage, int Step, bool Boss) shown;
	float opacity;

	public override void _Ready()
	{
		Scale = Vector2.One * Ui.PX;
		painting.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scenery.gdshader") };
		AddChild(painting);
	}

	public override void _Process(double delta)
	{
		// The smoke fills the viewport. The painting stays centred on the same safe area as the grid.
		GlobalPosition = Screen.GlobalPosition;
		var run = Screen.Run;
		var stage = run.Stage % Stands.Length;
		var room = !Screen.Flow.Between ? Stands[stage].Sky
			: run.Status is RunStatus.Shop or RunStatus.Pack ? "counter" : "";
		var next = (room, stage, run.Step, Screen.Fight.Tableau.Boss);
		if (room != "" && next != shown)
		{
			shown = next;
			painting.Texture = GD.Load<Texture2D>($"res://art/scenery/{room}.png");
			painting.Scale = room == "counter" ? Vector2.One / Ui.PX : Vector2.One;
			opacity = 0;
			QueueRedraw();
		}
		// Leave room for the vortex as the board moves, then let the sky show through on landing.
		var level = room switch
		{
			"" => 0,
			"counter" => 0.82f,
			_ => 0.88f * (1 - Math.Clamp(Math.Abs(Screen.WorldShift.X) / Ui.W, 0, 1)),
		};
		opacity = Mathf.MoveToward(opacity, level, (float)delta * 6);
		Modulate = Ui.A(Colors.White, opacity);
	}

	public override void _Draw()
	{
		if (shown.Room is null or "" or "counter")
			return;
		Pennant(23, 86);
		Pennant(286, 85);
	}

	void Pennant(int x, int y)
	{
		var thread = Stands[shown.Stage].Thread;
		BossCrest.Draw(this, shown.Stage, x - 4, y + 6, thread);
		// A light per fight behind the player, then a crown when the boss steps in.
		for (var i = 0; i < Math.Min(shown.Step, 2); i++)
			Ui.R(this, x - 4 + i * 6, y + 20, 2, 2, Ui.Gold);
		if (!shown.Boss)
			return;
		for (var i = -7; i <= 7; i++)
		{
			var height = Math.Abs(i) switch { 0 or 7 => 8, 1 or 6 => 6, 4 => 3, _ => 4 };
			Ui.R(this, x + i, y - height, 1, height, new Color("bc6238"));
			Ui.R(this, x + i, y - height, 1, 1, thread);
		}
		Ui.R(this, x - 7, y - 2, 15, 1, Ui.Gold);
	}
}
