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

	void Build(string title, Vector2 size)
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(Look.Veil());
		var area = Look.SafeArea();
		AddChild(area);
		area.AddChild(panel);
		panel.CustomMinimumSize = size;
		panel.AddChild(body);
		body.AddChild(Look.Heading(title));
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

	internal void Open(string root, Func<string, int?, bool> restore, Action close)
	{
		cancel = close;
		Build("Historique des essais", new(580, 314));
		var files = new OptionButton { FitToLongestItem = false, ClipText = true };
		var list = new ItemList { SizeFlagsVertical = SizeFlags.ExpandFill };
		var hint = new Label { ClipText = true, Modulate = Ui.Teal };
		body.AddChild(files);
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
		folder.Pressed += () => OS.ShellOpen(files.Selected < 0 ? sessions.FullName : paths[files.Selected].DirectoryName!);
		var rows = new List<Observation>();
		void Select(long i)
		{
			var row = rows[(int)i];
			hint.Text = $"#{row.Step}   /   {row.Hp} PV   {row.Ap} PA   {row.Gold} or   /   {string.Join(" · ", row.Relics)}";
			play.Disabled = false;
		}
		void Load(long index)
		{
			play.Disabled = true;
			rows.Clear();
			list.Clear();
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
		list.ItemSelected += Select;
		files.ItemSelected += Load;
		play.Pressed += () =>
		{
			if (list.GetSelectedItems() is [var i] && !restore(paths[files.Selected].FullName, rows[i].Step))
				hint.Text = "Journal incompatible ou modifié. La partie en cours est intacte.";
		};
		if (paths.Length > 0)
			Load(0);
		else
			hint.Text = "Aucun essai enregistré";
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
