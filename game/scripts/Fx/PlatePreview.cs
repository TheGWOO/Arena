using Arena.Core.Content;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A sheet of every spell's plate, plus an upgrade and a range bonus, for the visual to judge them at the game's own
/// scale: <c>godot --path game res://scripts/Fx/plates.tscn -- --shot FILE</c> saves it and quits. Not part of the game.
/// </summary>
public partial class PlatePreview : Node2D
{
	public override async void _Ready()
	{
		var content = GameContent.Load(new GodotContent());
		RenderingServer.SetDefaultClearColor(new Color("141017"));
		var spells = content.Spells.Values.ToList();
		var i = 0;
		foreach (var s in spells)
			Add(s, null, 0, i++);
		var jav = content.Spells["javelot"];
		Add(jav with { RangeMax = jav.RangeMax + 1, Base = jav.Base + 4 }, jav, 0, i++);
		Add(jav, null, 2, i++);
		var args = OS.GetCmdlineUserArgs();
		var at = Array.IndexOf(args, "--shot");
		if (at < 0 || at + 1 >= args.Length)
			return;
		await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GetViewport().GetTexture().GetImage().SavePng(args[at + 1]);
		GetTree().Quit();
	}

	void Add(SpellDef s, SpellDef? was, int bonus, int i)
	{
		var plate = new SpellPlate { Position = new Vector2(10 + i % 7 * 90, 12 + i / 7 * 132) };
		AddChild(plate);
		plate.Setup(s, was, bonus);
	}
}
