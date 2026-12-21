using Arena.Game.Fx;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The main menu, the antechamber before the first fight (graphic-grammar.md, "The shell's screens"): the warm smoke
/// and the lamp (Main's backdrop), the wordmark, the hero on its pedestal, one row of slabs: settings, play (Espace,
/// focused), quit. At launch it opens as the splash: the wordmark's letters drop in, the glint, the slabs stand up
/// (about <see cref="IntroMs"/>); any key or click lands on the end.
/// </summary>
public partial class Menu : Control
{
	public event Action? Play;
	public event Action? OpenSettings;
	public event Action? Quit;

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

		// The hero on its pedestal, in the lamp's pool.
		var sprite = Art.Sprite("hero");
		area.AddChild(new TextureRect
		{
			Texture = sprite,
			Scale = new Vector2(3, 3),
			MouseFilter = MouseFilterEnum.Ignore,
			Position = new Vector2(Mathf.Round(Display.Base.X / 2f - sprite.GetWidth() * 1.5f), 214 - sprite.GetHeight() * 3),
		});
		area.AddChild(new Shelf { Position = new Vector2(Display.Base.X / 2 - 40, 214), Size = new Vector2(80, Shelf.Height) });

		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 8);
		var settings = Look.Slab("gear", "", () => OpenSettings?.Invoke());
		play = Look.Slab("play", "ESPACE", () => Play?.Invoke(), gold: true);
		play.CustomMinimumSize = new Vector2(150, Look.SlabHeight);
		var quit = Look.Slab("power", "", () => Quit?.Invoke(), back: true);
		row.AddChild(settings);
		row.AddChild(play);
		row.AddChild(quit);
		area.AddChild(row);
		row.Size = row.GetCombinedMinimumSize();
		row.Position = new Vector2(Mathf.Round((Display.Base.X - row.Size.X) / 2), 252);
		Look.Focus(play);
		if (Intro)
			RunIntro(settings, play, quit);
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
			Kit.Deal(deal, slabs[i], i, slabs.Length, Colors.White);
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
