using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A stand-in board to judge the kit's victory, the antechamber and the tableau change at the game's own scale,
/// without a fight: <c>godot --path game res://scripts/Fx/kit.tscn -- --phase victory|loot|shop|doors|arrive --at MS
/// --shot FILE</c> plays the phase and saves the frame <c>MS</c> after it starts. Without <c>--shot</c> it loops
/// victory, loot and arrive. Not part of the game.
/// </summary>
public partial class KitPreview : Node2D
{
	const int N = 7;
	static readonly Vector2 Origin = new(Ui.BX, Ui.BY);
	static readonly float C = Ui.C;

	Backdrop backdrop = null!;
	BoardStandIn board = null!;
	Label word = null!;
	Control queue = null!, hpBar = null!, room = null!;
	Lamp lamp = null!;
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
		queue = new ColorRect { Position = new Vector2(472, 26), Size = new Vector2(160, 116), Color = Ui.Panel };
		AddChild(queue);
		hpBar = new ColorRect { Position = new Vector2(186, 8), Size = new Vector2(226, 5), Color = new Color("c0393b") };
		AddChild(hpBar);
		board = new BoardStandIn();
		AddChild(board);
		room = new Control { Size = new Vector2(Ui.W, Ui.H), MouseFilter = Control.MouseFilterEnum.Ignore };
		AddChild(room);
		lamp = new Lamp { Position = new Vector2(Ui.W / 2 - 7, 0), Modulate = Colors.Transparent };
		AddChild(lamp);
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

		var args = OS.GetCmdlineUserArgs();
		string? Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
		phase = Arg("--phase") ?? "victory";
		content = GameContent.Load(new GodotContent());
		var shot = Arg("--shot");
		var at = int.Parse(Arg("--at") ?? "400");
		await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
		if (shot == null)
		{
			while (IsInsideTree())
			{
				Play("victory");
				await ToSignal(GetTree().CreateTimer(2.0), SceneTreeTimer.SignalName.Timeout);
				Play("loot");
				await ToSignal(GetTree().CreateTimer(2.0), SceneTreeTimer.SignalName.Timeout);
				Play("arrive");
				await ToSignal(GetTree().CreateTimer(1.6), SceneTreeTimer.SignalName.Timeout);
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

	GameContent content = null!;

	/// <summary>The world that slides: the board (canvas pixels here, so the canvas's shift).</summary>
	(CanvasItem, float)[] World => [(board, Kit.CanvasShift)];

	void Play(string which)
	{
		phase = which;
		phaseStart = Time.GetTicksMsec();
		var t = CreateTween().SetParallel(true);
		t.TweenInterval(0.001);
		if (which == "victory")
		{
			Clear();
			Reset();
			word.Visible = true;
			word.Modulate = Colors.White;
			Kit.Victory(t, word, Kit.VictoryEndMs(2), Kit.VictoryFoilMs);
			Kit.Hop(t, figs[^1]);
			backdrop.To(t, Backdrop.Victory, 500);
			var away = CreateTween().SetParallel(true);
			away.TweenInterval(Kit.VictoryAwayMs / 1000.0);
			away.Chain();
			Leave(away);
			return;
		}
		if (which == "arrive")
		{
			// The arches lie down; the next arena slides in, the figurines drop, the hero after a beat.
			word.Visible = false;
			if (lamp.Modulate.A == 0)
				Leave(t);
			for (var i = 0; i < room.GetChildCount(); i++)
				if (room.GetChild(i) is Control c && c is not Shelf)
					Kit.Leave(t, c, i);
			Kit.SlideOut(t, lamp, new Vector2(0, -24));
			Kit.Arrive(t, backdrop, World);
			Kit.SlideIn(t, hpBar, new Vector2(0, -24), Kit.ArriveMs - Kit.SlideInMs);
			Kit.SlideIn(t, queue, new Vector2(24, 0), Kit.ArriveMs - Kit.SlideInMs);
			var d = CreateTween().SetParallel(true);
			d.TweenInterval(Kit.ArriveMs * 0.6 / 1000);
			d.Chain();
			for (var i = 0; i < figs.Count; i++)
				Kit.Drop(d, figs[i], i, figs.Count, heroLast: true);
			return;
		}
		// The antechamber's screens, reached at once (the board already away).
		word.Visible = false;
		if (lamp.Modulate.A == 0)
			Leave(t, instant: true);
		Clear();
		var cards = new List<Control>();
		if (which == "loot")
		{
			var spells = content.Spells.Values.Skip(3).Take(3).ToList();
			cards.AddRange(Row(spells.Count, 218, i => { var p = new SpellPlate(); p.Setup(spells[i]); return p; }));
		}
		else if (which == "shop")
		{
			var spells = content.Spells.Values.Skip(6).Take(1).ToList();
			var relics = content.Relics.Values.Take(2).ToList();
			cards.AddRange(Row(3, 24 + SpellPlate.PlateSize.Y, i =>
			{
				if (i == 0) { var p = new SpellPlate(); p.Setup(spells[0]); return p; }
				var r = new RelicPlate(); r.Setup(relics[i - 1]); return r;
			}));
			cards.AddRange(Row(2, 168 + SpellPlate.PlateSize.Y, i =>
			{
				var r = new RelicPlate();
				if (i == 0) r.SetupPack(content.Shop.Packs[0]); else r.SetupPact(content.Shop.Pacts[0]);
				return r;
			}));
			room.AddChild(new ColorRect { Position = new Vector2(480, 120), Size = new Vector2(150, 30), Color = Ui.Panel });
			room.AddChild(new ColorRect { Position = new Vector2(480, 158), Size = new Vector2(150, 30), Color = Ui.Panel });
		}
		else if (which == "doors")
		{
			var doors = content.Tableaux.Skip(1).Take(2).ToList();
			cards.AddRange(Row(2, 236, i => { var p = new DoorPlate(); p.Setup(doors[i], content); return p; }, 30));
		}
		for (var i = 0; i < cards.Count; i++)
			Kit.Deal(t, cards[i], i, cards.Count, Colors.White);
	}

	/// <summary>The fight's pieces leave: the board slides away, the HP bar and the queue slide off, the lamp comes down.</summary>
	void Leave(Tween t, bool instant = false)
	{
		Kit.Away(t, backdrop, World);
		Kit.SlideOut(t, hpBar, new Vector2(0, -24));
		Kit.SlideOut(t, queue, new Vector2(24, 0));
		Kit.SlideIn(t, lamp, new Vector2(0, -24), Kit.LampDelayMs);
		if (instant)
			t.SetSpeedScale(50);
	}

	/// <summary><paramref name="n"/> cards on a shelf whose top is at <paramref name="foot"/>, centred on the screen.</summary>
	List<Control> Row(int n, float foot, Func<int, Control> make, float gap = 14)
	{
		var cards = Enumerable.Range(0, n).Select(make).ToList();
		var w = cards.Sum(c => c.GetCombinedMinimumSize().X > 0 ? c.GetCombinedMinimumSize().X : SpellPlate.PlateSize.X) + gap * (n - 1);
		var x = Mathf.Round((Ui.W - w) / 2);
		room.AddChild(new Shelf { Position = new Vector2(x - 12, foot), Size = new Vector2(w + 24, Shelf.Height) });
		foreach (var c in cards)
		{
			room.AddChild(c);
			var size = c.GetCombinedMinimumSize();
			if (size.X <= 0)
				size = SpellPlate.PlateSize;
			c.Size = size;
			c.Position = new Vector2(x, foot - size.Y);
			x += size.X + gap;
		}
		return cards;
	}

	void Clear()
	{
		foreach (var c in room.GetChildren())
			c.QueueFree();
	}

	void Reset()
	{
		foreach (var f in figs)
			f.Visible = true;
		board.Position = Vector2.Zero;
		board.RemoveMeta("fx_world");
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
