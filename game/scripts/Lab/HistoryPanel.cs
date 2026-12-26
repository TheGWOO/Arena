using System.Text.Json;
using Arena.Game.Shell;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Lab;

/// <summary>Review the recorded decisions, then branch from any one without overwriting the original.</summary>
internal sealed partial class HistoryPanel : Control
{
	readonly PanelContainer panel = new() { ThemeTypeVariation = "MenuPanel" };
	readonly VBoxContainer body = new();
	Action cancel = null!;

	Label Build(string title, Vector2 size)
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(Look.Veil());
		var area = Look.SafeArea();
		AddChild(area);
		area.AddChild(panel);
		panel.CustomMinimumSize = size;
		panel.AddChild(body);
		var heading = Look.Heading(title);
		body.AddChild(heading);
		return heading;
	}

	internal void Note(Action<string> save)
	{
		Build("Marquer ce moment", new(400, 110));
		var line = new LineEdit { PlaceholderText = "Qu’as-tu remarqué ?", MaxLength = 200 };
		body.AddChild(line);
		line.TextSubmitted += text => save(text.Trim());
		cancel = () => save("");
		var actions = new HBoxContainer();
		body.AddChild(actions);
		var skip = new Button { Text = "Sans note   Échap", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		var ok = new Button { Text = "Enregistrer   Entrée", ThemeTypeVariation = "GoldButton", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		skip.Pressed += cancel;
		ok.Pressed += () => save(line.Text.Trim());
		actions.AddChild(skip);
		actions.AddChild(ok);
		Look.Middle(panel);
		line.GrabFocus();
	}

	static FileInfo[] Situations(string personal)
	{
		var examples = OS.HasFeature("editor")
			? Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tools", "situations")
			: Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "situations");
		var mine = Directory.CreateDirectory(personal).EnumerateFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc);
		var included = Directory.Exists(examples) ? new DirectoryInfo(examples).GetFiles("*.json") : [];
		return [.. mine, .. included.OrderBy(f => f.Name, StringComparer.Ordinal)];
	}

	internal void Open(string root, Func<string, int?, bool, bool> restore, Action close)
	{
		cancel = close;
		const string history = "Historique des essais";
		var heading = Build(history, new(580, 314));
		var nav = new HBoxContainer();
		var files = new OptionButton { FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		var pin = new Button { Text = "Épingler", Disabled = true, TooltipText = "Garder cette action dans les situations" };
		var toggle = new Button { Text = "Situations" };
		var guide = new Label
		{
			Text = "Rejouer crée un nouvel essai. La partie d’origine reste disponible.",
			ThemeTypeVariation = "PixelDim", SizeFlagsHorizontal = SizeFlags.ExpandFill, Visible = false
		};
		nav.AddChild(guide);
		nav.AddChild(files);
		nav.AddChild(pin);
		nav.AddChild(toggle);
		var list = new ItemList { SizeFlagsVertical = SizeFlags.ExpandFill };
		var hint = new Label { ClipText = true, Modulate = Ui.Teal };
		body.AddChild(nav);
		body.AddChild(list);
		body.AddChild(hint);
		var footer = new HBoxContainer();
		body.AddChild(footer);
		var folder = new Button { Text = "Dossier de la session" };
		var back = new Button { Text = "Retour   F4" };
		var play = new Button { Text = "Reprendre ici", ThemeTypeVariation = "GoldButton", Disabled = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		footer.AddChild(folder);
		footer.AddChild(back);
		footer.AddChild(play);
		back.Pressed += close;
		DirectoryInfo sessions;
		FileInfo[] paths;
		try
		{
			sessions = Directory.CreateDirectory(Path.Combine(root, "sessions"));
			paths = sessions.EnumerateDirectories().OrderByDescending(d => d.Name)
				.SelectMany(d => d.EnumerateFiles("run-*.jsonl").OrderByDescending(f => f.Name)).ToArray();
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			folder.Disabled = true;
			hint.Text = "Dossier de sessions inaccessible.";
			Look.Middle(panel);
			return;
		}
		foreach (var file in paths)
			files.AddItem($"{file.Directory!.Name}   /   {file.Name}");
		var personal = Path.GetFullPath(Path.Combine(root, "situations"));
		FileInfo[]? library = null;
		folder.Pressed += () => OS.ShellOpen(library != null ? personal
			: files.Selected < 0 ? sessions.FullName : paths[files.Selected].DirectoryName!);
		var rows = new List<Observation>();
		void Select(long i)
		{
			if (library != null)
			{
				hint.Text = library[i].DirectoryName == personal ? "Situation épinglée  /  Tu peux renommer son fichier." : "Situation fournie avec le labo";
				play.Disabled = false;
				return;
			}
			var row = rows[(int)i];
			hint.Text = $"#{row.Step}   /   {row.Hp} PV   {row.Ap} PA   {row.Gold} or"
				+ (row.Relics.Length > 0 ? $"   /   {string.Join(" · ", row.Relics)}" : "");
			play.Disabled = pin.Disabled = false;
		}
		void Load(long index)
		{
			play.Disabled = pin.Disabled = true;
			rows.Clear();
			list.Clear();
			if (index < 0)
			{
				hint.Text = "Aucun essai enregistré";
				return;
			}
			try
			{
				foreach (var frame in RunTape.Read(paths[index].FullName))
				{
					if (frame.View is not { Relics: not null } row)
						throw new InvalidDataException();
					if (frame.Command == null && row.Action is not ("start" or "mark"))
						continue;
					var line = list.AddItem($"{row.Step,3}    Salle {row.Room}   /   Tour {row.Turn}      {SessionReport.Label(row.Action)}    {row.Detail}   {row.Target}");
					if (row.Action == "mark")
						list.SetItemCustomFgColor(line, Ui.Gold);
					else if (row.Action is "start" or "door" or "finish")
						list.SetItemCustomFgColor(line, Ui.Teal);
					rows.Add(row);
				}
				if (rows.Count == 0)
					throw new InvalidDataException();
				files.TooltipText = $"{rows[0].Hero} · {rows[0].Detail} · {rows[0].Seed}";
				files.Text = $"{files.GetItemText((int)index)}    ·    {files.TooltipText}";
				list.Select(rows.Count - 1);
				Select(rows.Count - 1);
				Callable.From(list.EnsureCurrentIsVisible).CallDeferred();
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
			{
				GD.Print($"lab: cannot read: {ex.Message}");
				hint.Text = "Journal incomplet ou illisible";
			}
		}
		void ShowLibrary()
		{
			// Only read the chosen file. A bad or incompatible example must not hide the rest.
			library = Situations(personal);
			files.Visible = pin.Visible = false;
			guide.Visible = play.Disabled = true;
			heading.Text = "Situations";
			toggle.Text = "Parties";
			folder.Text = "Mes situations";
			play.Text = "Rejouer";
			list.Clear();
			foreach (var file in library)
				list.AddItem(Path.GetFileNameWithoutExtension(file.Name));
			if (library.Length > 0)
			{
				list.Select(0);
				Select(0);
			}
			else
				hint.Text = "Aucune situation disponible";
		}
		toggle.Pressed += () =>
		{
			if (library == null)
			{
				try { ShowLibrary(); }
				catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { hint.Text = "Dossier de situations inaccessible"; }
				return;
			}
			library = null;
			files.Visible = pin.Visible = true;
			guide.Visible = false;
			heading.Text = history;
			toggle.Text = "Situations";
			folder.Text = "Dossier de la session";
			play.Text = "Reprendre ici";
			Load(files.Selected);
		};
		pin.Pressed += () =>
		{
			if (library != null || list.GetSelectedItems() is not [var i])
				return;
			try
			{
				var row = rows[i];
				var item = Situation.Pin(new GodotContent(), RunTape.Read(paths[files.Selected].FullName), row.Step);
				var file = $"{DateTime.Now:yyyy-MM-dd HH.mm.ss.fff} - Salle {row.Room} - Tour {row.Turn} - Action {row.Step}.json";
				item.Save(Path.Combine(Directory.CreateDirectory(personal).FullName, file));
				ShowLibrary();
			}
			catch (Exception ex) when (Situation.IsInputError(ex))
			{
				GD.Print($"lab: cannot pin: {ex.Message}");
				hint.Text = "Épinglage impossible. Vérifie le journal et la version.";
			}
		};
		list.ItemSelected += Select;
		files.ItemSelected += Load;
		play.Pressed += () =>
		{
			if (list.GetSelectedItems() is not [var i])
				return;
			var ok = library != null ? restore(library[i].FullName, null, true) : restore(paths[files.Selected].FullName, rows[i].Step, false);
			if (!ok)
				hint.Text = "Reprise incompatible. La partie en cours est intacte.";
		};
		Load(paths.Length == 0 ? -1 : 0);
		Look.Middle(panel);
	}

	public override void _Input(InputEvent e)
	{
		if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.F4 })
		{
			GetViewport().SetInputAsHandled();
			cancel();
		}
	}
}
