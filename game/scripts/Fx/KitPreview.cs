using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A stand-in board to judge the kit's victory and tableau change at the game's own scale, without a fight:
/// <c>godot --path game res://scripts/Fx/kit.tscn -- --phase victory|reveal --at MS --shot FILE</c> plays the phase
/// and saves the frame <c>MS</c> after it starts. Without <c>--shot</c> it loops both phases. Not part of the game.
/// </summary>
public partial class KitPreview : Node2D
{
	const int N = 7;
	static readonly Vector2 Origin = new(Ui.BX, Ui.BY);
	static readonly float C = Ui.C;

	Backdrop backdrop = null!;
	BoardStandIn board = null!;
	ColorRect wipe = null!;
	Label word = null!;
	readonly List<Node2D> figs = [];
	double phaseStart;
	string phase = "victory";

	public override async void _Ready()
	{
		RenderingServer.SetDefaultClearColor(new Color("110e15"));
		var smoke = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/swirl.gdshader") };
		AddChild(new ColorRect { Size = new Vector2(Ui.W, Ui.H), Material = smoke, MouseFilter = Control.MouseFilterEnum.Ignore });
		backdrop = new Backdrop { Smoke = smoke };
		AddChild(backdrop);
		AddChild(new ColorRect { Position = new Vector2(8, 26), Size = new Vector2(160, 110), Color = Ui.Panel });
		AddChild(new ColorRect { Position = new Vector2(4, 304), Size = new Vector2(632, 52), Color = Ui.Panel });
		AddChild(new ColorRect { Position = new Vector2(472, 26), Size = new Vector2(160, 116), Color = Ui.Panel });
		board = new BoardStandIn();
		AddChild(board);
		foreach (var (sprite, cell) in new[] { ("brute", new Vector2I(5, 3)), ("lancer", new Vector2I(3, 1)), ("hero", new Vector2I(3, 6)) })
		{
			var f = new Sprite2D { Texture = GD.Load<Texture2D>($"res://art/sprites/{sprite}.png"), Centered = false, Scale = new Vector2(2, 2) };
			var stand = new Node2D { Position = Origin + new Vector2(cell.X * C + 3, cell.Y * C - 2) };
			stand.SetMeta("cell", cell);
			stand.AddChild(f);
			board.AddChild(stand);
			figs.Add(stand);
		}
		word = new Label { Text = "VICTOIRE", Position = Origin + new Vector2(0, 96), Size = new Vector2(N * C, 34), HorizontalAlignment = HorizontalAlignment.Center, Visible = false };
		word.AddThemeFontOverride("font", Ui.Pixel);
		word.AddThemeFontSizeOverride("font_size", 30);
		word.AddThemeColorOverride("font_color", Ui.Gold);
		word.AddThemeColorOverride("font_shadow_color", Colors.Black);
		AddChild(word);
		wipe = new ColorRect { Size = new Vector2(Ui.W, Ui.H), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
		AddChild(wipe);

		var args = OS.GetCmdlineUserArgs();
		string? Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
		phase = Arg("--phase") ?? "victory";
		var shot = Arg("--shot");
		var at = int.Parse(Arg("--at") ?? "400");
		await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
		if (shot == null)
		{
			while (IsInsideTree())
			{
				Play("victory");
				await ToSignal(GetTree().CreateTimer(2.2), SceneTreeTimer.SignalName.Timeout);
				Play("reveal");
				await ToSignal(GetTree().CreateTimer(2.2), SceneTreeTimer.SignalName.Timeout);
			}
			return;
		}
		Play(phase);
		await ToSignal(GetTree().CreateTimer(at / 1000.0), SceneTreeTimer.SignalName.Timeout);
		GetTree().Paused = true;
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GetViewport().GetTexture().GetImage().SavePng(shot);
		GetTree().Quit();
	}

	void Play(string which)
	{
		phase = which;
		phaseStart = Time.GetTicksMsec();
		var t = CreateTween().SetParallel(true);
		t.TweenInterval(0.001);
		if (which == "victory")
		{
			wipe.Visible = false;
			foreach (var f in figs)
				f.Visible = true;
			word.Visible = true;
			word.Modulate = Colors.White;
			Kit.Victory(t, word, Kit.VictoryEndMs(2), Kit.VictoryFoilMs);
			Kit.Hop(t, figs[^1]);
			backdrop.To(t, Backdrop.Victory, 500);
			backdrop.To(t, Backdrop.Between, 700, 1300);
			var cover = CreateTween();
			cover.TweenInterval(Kit.VictoryCoverMs / 1000.0);
			cover.TweenCallback(Callable.From(() =>
			{
				wipe.Visible = true;
				var c = CreateTween().SetParallel(true);
				Kit.Cover(c, wipe, new Rect2(Origin, N * C, N * C), new Rect2(Origin.X - 6, Origin.Y - 6, 636 - Origin.X + 6, N * C + 12));
			}));
			return;
		}
		// The next fight is live under the backs; they tip over onto it and the figurines drop, the hero after a beat.
		word.Visible = false;
		wipe.Visible = true;
		Kit.Reveal(t, wipe, new Rect2(Origin, N * C, N * C), new Rect2(Origin.X - 6, Origin.Y - 6, 636 - Origin.X + 6, N * C + 12));
		backdrop.To(t, Backdrop.Vortex, 220);
		backdrop.To(t, Backdrop.Calm, 800, Kit.RevealMs);
		var d = CreateTween().SetParallel(true);
		d.TweenInterval(Kit.RevealMs * 0.4 / 1000);
		d.Chain();
		for (var i = 0; i < figs.Count; i++)
			Kit.Drop(d, figs[i], i, figs.Count, heroLast: true);
	}

	public override void _Process(double delta)
	{
		var ms = Time.GetTicksMsec() - phaseStart;
		board.Ms = phase == "victory" ? ms : -1;
		board.QueueRedraw();
	}

	/// <summary>The board's tiles, lifted by the victory's breath; the figurines ride their tile.</summary>
	sealed partial class BoardStandIn : Node2D
	{
		public double Ms = -1;
		static readonly Vector2I Kill = new(5, 3);

		public override void _Draw()
		{
			DrawRect(new Rect2(Origin - new Vector2(6, 6), N * C + 12, N * C + 12), new Color("120f1a"));
			for (var y = 0; y < N; y++)
				for (var x = 0; x < N; x++)
				{
					var (lift, light) = Ms >= 0 ? Kit.Breath(Ms, new Vector2I(x, y), Kill) : (0f, 1f);
					var col = (x + y) % 2 == 1 ? new Color("38333f") : new Color("332e3a");
					col = new Color(col.R * light, col.G * light, col.B * light);
					var r = new Rect2(Origin + new Vector2(x * C, y * C - lift), C, C);
					DrawRect(r, col);
					DrawRect(new Rect2(r.Position, C, 1), new Color("46404f"));
				}
			foreach (var child in GetChildren().OfType<Node2D>())
			{
				var cell = child.GetMeta("cell").AsVector2I();
				var (lift, _) = Ms >= 0 ? Kit.Breath(Ms, cell, Kill) : (0f, 1f);
				child.GetChild<Sprite2D>(0).Position = new Vector2(0, -lift);
			}
		}
	}
}
