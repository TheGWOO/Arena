using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The look of the shell's screens, as the visual means them, with the real theme and pieces (the shell builds the
/// real ones): <c>godot --path game res://scripts/Fx/shell.tscn -- --screen menu|intro|pause|settings|end|won --at MS
/// --shot FILE</c>. docs/design/graphic-grammar.md, "The shell's screens". Not part of the game.
/// </summary>
public partial class ShellPreview : Node2D
{
	Backdrop backdrop = null!;
	Control ui = null!;

	public override async void _Ready()
	{
		RenderingServer.SetDefaultClearColor(new Color("0b0810"));
		var smoke = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/swirl.gdshader") };
		AddChild(new ColorRect { Size = new Vector2(Ui.W, Ui.H), Material = smoke, MouseFilter = Control.MouseFilterEnum.Ignore });
		backdrop = new Backdrop { Smoke = smoke };
		AddChild(backdrop);
		ui = new Control { Size = new Vector2(Ui.W, Ui.H), Theme = GD.Load<Theme>("res://ui/theme.tres") };
		AddChild(ui);

		var args = OS.GetCmdlineUserArgs();
		string? Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
		var screen = Arg("--screen") ?? "menu";
		var at = int.Parse(Arg("--at") ?? "300");
		var t = CreateTween().SetParallel(true);
		t.TweenInterval(0.001);
		switch (screen)
		{
			case "menu": Menu(t, intro: false); break;
			case "intro": Menu(t, intro: true); break;
			case "pause": Pause(); break;
			case "settings": Settings(); break;
			case "end": End(won: false); break;
			case "won": End(won: true); break;
		}
		var shot = Arg("--shot");
		if (shot == null)
			return;
		await ToSignal(GetTree().CreateTimer(at / 1000.0), SceneTreeTimer.SignalName.Timeout);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GetViewport().GetTexture().GetImage().SavePng(shot);
		GetTree().Quit();
	}

	/// <summary>The menu is the antechamber before the first fight: warm, lamp-lit, the hero on a pedestal.</summary>
	void Menu(Tween t, bool intro)
	{
		Warm();
		ui.AddChild(new Lamp { Position = new Vector2(Ui.W / 2 - 7, 0) });
		var mark = new Wordmark();
		ui.AddChild(mark);
		mark.Size = mark.GetCombinedMinimumSize();
		mark.Position = new Vector2(Mathf.Round((Ui.W - mark.Size.X) / 2), 46);
		// The hero on its pedestal, in the lamp's pool.
		var hero = new TextureRect { Texture = GD.Load<Texture2D>("res://art/sprites/hero.png"), Scale = new Vector2(3, 3), TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
		ui.AddChild(hero);
		hero.Position = new Vector2(Mathf.Round(Ui.W / 2f - hero.Texture.GetWidth() * 1.5f), 214 - hero.Texture.GetHeight() * 3);
		ui.AddChild(new Shelf { Position = new Vector2(Ui.W / 2 - 40, 214), Size = new Vector2(80, Shelf.Height) });

		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 8);
		var settings = Slab("gear", "");
		var play = Slab("play", "ESPACE", gold: true);
		play.CustomMinimumSize = new Vector2(150, 0);
		var quit = Slab("power", "");
		row.AddChild(settings);
		row.AddChild(play);
		row.AddChild(quit);
		ui.AddChild(row);
		row.Size = row.GetCombinedMinimumSize();
		row.Position = new Vector2(Mathf.Round((Ui.W - row.Size.X) / 2), 252);
		play.GrabFocus();
		if (!intro)
			return;
		mark.Intro(t);
		var cards = new Control[] { settings, play, quit };
		var deal = CreateTween().SetParallel(true);
		deal.TweenInterval(Wordmark.IntroMs(Wordmark.CodeName.Length) * 0.55 / 1000);
		deal.Chain();
		for (var i = 0; i < cards.Length; i++)
			Kit.Deal(deal, cards[i], i, cards.Length, Colors.White);
	}

	/// <summary>Pause: a veil over the fight, one column of slabs: resume, settings, menu, quit.</summary>
	void Pause()
	{
		Fight();
		Veil();
		var column = Column(Slab("play", "ÉCHAP"), Slab("gear", ""), Slab("home", ""), Slab("power", ""));
		((Button)column.GetChild(0).GetChild(0)).GrabFocus();
	}

	/// <summary>Settings: a glyph a row, a slider or a box, no words; back with Échap.</summary>
	void Settings()
	{
		Fight();
		Veil();
		var panel = new PanelContainer { ThemeTypeVariation = "MenuPanel" };
		var rows = new VBoxContainer();
		rows.AddThemeConstantOverride("separation", 8);
		panel.AddChild(rows);
		HSlider? first = null;
		foreach (var (glyph, value) in new[] { ("speaker", 0.8), ("note", 0.6), ("spark", 0.9), ("shake", 0.5) })
		{
			var line = new HBoxContainer();
			line.AddThemeConstantOverride("separation", 10);
			line.AddChild(new TextureRect { Texture = Glyphs.Texture(glyph, Ui.Dim), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(14, 14) });
			var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = value, CustomMinimumSize = new Vector2(140, 14), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
			first ??= slider;
			line.AddChild(slider);
			rows.AddChild(line);
		}
		foreach (var (glyph, on) in new[] { ("screen", true), ("full", true) })
		{
			var line = new HBoxContainer();
			line.AddThemeConstantOverride("separation", 10);
			line.AddChild(new TextureRect { Texture = Glyphs.Texture(glyph, Ui.Dim), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(14, 14) });
			line.AddChild(new CheckBox { ButtonPressed = on, CustomMinimumSize = new Vector2(0, 14), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
			rows.AddChild(line);
		}
		rows.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
		rows.AddChild(Slab("back", "ÉCHAP"));
		ui.AddChild(panel);
		panel.Size = panel.GetCombinedMinimumSize();
		panel.Position = ((new Vector2(Ui.W, 304) - panel.Size) / 2).Round();
		first?.GrabFocus();
	}

	/// <summary>The end of a run: the word stamped, the run in three figures, then again or the menu.</summary>
	void End(bool won)
	{
		if (won)
			Warm();
		else
			Fight();
		Veil();
		var word = new Label { Text = won ? "VICTOIRE" : "DÉFAITE", ThemeTypeVariation = "PixelHuge", HorizontalAlignment = HorizontalAlignment.Center };
		word.AddThemeColorOverride("font_color", won ? Ui.Gold : Ui.Red);
		word.AddThemeColorOverride("font_shadow_color", Colors.Black);
		word.AddThemeConstantOverride("shadow_offset_y", 3);
		var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		column.AddThemeConstantOverride("separation", 14);
		column.AddChild(word);
		var stats = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		stats.AddThemeConstantOverride("separation", 18);
		stats.AddChild(Stat("flag", won ? "7/7" : "4/7", Ui.Text));
		stats.AddChild(Stat("explosion", "12 450", Ui.Gold));
		stats.AddChild(Stat("coin", "23", Ui.Gold));
		column.AddChild(stats);
		var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		actions.AddThemeConstantOverride("separation", 8);
		var again = Slab("play", "ESPACE", gold: true);
		again.CustomMinimumSize = new Vector2(150, 0);
		actions.AddChild(again);
		actions.AddChild(Slab("home", "ÉCHAP"));
		column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
		column.AddChild(actions);
		ui.AddChild(column);
		column.Size = column.GetCombinedMinimumSize();
		column.Position = ((new Vector2(Ui.W, 304) - column.Size) / 2).Round();
		again.GrabFocus();
		var t = CreateTween();
		Kit.Stamp(t, word);
	}

	static Control Stat(string glyph, string value, Color colour)
	{
		var box = new HBoxContainer();
		box.AddThemeConstantOverride("separation", 5);
		box.AddChild(new TextureRect { Texture = Glyphs.Texture(glyph, colour), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(14, 20) });
		var label = new Label { Text = value, ThemeTypeVariation = "PixelBig" };
		label.AddThemeColorOverride("font_color", colour);
		box.AddChild(label);
		return box;
	}

	/// <summary>A menu slab: a glyph and, if any, its key.</summary>
	static Button Slab(string glyph, string key, bool gold = false) => new()
	{
		ThemeTypeVariation = gold ? "MenuGold" : "MenuButtonSlab",
		Icon = Glyphs.Texture(glyph),
		Text = key,
		CustomMinimumSize = new Vector2(key == "" ? 40 : 0, 32),
		IconAlignment = key == "" ? HorizontalAlignment.Center : HorizontalAlignment.Left,
	};

	Control Column(params Button[] buttons)
	{
		var panel = new PanelContainer { ThemeTypeVariation = "MenuPanel" };
		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 6);
		foreach (var b in buttons)
		{
			b.CustomMinimumSize = new Vector2(120, 32);
			column.AddChild(b);
		}
		panel.AddChild(column);
		ui.AddChild(panel);
		panel.Size = panel.GetCombinedMinimumSize();
		panel.Position = ((new Vector2(Ui.W, 304) - panel.Size) / 2).Round();
		return panel;
	}

	void Warm()
	{
		backdrop.Warm = 1;
		backdrop.Lamp = 1;
		backdrop.Spin = Backdrop.Between.Spin;
	}

	/// <summary>A stand-in fight behind a veil: the board and the bottom bar's slabs.</summary>
	void Fight()
	{
		var board = new ColorRect { Position = new Vector2(Ui.BX - 6, Ui.BY - 6), Size = new Vector2(Ui.N * Ui.C + 12, Ui.N * Ui.C + 12), Color = new Color("120f1a") };
		ui.AddChild(board);
		for (var y = 0; y < Ui.N; y++)
			for (var x = 0; x < Ui.N; x++)
				ui.AddChild(new ColorRect { Position = new Vector2(Ui.BX + x * Ui.C, Ui.BY + y * Ui.C), Size = new Vector2(Ui.C - 2, Ui.C - 2), Color = (x + y) % 2 == 1 ? new Color("38333f") : new Color("332e3a") });
		ui.AddChild(new ColorRect { Position = new Vector2(4, 304), Size = new Vector2(632, 52), Color = Ui.Panel });
		ui.AddChild(new ColorRect { Position = new Vector2(8, 26), Size = new Vector2(160, 34), Color = Ui.Panel });
		ui.AddChild(new ColorRect { Position = new Vector2(472, 26), Size = new Vector2(160, 116), Color = Ui.Panel });
	}

	void Veil() => ui.AddChild(new Panel { ThemeTypeVariation = "Veil", Size = new Vector2(Ui.W, Ui.H), MouseFilter = Control.MouseFilterEnum.Ignore });
}
