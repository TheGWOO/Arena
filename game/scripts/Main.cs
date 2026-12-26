using Arena.Core;
using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Arena.Game.Lab;
using Arena.Game.Shell;
using Arena.Game.Sound;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

/// <summary>
/// Entry point and the application's flow (docs/design/flow.md): the splash opening into the menu, a run, the pause,
/// the settings, back to the menu. How the canvas fills the screen: <see cref="Display"/>; the settings:
/// <see cref="Settings"/>. F11 toggles full screen, M the music.
/// <para>
	/// <c>--lab</c> enables local playtest tools, <c>--observe</c> records without editing and
	/// <c>--resume FILE [--step N]</c> forks an earlier session. <c>--situation FILE</c> replays a checked fixture.
	/// Options (after "--") for working on the game skip the menus and play in a 1280×720 window: <c>--smoke</c> boots,
/// validates all content and its art and quits (non-zero on any problem; used by <c>tools/check.ps1</c>).
/// <c>--trial ID</c> selects one experimental catalogue. <c>--sample ID</c> reproduces
/// the start with a fixed seed even for the free draw. Earlier controls require the editor build.
/// <c>--classic 1</c> keeps the original menu and
/// separate progression per test seat in the exploration profile. <c>--tableau N</c>
/// starts the run on that fight (from 1); <c>--stage N</c> on that stage's first fight (from 1, with the hearts before
/// it); <c>--hero rodeur</c> with that hero (for this launch); <c>--seed N</c> fixes the run's seed (the offers); <c>--kit bombe,runes</c>
/// gives spells and relics at the start (playtest); <c>--play "cell:3,4;idle;key:2;cell:3,3"</c> runs scripted input
/// through the real input path (steps listed on <see cref="FightScreen.RunScript"/>); <c>--screen loot|shop|doors|pack|forge|relics</c>
/// plays the first fight out (the forge and the relics: the second, through its normal or hard door, won at once) and goes to that screen (before any <c>--play</c>); <c>--trace</c> prints the fight's
/// state at each step. With <c>--play</c>, <c>--record-mix FILE.wav</c> records the master until scripted quit.
/// <c>--shot FILE</c> saves a screenshot once the script is done (or shortly after start) and
/// quits; <c>--window 1920x1200</c> sets the window's size (<c>full</c>: full screen), to check another ratio;
/// <c>--open menu|settings|pause|end|won</c> opens a screen of the shell instead (<c>menu</c> with its splash; the end
/// card with made-up figures, <c>won</c> with what the last boss of <c>--unlock</c> opened); <c>--unlock N|all</c> opens what N bosses beaten
/// open (dev launches default to all and never save the player's progress); <c>--tiers 0,1,2,3</c> dresses the cards
/// dealt between two fights in those tiers by their key (common 0 up), to see each tier's moment.
/// </para>
/// </summary>
public partial class Main : Node
{
	/// <summary>The options for working on the game: they skip the menus and play in a window.</summary>
	static readonly string[] DevOptions = ["--trial", "--sample", "--screen", "--play", "--shot", "--seed", "--tableau", "--stage", "--hero", "--kit", "--trace", "--window", "--open", "--unlock", "--tiers"];

	/// <summary>A cut between two screens through the dark: the veil closes, the screens swap, it opens.</summary>
	const double CutSeconds = 0.14;

	/// <summary>From the menu to the run: the menu fades off the run, already there beneath.</summary>
	const double LeaveMenuSeconds = 0.2;

	GameContent content = null!;
	IReadOnlyList<TrialStart> samples = [];
	TrialStart? sample;

	/// <summary>The hero runs start with: the last one chosen, kept between sessions (docs/design/pool.md §7).</summary>
	HeroDef hero = null!;

	// Numbered classic seats and exploration discoveries never touch each other's saves.
	string? runFile;
	string DiscoveryFile => lab == null ? "user://exploration-v6.cfg" : "user://lab/discoveries.cfg";
	readonly ConfigFile discoveries = new();
	bool saveDiscoveries;
	bool draft;

	/// <summary>
	/// The bosses beaten across all runs, the save's one number (docs/design/pool.md §9.2): what is open. A dev launch
	/// sets its own and keeps nothing.
	/// </summary>
	int bosses;

	/// <summary>The current run's bosses already added to <see cref="bosses"/>: an endless climb ends more than once.</summary>
	int counted;

	Audio audio = null!;
	Smoke smoke = null!;
	Backdrop backdrop = null!;
	CanvasLayer layer = null!;
	Menu? menu;
	FightScreen? run;
	PauseMenu? pause;
	SettingsPanel? settings;
	EndCard? end;
	ColorRect veil = null!;
	bool cutting;
	bool quitting;
	float smokeTime;
	float musicLevel = 0.8f;

	public override void _Ready()
	{
		// Invalid options and smoke tests quit before the shell exists.
		SetProcess(false);
		GD.Print($"{CoreInfo.Name} {CoreInfo.Version}");
		ProcessMode = ProcessModeEnum.Always;
		AddChild(new Display());
		var args = OS.GetCmdlineUserArgs();
		var source = new GodotContent();
		var dev = args.Any(DevOptions.Contains);
		if (args.Contains("--classic"))
		{
			if (args.Count(a => a == "--classic") != 1
				|| !int.TryParse(Arg(args, "--classic"), out var number) || number < 1)
			{
				GD.PrintErr("Expected a single --classic with a positive seat number.");
				GetTree().Quit(1);
				return;
			}
			if (!dev)
				runFile = $"user://playtest-{number}.cfg";
		}
		var errors = new List<ContentError>();
		samples = GameContent.ReadTrials(source, errors);
		var id = Arg(args, "--sample") ?? Arg(args, "--trial");
		var editor = OS.HasFeature("editor");
		if (args.Contains("--sample"))
		{
			sample = samples.FirstOrDefault(s => s.Id == id);
			if (sample is null && editor)
				sample = GameContent.ReadControls(source, errors).FirstOrDefault(s => s.Id == id);
		}
		if (args.Count(a => a is "--sample" or "--trial") > 1
			|| args.Contains("--sample") && sample is null
			|| args.Contains("--trial") && !(editor ? TrialSource.IsKnown(id) : samples.Any(s => s.Catalogue == id)))
		{
			GD.PrintErr("Expected a single --trial or --sample with a valid id.");
			GetTree().Quit(1);
			return;
		}
		if (errors.Count != 0)
		{
			GD.PrintErr(string.Join("\n", errors));
			GetTree().Quit(1);
			return;
		}
		catalogue = sample?.Catalogue ?? id ?? "reference";
		content = GameContent.LoadTrial(source, catalogue, errors);
		draft = catalogue == "draft";
		if (sample is not null)
			content.CheckStart(sample, errors);
		foreach (var problem in errors)
			GD.PrintErr(problem.ToString());
		if (id is not null)
			GD.Print($"trial: {id}");

		if (args.Contains("--smoke"))
		{
			GD.Print($"content: {errors.Count} problems");
			AmberGrid.Check();
			var missing = Art.Missing(content);
			GD.Print($"art: {missing} missing");
			GetTree().Quit(errors.Count == 0 && missing == 0 ? 0 : 1);
			return;
		}
		if (errors.Count > 0)
		{
			AddChild(new Label { Text = "Contenu invalide :\n" + string.Join("\n", errors), Position = new Vector2(40, 40) });
			GetTree().Quit(1);
			return;
		}

		// The smoke check above never opens the player's settings or progress.
		// Each experiment starts with the same unlocks, independent of the last session.
		if (!ConfigureLab(args, dev))
			return;
		Settings.Load();
		// The instrumented candidate has its own profile. Ordinary labs remain session-only.
		saveDiscoveries = !dev && runFile is null &&
			(lab is null || ProjectSettings.GetSetting("arena/keep_discoveries", false).AsBool());
		if (saveDiscoveries)
		{
			discoveries.Load(DiscoveryFile);
			if (lab != null)
				GD.Print($"lab: discoveries {(discoveries.HasSection("earned") ? discoveries.GetSectionKeys("earned").Length : 0)} loaded");
		}
		bosses = runFile is not null ? Bosses(runFile)
			: Arg(args, "--unlock") is { } unlock && unlock != "all" ? int.Parse(unlock) : Unlocks.All(content);
		hero = runFile is not null ? LastHero(runFile) : Unlocks.Heroes(content, bosses).First();

		// The sound and the smoke live from the splash to quit, under every screen and run.
		audio = new Audio();
		AddChild(audio);
		GetTree().AutoAcceptQuit = false;
		Look.Audio = audio;
		var back = new CanvasLayer { Layer = -10 };
		AddChild(back);
		smoke = new Smoke();
		back.AddChild(smoke);
		backdrop = new Backdrop { Smoke = smoke.Material };
		SetProcess(true);
		AddChild(backdrop);
		layer = new CanvasLayer { Layer = 50 };
		AddChild(layer);
		veil = new ColorRect { Color = new Color("0b0810"), MouseFilter = Control.MouseFilterEnum.Stop, Visible = false };
		layer.AddChild(veil);
		veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

		if (Arg(args, "--window") == "full")
			Display.FullScreen = true;
		else if (dev)
			Display.Windowed(Arg(args, "--window") is { } w && w.Split('x') is [var ww, var hh] ? new Vector2I(int.Parse(ww), int.Parse(hh)) : new Vector2I(1280, 720));
		else
			Display.FullScreen = Settings.FullScreen;
		Settings.Changed += () => Apply(dev);
		Apply(dev);

		var open = Arg(args, "--open");
		if ((Arg(args, "--resume") ?? Arg(args, "--situation")) is { } path)
		{
			if (!ResumeRecording(path, int.TryParse(Arg(args, "--step"), out var step) ? step : null, args.Contains("--situation")))
				GetTree().Quit(1);
			else
				_ = Script(run!, Arg(args, "--play"), Arg(args, "--shot"));
			return;
		}
		if (!dev || open is "menu" or "settings")
		{
			ShowMenu(intro: !dev || open == "menu");
			if (open == "settings")
				ShowSettings();
			_ = Shot(Arg(args, "--shot"), open == "menu" ? Menu.IntroMs / 1000.0 + 0.3 : 0.6);
			return;
		}

		if (Arg(args, "--hero") is { } heroId)
			hero = content.Heroes.FirstOrDefault(h => h.Id == heroId) ?? throw new ArgumentException($"--hero: no hero '{heroId}'");
		var tableau = int.TryParse(Arg(args, "--tableau"), out var t) ? t - 1
			: int.TryParse(Arg(args, "--stage"), out var st) ? Run.StageStart(content, Math.Max(0, st - 1))
			// the forge's shop follows the second fight's normal door, the relics' its hard door
			: Arg(args, "--screen") is "forge" or "relics" ? 1 : sample?.StartAt ?? 0;
		var door = Arg(args, "--screen") == "relics" ? 1 : 0;
		var seed = ulong.TryParse(Arg(args, "--seed"), out var n) ? n : sample?.SeedFor(hero) ?? (ulong)Time.GetUnixTimeFromSystem();
		var screen = StartRun(tableau, seed, Arg(args, "--kit")?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? sample?.Extras(hero) ?? [], door);
		// Dev overlays freeze the board before its first frame. Fill in the combat values first.
		if (open is "pause" or "end" or "won")
			screen.Hud.UpdateDisplay();
		if (open == "pause")
			Pause();
		else if (open is "end" or "won")
			Ended(new FightScreen.RunOutcome(open == "won", open == "won" ? 9 : 4, 9, 12450, 23, seed));
		if (Arg(args, "--tiers") is { } tiers)
			Overlay.ForcedTiers = tiers.Split(',').Select(int.Parse).ToArray();
		var play = string.Join(";", new[] { ScreenScript(Arg(args, "--screen")), Arg(args, "--play") }.Where(s => !string.IsNullOrEmpty(s)));
		_ = Script(screen, play == "" ? null : play, Arg(args, "--shot"));
	}

	public override void _Process(double delta)
	{
		// The shell's smoke turns slowly; a run lays its own over the whole window.
		smokeTime += (float)delta * 0.25f;
		smoke.Material.SetShaderParameter("t", smokeTime);
	}

	// ---- The screens ----

	void ShowMenu(bool intro)
	{
		var open = Unlocks.Heroes(content, bosses);
		menu = new Menu { Intro = intro, Heroes = content.Heroes, Locked = content.Heroes.Except(open).ToHashSet(),
			Hero = hero, Samples = runFile is null ? samples : [],
			DoubleChasse = Known("double_chasse"), Detournement = Known("detournement"), Depot = Known("depot"),
			Selected = sample is not null && samples.Contains(sample) ? sample : samples[0] };
		menu.HeroChosen += ChooseHero;
		menu.Play += () =>
		{
			if (runFile is not null)
				StartRun(0, (ulong)Time.GetUnixTimeFromSystem(), []);
			else
				PlaySample(menu.Selected);
		};
		menu.OpenSettings += ShowSettings;
		menu.Quit += Quit;
		layer.AddChild(menu);
		layer.MoveChild(menu, 0);
		audio.Context.Room = Room.Title;
		Mood(Backdrop.Between);
	}

	void PlaySample(TrialStart chosen)
	{
		var errors = new List<ContentError>();
		content = GameContent.LoadTrial(new GodotContent(), chosen.Catalogue, errors);
		content.CheckStart(chosen, errors);
		if (errors.Count > 0)
		{
			GD.PrintErr(string.Join("\n", errors));
			GetTree().Quit(1);
			return;
		}
		sample = chosen;
		catalogue = chosen.Catalogue;
		draft = chosen.Catalogue == "draft";
		hero = content.Heroes.First(h => h.Id == hero.Id);
		bosses = Unlocks.All(content);
		var seed = draft ? (ulong)(Time.GetUnixTimeFromSystem() * 1000) : chosen.SeedFor(hero);
		StartRun(chosen.StartAt, seed, chosen.Extras(hero));
	}

	bool Known(string key) => (bool)discoveries.GetValue("earned", key, false);

	// Bank a discovery as the room closes, even if the player leaves before the next fight.
	void RecordRoom(Run finished)
	{
		if (lab?.Assisted == true)
			return;
		bool Add(string key, bool earned)
		{
			if (!earned || Known(key))
				return false;
			discoveries.SetValue("earned", key, true);
			return true;
		}
		var changed = Add("depot", finished.HasDepot && finished.DepotKnown);
		changed |= Add("double_chasse", draft && finished.DoubleChasse);
		changed |= Add("detournement", draft && finished.Detournement);
		if (changed && saveDiscoveries && discoveries.Save(DiscoveryFile) != Error.Ok)
			GD.PushWarning("Could not save exploration discoveries.");
	}

	/// <summary>Starts a run beneath the menu, if any, which fades off it.</summary>
	FightScreen StartRun(int tableau, ulong seed, IReadOnlyList<string> kit, int door = 0, ResumePoint? point = null)
	{
		var screen = GD.Load<PackedScene>("res://scenes/fight.tscn").Instantiate<FightScreen>();
		screen.Journal = lab;
		screen.Restored = point?.Run;
		screen.Setup(content, tableau, seed, kit, audio, door);
		screen.ChosenHero = hero;
		screen.Draft = draft;
		screen.DepotKnown = Known("depot");
		screen.RoomFinished += RecordRoom;
		screen.Open = Unlocks.Archetypes(content, bosses);
		counted = 0;
		screen.Ended += Ended;
		screen.PauseAsked += Pause;
		screen.ShakeScale = Settings.Shake;
		screen.ScreenFx = Settings.ScreenFx;
		AddChild(screen);
		Place(screen);
		run = screen;
		if (lab is not null)
			BeginRecording(screen, door, kit, point);
		Mood(Backdrop.Calm);
		if (menu is { } leaving)
		{
			menu = null;
			leaving.SetProcessInput(false);
			leaving.MouseFilter = Control.MouseFilterEnum.Stop;
			var fade = leaving.CreateTween();
			fade.TweenProperty(leaving, "modulate:a", 0f, LeaveMenuSeconds);
			fade.TweenCallback(Callable.From(leaving.QueueFree));
		}
		return screen;
	}

	void EndRun(string reason = "abandon")
	{
		if (run != null)
			lab?.End(run.Run, reason);
		run?.QueueFree();
		run = null;
	}

	/// <summary>Keeps the run on the canvas's safe area as the window changes.</summary>
	static void Place(FightScreen screen)
	{
		void At() => screen.Position = Display.Safe.Position;
		At();
		Display.Changed += At;
		screen.TreeExiting += () => Display.Changed -= At;
	}

	/// <summary>
	/// Picks the hero of the next runs and keeps it as the default: the entry point of a hero choice (one click, the
	/// last hero already chosen for who does not choose).
	/// </summary>
	public void ChooseHero(HeroDef chosen)
	{
		hero = chosen;
		if (runFile is null)
			return;
		var file = new ConfigFile();
		file.Load(runFile);
		file.SetValue("run", "hero", chosen.Id);
		file.Save(runFile);
	}

	/// <summary>The hero chosen last time if it is open, or the first open hero.</summary>
	HeroDef LastHero(string path)
	{
		var file = new ConfigFile();
		var id = file.Load(path) == Error.Ok ? (string)file.GetValue("run", "hero", "") : "";
		var open = Unlocks.Heroes(content, bosses);
		return open.FirstOrDefault(h => h.Id == id) ?? open.FirstOrDefault() ?? content.Heroes[0];
	}

	/// <summary>The bosses beaten so far, from the save.</summary>
	static int Bosses(string path)
	{
		var file = new ConfigFile();
		return file.Load(path) == Error.Ok ? (int)file.GetValue("run", "bosses", 0) : 0;
	}

	/// <summary>
	/// Adds the run's newly beaten bosses to the save; returns the count before, so the end card shows what they opened.
	/// </summary>
	int Count()
	{
		var before = bosses;
		if (lab?.Assisted == true)
			return before;
		var beaten = run?.BossesBeaten ?? 0;
		if (beaten <= counted)
			return before;
		bosses += beaten - counted;
		counted = beaten;
		// Scripted wins must show the same unlocks as a real run without touching the player's profile.
		if (runFile is null)
			return before;
		var file = new ConfigFile();
		file.Load(runFile);
		file.SetValue("run", "bosses", bosses);
		file.Save(runFile);
		return before;
	}

	void Ended(FightScreen.RunOutcome outcome)
	{
		if (end is not null)
			return;
		GD.Print($"run over: {outcome}");
		// The run's last picture stays still under the card, and its keys go to the card.
		if (run is not null)
			run.ProcessMode = ProcessModeEnum.Disabled;
		var before = Count();
		// --open won shows what the last of the bosses given (--unlock) opened.
		if (Arg(OS.GetCmdlineUserArgs(), "--open") == "won")
			before = Math.Max(0, (bosses = Math.Max(bosses, 1)) - 1);
		end = new EndCard
		{
			Outcome = outcome,
			CanClimbOn = run?.CanClimbOn == true,
			EndlessStage = run?.EndlessStage ?? 0,
			Opened = Unlocks.Opened(content, before, bosses),
			HeroesOpened = Unlocks.Heroes(content, bosses).Except(Unlocks.Heroes(content, before)).ToList(),
		};
		if (OS.GetCmdlineUserArgs().Contains("--trace"))
			GD.Print($"progress: bosses {before} -> {bosses}, opened [{string.Join(" ", end.Opened.Select(a => a.Id))}]");
		end.ClimbOn += () =>
		{
			CloseEnd();
			if (run is null)
				return;
			run.ProcessMode = ProcessModeEnum.Inherit;
			run.ClimbOn();
		};
		end.Again += () => Cut(() =>
		{
			CloseEnd();
			EndRun("replay");
			if (sample is not null)
				PlaySample(sample);
			else
				StartRun(0, (ulong)Time.GetUnixTimeFromSystem(), []);
		});
		end.ToMenu += () => Cut(() =>
		{
			CloseEnd();
			EndRun();
			ShowMenu(intro: false);
		});
		layer.AddChild(end);
		layer.MoveChild(veil, -1);
		audio.Context.Room = Room.Title;
	}

	void CloseEnd()
	{
		end?.QueueFree();
		end = null;
	}

	/// <summary>The run freezes (input and time) under the pause; the sound keeps playing, behind a wall.</summary>
	void Pause()
	{
		if (run is null || pause is not null || end is not null)
			return;
		run.ProcessMode = ProcessModeEnum.Disabled;
		audio.Context.Room = Room.Pause;
		audio.Cue("pause_in");
		pause = new PauseMenu();
		lab?.Active(false);
		pause.Resume += Resume;
		pause.OpenSettings += ShowSettings;
		pause.ToMenu += () => Cut(() =>
		{
			ClosePause();
			EndRun();
			ShowMenu(intro: false);
		});
		pause.Quit += Quit;
		layer.AddChild(pause);
		layer.MoveChild(veil, -1);
	}

	void Resume()
	{
		if (pause is null)
			return;
		ClosePause();
		// The run sets its own room again on its next frame.
		audio.Cue("pause_out");
	}

	void ClosePause()
	{
		pause?.QueueFree();
		pause = null;
		UpdateRecordingClock();
		if (run is not null)
			run.ProcessMode = ProcessModeEnum.Inherit;
	}

	void ShowSettings()
	{
		if (settings is not null)
			return;
		settings = new SettingsPanel();
		menu?.Cover(true);
		settings.Closed += () =>
		{
			settings = null;
			pause?.Focus();
			menu?.Cover(false);
		};
		layer.AddChild(settings);
		layer.MoveChild(veil, -1);
	}

	/// <summary>A quick cut through the dark: <paramref name="swap"/> runs while the veil covers the canvas.</summary>
	void Cut(Action swap)
	{
		if (cutting)
			return;
		cutting = true;
		veil.Visible = true;
		veil.Modulate = Colors.Transparent;
		var tween = CreateTween();
		tween.TweenProperty(veil, "modulate", Colors.White, CutSeconds);
		tween.TweenCallback(Callable.From(swap));
		tween.TweenProperty(veil, "modulate", Colors.Transparent, CutSeconds);
		tween.TweenCallback(Callable.From(() =>
		{
			veil.Visible = false;
			cutting = false;
		}));
	}

	void Mood(Backdrop.Mood mood)
	{
		var t = CreateTween().SetParallel(true);
		backdrop.To(t, mood, 400);
	}

	public override void _Notification(int what)
	{
		if (what == NotificationApplicationFocusIn || what == NotificationApplicationFocusOut)
		{
			focused = what == NotificationApplicationFocusIn;
			UpdateRecordingClock();
		}
		if (what == NotificationWMCloseRequest && audio is not null)
			Quit();
	}

	async void Quit()
	{
		if (quitting)
			return;
		quitting = true;
		await audio.StopOutput();
		GetTree().Quit();
	}

	/// <summary>Applies the settings the shell owns: the window's mode (not while working on the game) and the volumes.</summary>
	void Apply(bool dev)
	{
		if (!dev)
			Display.FullScreen = Settings.FullScreen;
		audio.MasterVolume = Settings.Master;
		audio.MusicVolume = Settings.Music;
		audio.EffectsVolume = Settings.Effects;
		if (run is null)
			return;
		run.ShakeScale = Settings.Shake;
		run.ScreenFx = Settings.ScreenFx;
	}

	/// <summary>M: the music off, or back to its last level.</summary>
	void ToggleMusic()
	{
		if (Settings.Music > 0)
		{
			musicLevel = Settings.Music;
			Settings.Set("music", 0f);
		}
		else
			Settings.Set("music", musicLevel);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (toolWindow != null)
			return;
		if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 })
		{
			Display.FullScreen = !Display.FullScreen;
			Settings.Set("full_screen", Display.FullScreen);
			GetViewport().SetInputAsHandled();
			return;
		}
		if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.M })
		{
			ToggleMusic();
			GetViewport().SetInputAsHandled();
			return;
		}
		// Échap in a run reaches the shell through the run's PauseAsked; here it only resumes.
		if (pause is null || settings is not null || cutting || !e.IsActionPressed("ui_cancel"))
			return;
		audio.Cue("back");
		Resume();
		GetViewport().SetInputAsHandled();
	}

	// ---- Working on the game ----

	/// <summary>The steps that reach a screen after the run's first fight: <c>loot</c>, <c>shop</c>, <c>doors</c>, <c>pack</c> (the shop's pack opened), <c>forge</c> or <c>relics</c> (the second step's shops, its fight won at once).</summary>
	static string? ScreenScript(string? name)
	{
		const string loot = "auto;idle;wait:0.5";
		const string shop = loot + ";keyname:Space;wait:0.6";
		return name switch
		{
			null => null,
			"loot" => loot,
			"shop" => shop,
			"doors" => shop + ";keyname:Space;wait:0.6",
			"pack" => shop + ";pack;wait:0.6",
			"forge" or "relics" => "win;wait:0.6;keyname:Space;wait:0.6",
			_ => throw new ArgumentException($"--screen: unknown screen '{name}' (loot, shop, doors, pack, forge, relics)"),
		};
	}

	async Task Script(FightScreen screen, string? script, string? shot)
	{
		if (script is not null)
		{
			await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
			await screen.RunScript(script);
		}
		await Shot(shot, 0.6);
	}

	async Task Shot(string? shot, double after)
	{
		if (shot is null)
			return;
		await ToSignal(GetTree().CreateTimer(after), SceneTreeTimer.SignalName.Timeout);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GD.Print($"display: window {DisplayServer.WindowGetSize()} canvas {Display.Size} scale {Display.Scale}");
		GetViewport().GetTexture().GetImage().SavePng(shot);
		GD.Print($"shot: {shot}");
		Quit();
	}

	static string? Arg(string[] args, string name)
	{
		var i = Array.IndexOf(args, name);
		return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
	}
}
