using System.Text.Json;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.Lab;
using Arena.Game.Shell;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

public partial class Main
{
	string catalogue = "reference";
	LabSession? lab;
	Control? toolWindow;
	Label? notice;
	bool focused = true, scripted;

	bool ConfigureLab(string[] args, bool dev)
	{
		var resume = args.Contains("--resume");
		var situation = args.Contains("--situation");
		var replay = resume || situation;
		var observe = args.Contains("--observe");
		if (!replay && !observe && !args.Contains("--lab") && !args.Contains("--step")
			&& !ProjectSettings.GetSetting("arena/lab", false).AsBool())
			return true;
		if (observe && (replay || args.Contains("--lab")) || args.Count(a => a is "--resume" or "--situation") > 1
			|| replay && Arg(args, resume ? "--resume" : "--situation") == null
			|| args.Contains("--step") && (!resume || !int.TryParse(Arg(args, "--step"), out var step) || step < 0)
			|| replay && args.Any(a => a is "--classic" or "--sample" or "--trial" or "--open" or "--kit" or "--seed"
				or "--hero" or "--unlock" or "--tableau" or "--stage" or "--screen"))
		{
			GD.PrintErr("Expected --observe, --lab, --situation FILE or --resume FILE [--step N] without start overrides.");
			GetTree().Quit(1);
			return false;
		}
		var root = ProjectSettings.GlobalizePath("user://lab");
		if (DirAccess.MakeDirRecursiveAbsolute(root) != Error.Ok)
		{
			GD.PrintErr("Could not create the playtest folder.");
			GetTree().Quit(1);
			return false;
		}
		Settings.Isolated = true;
		if (runFile != null)
			runFile = runFile.Replace("user://", observe ? "user://lab/observed-" : "user://lab/tools-");
		scripted = dev && args.Any(a => a is "--kit" or "--tableau" or "--stage" or "--screen" or "--play" or "--open");
		lab = new LabSession(root, !observe, message =>
		{
			GD.PushWarning($"Playtest: {message}");
			if (IsInsideTree() && !quitting)
				Notify("Écriture du journal interrompue");
		});
		GD.Print($"lab: {lab.Folder}");
		return true;
	}

	void BeginRecording(FightScreen screen, int door, IReadOnlyList<string> kit, ResumePoint? point)
	{
		var current = screen.Run;
		var start = point?.Start ?? new RunStart(catalogue, sample?.Id, hero.Id, current.Seed, current.FightIndex,
			door, [.. kit], bosses, current.DepotKnown, []);
		var title = sample?.Name ?? catalogue;
		if (point != null)
			title += $" ↳ {point.Source}";
		lab!.Begin(content, current, start, title, scripted || point != null, resumed: point != null);
		UpdateRecordingClock();
		if (point != null)
			Callable.From(screen.ShowResult).CallDeferred();
	}

	bool ResumeRecording(string path, int? step) => ResumeRecording(path, step, false);

	bool ResumeRecording(string path, int? step, bool situation)
	{
		ResumePoint point;
		Discoveries? prior = null;
		try
		{
			void Remember(Run run, string trial) => prior = Discoveries.Read(run, trial == "draft");
			point = situation ? Situation.Read(path).Replay(new GodotContent(), Path.GetFileNameWithoutExtension(path), Remember)
				: RunTape.Restore(new GodotContent(), RunTape.Read(path), step, Remember);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException
			or ArgumentException or InvalidOperationException or IndexOutOfRangeException or KeyNotFoundException or OverflowException)
		{
			GD.Print($"lab: cannot resume: {ex.Message}");
			Notify("Reprise impossible · vérifie la version et le journal");
			return false;
		}
		LoadExperiment(point);
		if (prior is { } entry && point.Run.Status != RunStatus.Fighting && point.Run.Fight.Status == FightStatus.Won)
			run!.RestoreEntry(entry);
		return true;
	}

	void LoadExperiment(ResumePoint point)
	{
		CloseTool();
		EndRun("fork");
		var start = point.Start;
		content = point.Content;
		catalogue = start.Catalogue;
		sample = samples.FirstOrDefault(s => s.Id == start.Sample);
		hero = point.Run.Hero;
		draft = catalogue == "draft";
		bosses = start.Bosses;
		runFile = null;
		GD.Print($"lab: resumed {point.Source}");
		StartRun(start.RoomIndex, start.Seed, start.Kit, start.Door, point);
	}

	void Jump(int room, int door, ulong seed)
	{
		var kit = new LabEdit("kit", run!.Run.LabKit);
		var fresh = Run.Start(content, seed, room, hero, Unlocks.Archetypes(content, bosses), door);
		fresh.DepotKnown = fresh.HasDepot && run.Run.DepotKnown;
		if (!fresh.TryEdit(kit))
		{
			Notify("Équipement incompatible avec les limites du départ");
			return;
		}
		var start = new RunStart(catalogue, sample?.Id, hero.Id, seed, room, door, [], bosses, fresh.DepotKnown, [new(Verb.Edit, Edit: kit)]);
		LoadExperiment(new(content, fresh, start, $"salle {room + 1}"));
	}

	public override void _ExitTree()
	{
		if (run != null)
			lab?.End(run.Run, "quit");
		lab?.Dispose();
	}

	void UpdateRecordingClock() => lab?.Active(focused && pause == null && toolWindow == null);

	public override void _Input(InputEvent e)
	{
		if (lab == null || e is not InputEventKey { Pressed: true, Echo: false } key
			|| cutting || settings != null || pause != null || toolWindow != null)
			return;
		switch (key.Keycode)
		{
			case Key.F2 when lab.Tools && run != null && end == null:
				if (!run.CanExperiment)
				{
					Notify("Termine l’action ou le choix en cours");
					break;
				}
				var panel = new DebugPanel();
				OpenTool(panel);
				panel.Open(content, run.Run, lab.Root, run.Experiment, Jump, CloseTool);
				break;
			case Key.F4 when lab.Tools && end == null && (menu != null || run?.CanExperiment == true):
				lab.Report();
				var history = new HistoryPanel();
				OpenTool(history);
				history.Open(lab.Root, ResumeRecording, CloseTool);
				break;
			case Key.F8 or Key.F9 when run != null && end == null:
				Mark(key.Keycode == Key.F9);
				break;
			default: return;
		}
		GetViewport().SetInputAsHandled();
	}

	void OpenTool(Control panel)
	{
		toolWindow = panel;
		menu?.Cover(true);
		if (run != null)
			run.ProcessMode = ProcessModeEnum.Disabled;
		UpdateRecordingClock();
		layer.AddChild(panel);
	}

	void CloseTool()
	{
		if (toolWindow == null)
			return;
		toolWindow.QueueFree();
		toolWindow = null;
		menu?.Cover(false);
		if (run != null)
		{
			run.ProcessMode = ProcessModeEnum.Inherit;
			run.ShowResult();
		}
		UpdateRecordingClock();
	}

	void Mark(bool annotate)
	{
		if (lab is not { Recording: true } log || run is not { } screen)
		{
			Notify("Journal indisponible");
			return;
		}
		var shot = "";
		if (DisplayServer.GetName() != "headless")
		{
			var file = $"mark-{Guid.NewGuid():N}.png";
			using var image = GetViewport().GetTexture().GetImage();
			if (image != null && image.SavePng(Path.Combine(log.Folder, file)) == Error.Ok)
				shot = file;
		}

		void Save(string note)
		{
			log.Mark(screen.Run, note, shot);
			if (log.Recording)
				Notify(shot.Length == 0 ? "Repère ajouté · sans image" : "Repère et capture enregistrés");
		}
		if (!annotate)
			Save("");
		else
		{
			var note = new HistoryPanel();
			OpenTool(note);
			note.Note(text => { Save(text); CloseTool(); });
		}
	}

	void Notify(string message)
	{
		notice?.QueueFree();
		var label = new Label
		{
			Text = message, ThemeTypeVariation = "Pixel", Modulate = Ui.Teal, MouseFilter = Control.MouseFilterEnum.Ignore,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		notice = label;
		layer.AddChild(label);
		label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
		label.Position += new Vector2(0, 12);
		var fade = label.CreateTween();
		fade.TweenInterval(1.2);
		fade.TweenProperty(label, "modulate:a", 0f, 0.3);
		fade.TweenCallback(Callable.From(() => { notice = null; label.QueueFree(); }));
	}
}
