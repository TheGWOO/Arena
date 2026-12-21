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
		mark.Position = new Vector2(Mathf.Round((Display.Base.X - mark.Size.X) / 2), 27);

		for (var i = 0; i < Heroes.Count; i++)
			Figure(Heroes[i], Display.Base.X / 2f + (i - (Heroes.Count - 1) / 2f) * 146);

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
		row.Position = new Vector2(Mathf.Round((Display.Base.X - row.Size.X) / 2), 282);
		Light();
		Look.Focus(play);
		if (Intro)
			RunIntro(settings, play, quit);
	}

	void Figure(Arena.Core.Content.HeroDef hero, float cx)
	{
		var id = Art.HeroSprite(hero.Id);
		var file = $"res://art/portraits/{id}.png";
		bool locked = Locked.Contains(hero);
		var figure = new TextureRect
		{
			Texture = ResourceLoader.Exists(file) ? GD.Load<Texture2D>(file) : Art.Sprite(id),
			Position = new Vector2(cx - 64, 106),
			Size = new Vector2(128, 112),
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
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
		name.AddThemeFontSizeOverride("font_size", locked ? 10 : 14);
		area.Draw += () =>
		{
			bool lit = !locked && Hero == hero;
			var rect = new Rect2(cx - 65, 105, 130, 140);
			area.DrawRect(rect.Grow(3), Ui.Ink);
			area.DrawRect(rect.Grow(1), lit ? Ui.Gold : Ui.Line);
			area.DrawRect(rect, Ui.Panel);
			var centre = new Vector2(cx, 162);
			area.DrawCircle(centre, 51, lit ? new Color("bf3825") : Ui.Panel2);
			area.DrawArc(centre, 55, -2.95f, -.19f, 44, lit ? Ui.Ember : Ui.Line, 1);
			area.DrawRect(new Rect2(cx - 65, 218, 130, 27), Ui.Ink);
			if (lit)
			{
				Vector2 tip = new(cx, 257);
				area.DrawColoredPolygon([tip, tip + new Vector2(5, -5), tip + new Vector2(0, -10), tip + new Vector2(-5, -5)], Ui.Gold);
			}
		};
		if (locked)
		{
			figure.Modulate = new Color("23152b");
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
		figure.MouseExited += Light;
		figure.MouseEntered += () =>
		{
			if (hero == Hero) return;
			figure.Modulate = Colors.White;
			Look.Hover();
		};
		void SelectHero(InputEvent e)
		{
			if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || hero == Hero)
				return;
			Look.Audio?.Cue("click");
			Hero = hero;
			Light();
			HeroChosen?.Invoke(hero);
		}
		figure.GuiInput += SelectHero;
		name.GuiInput += SelectHero;
		figures.Add((hero, figure, name));
	}

	/// <summary>The chosen hero lit, its name gold; the others in the shade.</summary>
	void Light()
	{
		area.QueueRedraw();
		foreach (var (hero, figure, name) in figures)
		{
			var chosen = hero == (Hero ?? figures[0].Hero);
			figure.Modulate = chosen ? Colors.White : new Color(0.69f, 0.59f, 0.63f);
			name.AddThemeColorOverride("font_color", chosen ? Ui.Gold : Ui.Dim);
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
