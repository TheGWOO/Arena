using Arena.Core.Content;
using Arena.Core.Grid;
using Arena.Core.Rounds;
using Godot;

namespace Arena.Game;

/// <summary>
/// The prototype's only screen: one round. Click a cell to walk, pick a spell (click or 1-5) then a cell to cast,
/// Space ends the turn, R replays with a new seed, right click or Escape drops the spell. Every hit pops its
/// « Base × Mult » breakdown; hovering a cell with a spell selected previews the cast.
/// </summary>
public partial class ArenaScreen : Control
{
	static readonly Vector2 BoardOrigin = new(80, 170);
	const int LogLines = 7;

	GameContent content = null!;
	ulong seed;
	Round round = null!;
	int? selected;
	readonly Dictionary<int, string> names = [];
	readonly List<string> log = [];

	BoardView board = null!;
	Label turnLabel = null!, apLabel = null!, mpLabel = null!, heartsLabel = null!, scoreLabel = null!;
	ProgressBar scoreBar = null!;
	VBoxContainer handBox = null!;
	Label previewLabel = null!, logLabel = null!, footer = null!;
	PanelContainer overlay = null!;
	Label overlayLabel = null!;

	/// <summary>Sets what the screen plays; call before adding it to the tree.</summary>
	public void Setup(GameContent gameContent, ulong firstSeed)
	{
		content = gameContent;
		seed = firstSeed;
	}

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(new ColorRect { Color = new Color("1b1d24"), MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(1920, 1080) });

		board = new BoardView { Position = BoardOrigin };
		board.CellClicked += OnCellClicked;
		board.HoverChanged += _ => RefreshPreview();
		AddChild(board);

		var top = new HBoxContainer { Position = new Vector2(80, 50) };
		top.AddThemeConstantOverride("separation", 48);
		AddChild(top);
		turnLabel = AddLabel(top, 34);
		apLabel = AddLabel(top, 34);
		mpLabel = AddLabel(top, 34);
		heartsLabel = AddLabel(top, 34);
		scoreLabel = AddLabel(top, 34);
		scoreBar = new ProgressBar { CustomMinimumSize = new Vector2(320, 34), ShowPercentage = false, SizeFlagsVertical = SizeFlags.ShrinkCenter };
		scoreBar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color("2b2f3a") });
		scoreBar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = new Color("e8c35a") });
		top.AddChild(scoreBar);

		var endTurn = new Button { Text = "Fin du tour (Espace)", FocusMode = FocusModeEnum.None, Position = new Vector2(1440, 40), CustomMinimumSize = new Vector2(260, 56) };
		endTurn.AddThemeFontSizeOverride("font_size", 24);
		endTurn.Pressed += EndTurn;
		AddChild(endTurn);
		var replay = new Button { Text = "Rejouer (R)", FocusMode = FocusModeEnum.None, Position = new Vector2(1716, 40), CustomMinimumSize = new Vector2(150, 56) };
		replay.AddThemeFontSizeOverride("font_size", 24);
		replay.Pressed += () => NewRound(seed + 1);
		AddChild(replay);

		var legend = new Label
		{
			Text = "Coup = Base × Mult.  Mult = 1, +1 de dos (bord rouge), +1 par autre cible alignée,\n"
				+ "+1 si la cible a déjà été touchée ce tour.  Poussée bloquée par un mur ou une cible :\n"
				+ $"impact de {content.Rules.ImpactBasePerCell} par case non parcourue.",
			Position = new Vector2(1000, 92),
		};
		legend.AddThemeFontSizeOverride("font_size", 18);
		legend.AddThemeColorOverride("font_color", new Color("8a90a0"));
		AddChild(legend);

		handBox = new VBoxContainer { Position = new Vector2(1000, 180), CustomMinimumSize = new Vector2(866, 0) };
		handBox.AddThemeConstantOverride("separation", 10);
		AddChild(handBox);

		previewLabel = new Label { Position = new Vector2(1000, 712), Size = new Vector2(866, 80), AutowrapMode = TextServer.AutowrapMode.WordSmart };
		previewLabel.AddThemeFontSizeOverride("font_size", 24);
		previewLabel.AddThemeColorOverride("font_color", new Color("f2c14e"));
		AddChild(previewLabel);

		logLabel = new Label { Position = new Vector2(1000, 800), Size = new Vector2(866, 220) };
		logLabel.AddThemeFontSizeOverride("font_size", 21);
		logLabel.AddThemeColorOverride("font_color", new Color("c8ccd6"));
		AddChild(logLabel);

		footer = new Label { Position = new Vector2(80, 1012) };
		footer.AddThemeFontSizeOverride("font_size", 20);
		footer.AddThemeColorOverride("font_color", new Color("8a90a0"));
		AddChild(footer);

		overlay = new PanelContainer { Position = BoardOrigin + new Vector2(113, 330), CustomMinimumSize = new Vector2(600, 160), Visible = false, MouseFilter = MouseFilterEnum.Ignore };
		overlayLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
		overlayLabel.AddThemeFontSizeOverride("font_size", 34);
		overlay.AddChild(overlayLabel);
		AddChild(overlay);

		NewRound(seed);
	}

	static Label AddLabel(Container parent, int size)
	{
		var label = new Label();
		label.AddThemeFontSizeOverride("font_size", size);
		parent.AddChild(label);
		return label;
	}

	// ---- Actions (the mouse, the keys and the scripted --play all come here) ----

	public void NewRound(ulong newSeed)
	{
		seed = newSeed;
		round = Round.Start(content, seed);
		board.Round = round;
		board.Size = new Vector2(round.Size * BoardView.CellSize, round.Size * BoardView.CellSize);
		selected = null;
		log.Clear();
		names.Clear();
		Remember();
		Refresh();
	}

	public void Select(int? handIndex)
	{
		selected = handIndex is { } i && round.CanCast(i) ? i : null;
		Refresh();
	}

	public void Move(Cell cell)
	{
		if (round.ReachableCells().ContainsKey(cell))
			Show(round.Move(cell));
	}

	public void Cast(int handIndex, Cell cell)
	{
		if (!round.CastCells(handIndex).Contains(cell))
			return;
		var spell = round.Hand[handIndex].Spell;
		var events = round.Cast(handIndex, cell);
		selected = null;
		Show(events, spell.Name);
	}

	public void EndTurn()
	{
		if (round.Status != RoundStatus.Playing)
			return;
		selected = null;
		Show(round.EndTurn());
	}

	public void Hover(Cell? cell) => board.SetHovered(cell);

	void OnCellClicked(Cell cell, MouseButton button)
	{
		if (button == MouseButton.Right)
		{
			Select(null);
			return;
		}
		if (button != MouseButton.Left)
			return;
		if (selected is { } i && round.CastCells(i).Contains(cell))
			Cast(i, cell);
		else
			Move(cell);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is not InputEventKey { Pressed: true, Echo: false } key)
			return;
		switch (key.Keycode)
		{
			case >= Key.Key1 and <= Key.Key9:
				var index = (int)(key.Keycode - Key.Key1);
				Select(selected == index ? null : index);
				break;
			case Key.Space:
				EndTurn();
				break;
			case Key.R:
				NewRound(seed + 1);
				break;
			case Key.Escape:
				Select(null);
				break;
			default:
				return;
		}
		GetViewport().SetInputAsHandled();
	}

	// ---- Presentation ----

	/// <summary>Logs and animates what happened, then redraws.</summary>
	void Show(IReadOnlyList<RoundEvent> events, string? spellName = null)
	{
		Remember();
		var delay = 0f;
		foreach (var e in events)
		{
			switch (e)
			{
				case Hit hit:
					var source = hit.Kind == HitKind.Impact ? "Impact" : spellName ?? "Coup";
					var bonuses = hit.Bonuses.Count == 0 ? "" : $" ({string.Join(", ", hit.Bonuses.Select(SpellText.Bonus))})";
					AddLog($"{source} → {NameOf(hit.TargetId)} : {SpellText.Formula(hit)}{bonuses}");
					Popup(hit.Cell, SpellText.Formula(hit), hit.Kind == HitKind.Impact ? new Color("ff9a3c") : new Color("ffd75e"), delay);
					delay += 0.25f;
					break;
				case TargetDefeated defeated:
					AddLog($"{NameOf(defeated.TargetId)} est vaincu.");
					Popup(defeated.Cell, "Vaincu", Colors.White, delay, below: true);
					break;
				case HeroStruck struck:
					AddLog($"{NameOf(struck.TargetId)} te frappe : {struck.HeartsLeft} cœur(s).");
					Popup(round.Hero, "-1 cœur", new Color("ff5c5c"), delay);
					break;
				case TargetSpawned spawned:
					AddLog($"Un {NameOf(spawned.TargetId)} entre dans l'arène.");
					break;
				case TurnStarted started:
					AddLog($"— Tour {started.Turn} —");
					break;
				case RoundEnded:
					AddLog(round.Status == RoundStatus.Won ? "Tableau réussi !" : "Tableau perdu.");
					break;
			}
		}
		Refresh();
	}

	void Remember()
	{
		foreach (var t in round.Targets)
			names[t.Id] = t.Def.Name;
	}

	string NameOf(int id) => names.TryGetValue(id, out var name) ? name : "?";

	void AddLog(string line)
	{
		log.Add(line);
		if (log.Count > LogLines)
			log.RemoveAt(0);
	}

	void Popup(Cell cell, string text, Color color, float delay, bool below = false)
	{
		var label = new Label { Text = text, Modulate = color with { A = 0 }, ZIndex = 10 };
		label.AddThemeFontSizeOverride("font_size", 30);
		label.AddThemeColorOverride("font_outline_color", Colors.Black);
		label.AddThemeConstantOverride("outline_size", 8);
		board.AddChild(label);
		var start = board.CenterOf(cell) - new Vector2(70, below ? -4 : 30);
		label.Position = start;
		label.Size = new Vector2(140, 40);
		label.HorizontalAlignment = HorizontalAlignment.Center;
		var tween = label.CreateTween();
		tween.TweenInterval(delay);
		tween.TweenProperty(label, "modulate:a", 1f, 0.08f);
		tween.Parallel().TweenProperty(label, "position", start + new Vector2(0, -60), 1.2f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		tween.TweenProperty(label, "modulate:a", 0f, 0.4f);
		tween.TweenCallback(Callable.From(label.QueueFree));
	}

	void Refresh()
	{
		turnLabel.Text = $"Tour {round.Turn}/{round.TurnsPerRound}";
		apLabel.Text = $"PA {round.ActionPoints}";
		mpLabel.Text = $"PM {round.MovementPoints}";
		heartsLabel.Text = $"Cœurs {round.Hearts}";
		scoreLabel.Text = $"Score {round.Score} / {round.Threshold}";
		scoreBar.MaxValue = round.Threshold;
		scoreBar.Value = Math.Min(round.Score, round.Threshold);

		RefreshHand();

		var playing = round.Status == RoundStatus.Playing;
		board.Reach = playing ? round.ReachableCells().Keys.ToList() : [];
		board.CastCells = selected is { } i ? round.CastCells(i) : [];
		logLabel.Text = string.Join("\n", log);
		footer.Text = "Clic : se déplacer · 1-5 : choisir un sort, puis clic : lancer · clic droit : annuler · "
			+ $"bord rouge : le dos · graine {seed}";

		overlay.Visible = !playing;
		overlayLabel.Text = round.Status switch
		{
			RoundStatus.Won => $"Tableau réussi !\nScore {round.Score} / {round.Threshold}\nR pour rejouer",
			RoundStatus.Lost when round.Loss == LossReason.Hearts => "Plus de cœurs.\nR pour rejouer",
			RoundStatus.Lost => $"Seuil manqué : {round.Score} / {round.Threshold}\nR pour rejouer",
			_ => "",
		};
		RefreshPreview();
	}

	void RefreshHand()
	{
		foreach (var child in handBox.GetChildren())
			child.QueueFree();
		for (var i = 0; i < round.Hand.Count; i++)
		{
			var index = i;
			var spell = round.Hand[i].Spell;
			var button = new Button
			{
				Text = $"{i + 1}   {spell.Name}  —  {spell.Cost} PA\n      {SpellText.Describe(spell)}",
				Alignment = HorizontalAlignment.Left,
				CustomMinimumSize = new Vector2(866, 92),
				FocusMode = FocusModeEnum.None,
				ToggleMode = true,
				ButtonPressed = selected == i,
				Disabled = !round.CanCast(i),
			};
			button.AddThemeFontSizeOverride("font_size", 24);
			button.Pressed += () => Select(selected == index ? null : index);
			handBox.AddChild(button);
		}
		var remaining = new Label { Text = $"Paquet : {round.DeckCount} · défausse : {round.DiscardCount}" };
		remaining.AddThemeFontSizeOverride("font_size", 20);
		remaining.AddThemeColorOverride("font_color", new Color("8a90a0"));
		handBox.AddChild(remaining);
	}

	void RefreshPreview()
	{
		board.PreviewCells = [];
		previewLabel.Text = "";
		if (selected is not { } i || board.Hovered is not { } cell || !round.CastCells(i).Contains(cell))
		{
			if (selected is { } s && s < round.Hand.Count)
				previewLabel.Text = $"{round.Hand[s].Spell.Name} : choisis une case en orange.";
			board.QueueRedraw();
			return;
		}
		var hits = round.Preview(i, cell).OfType<Hit>().ToList();
		board.PreviewCells = hits.Select(h => h.Cell).ToList();
		previewLabel.Text = hits.Count == 0
			? "Aperçu : aucun coup."
			: $"Aperçu : +{hits.Sum(h => h.Score)}  —  "
				+ string.Join(" ; ", hits.Select(h => $"{(h.Kind == HitKind.Impact ? "impact " : "")}{SpellText.Formula(h)}"
					+ (h.Bonuses.Count == 0 ? "" : $" ({string.Join(", ", h.Bonuses.Select(SpellText.Bonus))})")));
		board.QueueRedraw();
	}
}
