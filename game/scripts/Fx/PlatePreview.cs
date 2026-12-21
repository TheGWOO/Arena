using Arena.Core.Content;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A sheet of every spell's plate, plus an upgrade and a range bonus, for the visual to judge them at the game's own
/// scale: <c>godot --path game res://scripts/Fx/plates.tscn -- --shot FILE</c> saves it and quits; <c>--short</c> draws
/// the shop's shorter plates. Not part of the game.
/// </summary>
public partial class PlatePreview : Node2D
{
	float height = SpellPlate.PlateSize.Y;

	public override async void _Ready()
	{
		var content = GameContent.Load(new GodotContent());
		RenderingServer.SetDefaultClearColor(new Color("141017"));
		var args = OS.GetCmdlineUserArgs();
		if (args.Contains("--short"))
			height = 100;
		var i = 0;
		if (args.Contains("--relics"))
		{
			// 14 a page: --relics N shows page N (relics, then pacts, then packs)
			var page = int.TryParse(args[Array.IndexOf(args, "--relics") + 1], out var n) ? n : 0;
			var all = new List<Action<RelicPlate>>();
			all.AddRange(content.Relics.Values.Select(r => (Action<RelicPlate>)(p => p.Setup(r))));
			all.AddRange(content.Shop.Pacts.Select(c => (Action<RelicPlate>)(p => p.SetupPact(c))));
			all.AddRange(content.Shop.Packs.Select(k => (Action<RelicPlate>)(p => p.SetupPack(k))));
			foreach (var setup in all.Skip(page * 14).Take(14))
				setup(Place(new RelicPlate(), i++));
		}
		else if (args.Contains("--doors"))
		{
			foreach (var t in content.Tableaux.Take(14))
				Place(new DoorPlate(), i++).Setup(t, content);
		}
		else
		{
			foreach (var s in content.Spells.Values)
				Add(s, null, 0, i++);
			var jav = content.Spells["javelot"];
			Add(jav with { RangeMax = jav.RangeMax + 1, Base = jav.Base + 4 }, jav, 0, i++);
			Add(jav, null, 2, i++);
		}
		var at = Array.IndexOf(args, "--shot");
		if (at < 0 || at + 1 >= args.Length)
			return;
		await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GetViewport().GetTexture().GetImage().SavePng(args[at + 1]);
		GetTree().Quit();
	}

	T Place<T>(T plate, int i) where T : Control
	{
		plate.Position = new Vector2(10 + i % 7 * 90, 12 + i / 7 * 132);
		if (plate is RelicPlate r)
			r.Height = height;
		AddChild(plate);
		return plate;
	}

	void Add(SpellDef s, SpellDef? was, int bonus, int i)
	{
		var plate = new SpellPlate { Position = new Vector2(10 + i % 7 * 90, 12 + i / 7 * 132), Height = height };
		AddChild(plate);
		plate.Setup(s, was, bonus);
	}
}
