using Arena.Game.Fx;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The main menu, the antechamber before the first fight (graphic-grammar.md, "The shell's screens"): the warm smoke
/// and the lamp (Main's backdrop), the wordmark, the heroes on their pedestal, one row of slabs: settings, play (Espace,
/// focused), quit. The heroes are the hero's choice (docs/design/pool.md §7): the chosen one lit, its name gold, the
/// others in the shade; a click on one chooses it, so another hero is one click away. At launch it opens as the splash: the wordmark's letters drop in, the glint, the slabs stand up
/// (about <see cref="IntroMs"/>); any key or click lands on the end.
/// </summary>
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
		area.AddChild(new Lamp { Position = new Vector2(Display.Base.X / 2 - 7, 0) });
		mark = new Wordmark();
		area.AddChild(mark);
		mark.Size = mark.GetCombinedMinimumSize();
		mark.Position = new Vector2(Mathf.Round((Display.Base.X - mark.Size.X) / 2), 46);

		// The heroes on their pedestal, in the lamp's pool.
		var shelf = 72 * Math.Max(1, Heroes.Count) + 8;
		area.AddChild(new Shelf { Position = new Vector2(Display.Base.X / 2 - shelf / 2, 214), Size = new Vector2(shelf, Shelf.Height) });
		if (Heroes.Count == 0)
			Figure(null, Display.Base.X / 2f);
		for (var i = 0; i < Heroes.Count; i++)
			Figure(Heroes[i], Display.Base.X / 2f + (i - (Heroes.Count - 1) / 2f) * 72);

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
		row.Position = new Vector2(Mathf.Round((Display.Base.X - row.Size.X) / 2), 252);
		Light();
		Look.Focus(play);
		if (Intro)
			RunIntro(settings, play, quit);
	}

	/// <summary>A hero standing on the pedestal, centred on <paramref name="cx"/>, its name under the shelf; a click chooses it.</summary>
	void Figure(Arena.Core.Content.HeroDef? hero, float cx)
	{
		var sprite = Art.Sprite(hero is null ? "hero" : Art.HeroSprite(hero.Id));
		var figure = new TextureRect
		{
			Texture = sprite,
			Scale = new Vector2(3, 3),
			MouseFilter = hero is null ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop,
			MouseDefaultCursorShape = CursorShape.PointingHand,
			Position = new Vector2(Mathf.Round(cx - sprite.GetWidth() * 1.5f), 214 - sprite.GetHeight() * 3),
		};
		area.AddChild(figure);
		if (hero is null)
			return;
		if (Locked.Contains(hero))
		{
			figure.MouseFilter = MouseFilterEnum.Ignore;
			figure.Modulate = new Color("181425");
			var size = new Vector2(18, 18);
			area.AddChild(new TextureRect
			{
				Texture = Art.Sign("lock"),
				Modulate = Ui.Dim,
				Size = size,
				StretchMode = TextureRect.StretchModeEnum.Scale,
				TextureFilter = TextureFilterEnum.Nearest,
				MouseFilter = MouseFilterEnum.Ignore,
				Position = new Vector2(Mathf.Round(cx - size.X / 2), Mathf.Round(214 - sprite.GetHeight() * 1.5f - size.Y / 2)),
			});
			return;
		}
		var name = new Label { Text = hero.Name.ToUpperInvariant(), ThemeTypeVariation = "Pixel", HorizontalAlignment = HorizontalAlignment.Center };
		area.AddChild(name);
		name.Size = new Vector2(72, 12);
		name.Position = new Vector2(Mathf.Round(cx - 36), 214 + Shelf.Height + 1);
		figure.MouseEntered += () =>
		{
			if (hero != Hero)
				Look.Hover();
		};
		figure.GuiInput += e =>
		{
			if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || hero == Hero)
				return;
			Look.Audio?.Cue("click");
			Hero = hero;
			Light();
			HeroChosen?.Invoke(hero);
		};
		figures.Add((hero, figure, name));
	}

	/// <summary>The chosen hero lit, its name gold; the others in the shade.</summary>
	void Light()
	{
		foreach (var (hero, figure, name) in figures)
		{
			var chosen = hero == (Hero ?? figures[0].Hero);
			figure.Modulate = chosen ? Colors.White : new Color(0.45f, 0.42f, 0.5f);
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
