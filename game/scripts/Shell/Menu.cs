using Arena.Core.Content;
using Arena.Game.Fx;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>Character prints on the same ink as the fight. Play stays focused throughout the skippable intro.</summary>
public partial class Menu : Control
{
	public event Action? Play;
	public event Action? OpenSettings;
	public event Action? Quit;
	public required IReadOnlyList<TrialStart> Samples { get; init; }
	public required TrialStart Selected { get; set; }
	readonly List<Button> choices = [];
	readonly List<Button> tabs = [];
	TrialStart? previous;
	int page;

	/// <summary>A hero was clicked: it is the hero of the next runs.</summary>
	public event Action<Arena.Core.Content.HeroDef>? HeroChosen;

	/// <summary>The heroes to choose from, and the one chosen (lit).</summary>
	public IReadOnlyList<Arena.Core.Content.HeroDef> Heroes { get; init; } = [];
	public Arena.Core.Content.HeroDef? Hero { get; set; }

	/// <summary>The heroes not open yet (docs/design/pool.md §9.2): a dark figure under a lock, no name, no click.</summary>
	public IReadOnlySet<Arena.Core.Content.HeroDef> Locked { get; init; } = new HashSet<Arena.Core.Content.HeroDef>();

	readonly List<(Arena.Core.Content.HeroDef Hero, TextureRect Figure, Label Name)> figures = [];

	/// <summary>Whether the menu opens as the splash (at launch), or at once (back from a run).</summary>
	public bool Intro { get; init; }

	/// <summary>From the first frame to the slabs standing.</summary>
	public static int IntroMs => (int)(Wordmark.IntroMs(Wordmark.CodeName.Length) * 0.55) + Kit.DealLeadMs + 2 * Kit.DealStaggerMs + Kit.DealMs;

	Control area = null!;
	Wordmark mark = null!;
	Button play = null!;
	readonly List<Tween> intro = [];

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;
		area = Look.SafeArea();
		AddChild(area);
		mark = new Wordmark();
		area.AddChild(mark);
		mark.Size = mark.GetCombinedMinimumSize();
		var classic = Samples.Count == 0;
		var centre = classic ? Display.Base.X / 2f : 169;
		mark.Position = new Vector2(Mathf.Round(centre - mark.Size.X / 2), classic ? 27 : 23);

		for (var i = 0; i < Heroes.Count; i++)
			Figure(Heroes[i], centre + (i - (Heroes.Count - 1) / 2f) * 154);
		if (Samples.Count > TrialStart.PageSize)
		{
			page = Samples.Take(TrialStart.PageSize).Contains(Selected) ? 0 : 1;
			Tab(0, "Nouveaux essais");
			Tab(1, "Premiers essais");
		}
		for (var i = 0; i < Samples.Count; i++)
			Trial(Samples[i], i);

		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 8);
		var settings = Look.Slab("gear", "RÉGLAGES", () => OpenSettings?.Invoke());
		play = Look.Slab("play", "JOUER", () => Play?.Invoke(), gold: true, key: "ESPACE");
		play.CustomMinimumSize = new Vector2(160, Look.SlabHeight);
		var quit = Look.Slab("power", "QUITTER", () => Quit?.Invoke(), back: true);
		row.AddChild(settings);
		row.AddChild(play);
		row.AddChild(quit);
		area.AddChild(row);
		row.Size = row.GetCombinedMinimumSize();
		row.Position = new Vector2(Mathf.Round((Display.Base.X - row.Size.X) / 2), classic ? 286 : 305);
		Light();
		Look.Focus(play);
		if (Intro)
			RunIntro(settings, play, quit);
	}

	void Tab(int index, string title)
	{
		var tab = new Button
		{
			Position = new Vector2(342 + 134 * index, 33), Size = new Vector2(130, 25),
			FocusMode = FocusModeEnum.All, AccessibilityName = title,
		};
		Hud.Bare(tab);
		tab.Draw += () =>
		{
			var ink = index == page ? Ui.Gold : tab.IsHovered() || tab.HasFocus() ? Ui.Text : Ui.Dim;
			Hud.RoundBox(tab, 0, 0, 130, 25, index == page ? Ui.Panel2 : Ui.Panel);
			Ui.R(tab, 0, 23, 130, 2, index == page ? ink : Ui.Line);
			Hud.Caption(tab, title, 65, 11, 12, ink);
		};
		tab.MouseEntered += Look.Hover;
		tab.Pressed += () =>
		{
			if (page == index) return;
			page = index;
			(Selected, previous) = (previous ?? Samples[index * TrialStart.PageSize], Selected);
			for (var i = 0; i < choices.Count; i++)
			{
				choices[i].Visible = i / TrialStart.PageSize == page;
				choices[i].QueueRedraw();
			}
			foreach (var item in tabs) item.QueueRedraw();
			Look.Audio?.Cue("click");
			Look.Focus(play);
		};
		tabs.Add(tab);
		area.AddChild(tab);
	}

	void Trial(TrialStart sample, int index)
	{
		var (symbol, ink) = sample.Id switch
		{
			"pack" => ("skull", Ui.Ember),
			"bounce" => ("kw_proie", Ui.Gold),
			"rings" => ("kw_teleport", Ui.Teal),
			"full" => ("gem", Ui.Dim),
			"room" => ("upgrade", Ui.Teal),
			"builds" => ("explosion", Ui.Ember),
			"discovery" => ("kw_collision", Ui.Ember),
			"tactics" => ("kw_teleport", Ui.Teal),
			"route" => ("flag", Ui.Gold),
			_ => ("home", Ui.Dim),
		};
		var b = new Button
		{
			Position = new Vector2(342, 65 + 45 * (index % TrialStart.PageSize)), Size = new Vector2(264, 40),
			Visible = index / TrialStart.PageSize == page,
			FocusMode = FocusModeEnum.All, AccessibilityName = sample.Name,
		};
		Hud.Bare(b);
		b.Draw += () =>
		{
			var active = sample == Selected;
			var lit = b.IsHovered() || b.HasFocus();
			var edge = active ? ink : lit ? Ui.Text : Ui.Line;
			Hud.RoundBox(b, 0, 0, 264, 40, edge);
			Hud.RoundBox(b, 1, 1, 262, 37, active ? Ui.Panel2.Lerp(ink, .12f) : Ui.Panel);
			b.DrawCircle(new Vector2(22, 19), 13, Ui.Ink);
			Glyphs.Draw(b, symbol, 15, 12, ink, 2);
			Ui.Write(b, sample.Name, 44, 12, 13, active ? ink : Ui.Text, align: HorizontalAlignment.Left);
			Ui.Write(b, sample.Text, 44, 27, 11, active ? Ui.Text : Ui.Dim, align: HorizontalAlignment.Left, typeface: Hud.Detail);
			if (active)
				Glyphs.Draw(b, "play", 240, 13, ink, 2);
		};
		b.MouseEntered += Look.Hover;
		b.Pressed += () =>
		{
			Selected = sample;
			Look.Audio?.Cue("click");
			foreach (var choice in choices)
				choice.QueueRedraw();
			Look.Focus(play);
		};
		choices.Add(b);
		area.AddChild(b);
	}

	void Figure(Arena.Core.Content.HeroDef hero, float cx)
	{
		var id = Art.HeroSprite(hero.Id);
		bool locked = Locked.Contains(hero);
		var figure = new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = TextureFilterEnum.LinearWithMipmaps,
			Texture = Art.Portrait(id),
			// The heroes face each other here and the board during a run.
			FlipH = id == "rodeur",
			Position = new Vector2(cx - 64, 106),
			Size = new Vector2(128, 112),
			MouseFilter = locked ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop,
			MouseDefaultCursorShape = CursorShape.PointingHand,
		};
		area.AddChild(figure);
		var name = new Label
		{
			Text = locked ? "Bats le premier boss" : hero.Name,
			Position = new Vector2(cx - 64, 218),
			Size = new Vector2(128, 26),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			MouseFilter = MouseFilterEnum.Ignore,
			ThemeTypeVariation = "Pixel",
		};
		area.AddChild(name);
		name.AddThemeFontSizeOverride("font_size", locked ? 10 : 15);
		name.AddThemeColorOverride("font_color", Ui.Text);
		area.Draw += () =>
		{
			// The hat and the hair break the disc's outline like a woodcut on an untrimmed page.
			bool lit = !locked && hero == (Hero ?? Heroes[0]);
			var centre = new Vector2(cx, 167);
			var accent = id == "rodeur" ? Ui.Teal : Ui.Gold;
			area.DrawCircle(centre + Vector2.Down * 3, 62, Ui.Ink);
			area.DrawCircle(centre, 62, lit ? accent : Ui.Line);
			area.DrawCircle(centre, 61, Ui.Ink);
			var dye = id == "rodeur" ? new Color("10454c") : new Color("702039");
			area.DrawCircle(centre, 57, lit ? dye : Ui.Panel2);
			if (lit)
				for (int i = -10; i < 10; i++)
				{
					float dy = 5 * i;
					float dx = MathF.Sqrt(57 * 57 - dy * dy);
					area.DrawLine(centre + new Vector2(-dx, dy), centre + new Vector2(dx, dy),
						Ui.A(Ui.Ink, .28f), i > 0 ? 2 : 1);
				}
			Hud.RoundBox(area, cx - 65, 218, 130, 26, lit ? accent : Ui.Ink, 4);
			if (locked) return;
			var promise = hero.Signature switch
			{
				EffectKind.Crossing => "Frappe et traverse",
				EffectKind.Ricochet => "Tire loin et fais ricocher",
				_ => hero.Trait?.Name,
			};
			if (promise is not null)
				Ui.Write(area, promise, cx, 260, 11, lit ? Ui.Text : Hud.Quiet, Hud.Ink, typeface: Hud.Detail);
			if (lit)
				area.DrawColoredPolygon([new(cx - 4, 246), new(cx + 4, 246), new(cx, 250)], accent);
		};
		if (locked)
		{
			figure.Modulate = new Color("3c263d");
			area.AddChild(new TextureRect
			{
				Texture = Art.Sign("lock"),
				Modulate = Ui.Text,
				Size = new Vector2(18, 18),
				Position = new Vector2(cx - 9, 153),
				MouseFilter = MouseFilterEnum.Ignore,
			});
			return;
		}
		name.MouseFilter = MouseFilterEnum.Stop;
		name.MouseDefaultCursorShape = CursorShape.PointingHand;
		void Preview()
		{
			if (hero == Hero) return;
			figure.Modulate = Colors.White;
			Look.Hover();
		}
		figure.MouseExited += Light;
		figure.MouseEntered += Preview;
		name.MouseExited += Light;
		name.MouseEntered += Preview;
		void SelectHero(InputEvent e)
		{
			if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
				Choose(hero);
		}
		figure.GuiInput += SelectHero;
		name.GuiInput += SelectHero;
		figures.Add((hero, figure, name));
	}

	void Choose(HeroDef hero)
	{
		if (hero == Hero || Locked.Contains(hero))
			return;
		Look.Audio?.Cue("click");
		Hero = hero;
		Light();
		HeroChosen?.Invoke(hero);
	}

	/// <summary>The chosen hero on a light strip, the others in the shade.</summary>
	void Light()
	{
		area.QueueRedraw();
		foreach (var (hero, figure, name) in figures)
		{
			var chosen = hero == (Hero ?? figures[0].Hero);
			figure.Modulate = chosen ? Colors.White : new Color(0.81f, 0.74f, 0.76f);
			name.AddThemeColorOverride("font_color", chosen ? Ui.Ink : Ui.Text);
			name.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
		}
	}

	async void RunIntro(params Control[] slabs)
	{
		Look.Audio?.Cue("splash");
		var word = CreateTween().SetParallel(true);
		mark.Intro(word);
		intro.Add(word);
		// The deal starts from where the row lays the slabs out, on the next frame.
		foreach (var slab in slabs)
			slab.Modulate = Colors.Transparent;
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		var deal = CreateTween().SetParallel(true);
		deal.TweenInterval(Wordmark.IntroMs(Wordmark.CodeName.Length) * 0.55 / 1000);
		deal.Chain();
		for (var i = 0; i < slabs.Length; i++)
			Kit.Deal(deal, slabs[i], i, Colors.White);
		intro.Add(deal);
	}

	bool Introducing => intro.Any(t => t.IsValid() && t.IsRunning());

	/// <summary>The splash's skip: any key or click lands on the finished menu (without pressing anything).</summary>
	public override void _Input(InputEvent e)
	{
		if (!area.Visible)
			return;
		if (!Introducing && e is InputEventKey { Pressed: true, Echo: false } key)
		{
			var index = key.PhysicalKeycode switch
			{
				Key.Key1 or Key.Kp1 => 0,
				Key.Key2 or Key.Kp2 => 1,
				_ => -1,
			};
			if (index >= 0 && index < Heroes.Count)
			{
				Choose(Heroes[index]);
				GetViewport().SetInputAsHandled();
			}
			return;
		}
		if (!Introducing || e is not (InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true }))
			return;
		foreach (var t in intro.Where(t => t.IsValid()))
			t.CustomStep(10);
		mark.Skip();
		GetViewport().SetInputAsHandled();
	}

	/// <summary>
	/// Under the settings, the menu steps aside (its slabs would show below the panel); the antechamber's smoke and
	/// lamp stay.
	/// </summary>
	public void Cover(bool covered)
	{
		area.Visible = !covered;
		if (!covered)
			Look.Focus(play);
	}
}
