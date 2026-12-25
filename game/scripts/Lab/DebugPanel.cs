using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Game.Shell;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Lab;

/// <summary>A paused lab session. Only the supplied callbacks can affect play.</summary>
internal sealed partial class DebugPanel : Control
{
	enum Page { Vitals, Spells, Relics, Kits, Route }

	GameContent content = null!;
	Run run = null!;
	string folder = "";
	Func<LabEdit, bool> apply = null!;
	Action<int, int, ulong> jump = null!;
	Action close = null!;
	readonly Label feedback = Caption("");
	readonly VBoxContainer rows = new();
	Page page;
	int slot;
	bool Fighting => run.Status == RunStatus.Fighting;
	bool Offering => run.Status is RunStatus.Reward or RunStatus.Shop;

	internal void Open(GameContent content, Run run, string folder, Func<LabEdit, bool> apply, Action<int, int, ulong> jump, Action close)
	{
		(this.content, this.run, this.folder, this.apply, this.jump, this.close) = (content, run, folder, apply, jump, close);
		ProcessMode = ProcessModeEnum.Always;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(Look.Veil());
		var area = Look.SafeArea();
		AddChild(area);
		var panel = new PanelContainer { ThemeTypeVariation = "MenuPanel", CustomMinimumSize = new Vector2(590, 316) };
		area.AddChild(panel);
		var body = new VBoxContainer();
		panel.AddChild(body);
		var title = new HBoxContainer();
		body.AddChild(title);
		title.AddChild(new Label { Text = "Atelier", ThemeTypeVariation = "PixelBig" });
		title.AddChild(Caption($"   {run.Hero.Name}   /   Salle {run.FightIndex + 1}   /   {run.Fight.Tableau.Id}"));
		Press(title, "Reprendre   F2", close, gold: true, stretch: false);
		body.AddChild(new HSeparator());
		rows.SizeFlagsVertical = SizeFlags.ExpandFill;
		body.AddChild(rows);
		body.AddChild(new HSeparator());
		body.AddChild(feedback);
		Present(Offering ? Page.Spells : Page.Vitals);
		Look.Middle(panel);
	}

	public override void _Input(InputEvent e)
	{
		if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.F2 })
			return;
		GetViewport().SetInputAsHandled();
		close();
	}

	void Present(Page next)
	{
		page = next;
		Clear(rows);
		var nav = new HBoxContainer();
		rows.AddChild(nav);
		void Tab(Page target, string name, bool enabled = true) =>
			Press(nav, name, () => Present(target), page == target, enabled);
		Tab(Page.Vitals, "Ressources");
		Tab(Page.Spells, "Sorts", Fighting || Offering);
		Tab(Page.Relics, "Reliques", Fighting || Offering);
		Tab(Page.Kits, "Favoris");
		Tab(Page.Route, "Parcours");
		switch (page)
		{
			case Page.Vitals: Vitals(); break;
			case Page.Spells or Page.Relics: Catalogue(); break;
			case Page.Kits: Kits(); break;
			case Page.Route: Route(); break;
		}
	}

	void Edit(LabEdit edit)
	{
		if (!apply(edit))
		{
			Tell(edit.Kind == "offer" ? "Offre indisponible, déjà présente ou réservée dans un paquet." :
				"Modification refusée. Vérifie les valeurs et les places disponibles.", Ui.Red);
			return;
		}
		if (edit.Kind is "retry" or "win")
		{
			close();
			return;
		}
		Present(page);
		Tell($"Appliqué   /   {run.Hero.Name}   /   {run.Gold} or   /   {run.Bar.Count} sorts   /   {run.Relics.Count} reliques", Ui.Teal);
	}

	void Vitals()
	{
		var f = run.Fight;
		Tell(Fighting ? "Les PA et PM valent pour ce tour. Les modifications d’équipement relancent le combat." :
			"Modifie la réserve d’or. Les réglages de combat seront disponibles dans la salle suivante.");
		var grid = new GridContainer { Columns = 6 };
		rows.AddChild(grid);
		void Gauge(string name, string kind, int value, int lo, int hi, int step, Color tint)
		{
			grid.AddChild(Caption(name, tint));
			var input = Number(value.ToString(), 5);
			grid.AddChild(input);
			void Set(int n) => Edit(new(kind, Index: n));
			void Enter(string text)
			{
				if (int.TryParse(text, out var n) && n >= lo && n <= hi)
					Set(n);
				else
					Tell($"Choisis une valeur entre {lo} et {hi}.", Ui.Red);
			}
			input.TextSubmitted += Enter;
			Press(grid, "Appliquer", () => Enter(input.Text));
			Press(grid, $"-{step}", () => Set(Math.Max(value - step, lo)), enabled: value > lo);
			Press(grid, $"+{step}", () => Set(Math.Min(value + step, hi)), enabled: value < hi);
			Press(grid, "Max", () => Set(hi), enabled: value != hi);
		}
		if (Fighting)
		{
			Gauge("Vie", "hp", f.Hp, 1, f.MaxHp, 5, Ui.Red);
			Gauge("PA", "ap", f.ActionPoints, 0, 99, 1, Ui.Gold);
			Gauge("PM", "mp", f.MovementPoints, 0, 99, 1, Ui.Teal);
		}
		Gauge("Or", "gold", run.Gold, 0, 9999, 10, Ui.Gold);
		if (!Fighting)
			return;
		rows.AddChild(new HSeparator());
		var actions = new HBoxContainer();
		rows.AddChild(actions);
		Press(actions, run.Invincible ? "Invincible   OUI" : "Invincible   NON",
			() => Edit(new("invincible", Index: run.Invincible ? 0 : 1)), run.Invincible);
		Press(actions, "Recommencer", () => Edit(new("retry")));
		Press(actions, "Victoire immédiate", () => Edit(new("win")));
	}

	void Catalogue()
	{
		var spells = page == Page.Spells;
		var held = spells ? run.Bar.Select(s => s.Id).ToArray() : run.Relics.Select(r => r.Id).ToArray();
		var limit = spells ? content.Rules.MaxSpells : content.Rules.MaxRelics;
		if (Offering)
		{
			Tell("Choisis un emplacement puis sa nouvelle offre. Les réservations et paquets restent intacts.");
			var slots = new HBoxContainer();
			rows.AddChild(slots);
			var cards = run.Status == RunStatus.Shop ? run.Cards : run.Offers;
			bool Locked(Offer? card) => run.Status == RunStatus.Shop && card is not null && run.IsReserved(card);
			if (slot < 0 || slot >= cards.Count || Locked(cards[slot]))
				slot = Enumerable.Range(0, cards.Count).FirstOrDefault(i => !Locked(cards[i]), -1);
			foreach (var (index, item) in cards.Index())
			{
				Press(slots, $"{index + 1}   {item?.Name ?? "Vide"}", () => { slot = index; Present(page); },
					slot == index, !Locked(item));
			}
		}
		else
		{
			Tell($"{held.Length} / {limit}   •   Clique pour équiper ou retirer. Chaque modification relance la salle.");
			rows.AddChild(Caption(held.Length == 0 ? "Aucune relique" : Describe(held)));
		}
		var list = spells ? content.Spells.Values.Select(s => (s.Id, s.Name, s.Text))
			: content.Relics.Values.Select(r => (r.Id, r.Name, r.Text));
		var grid = new GridContainer { Columns = 4 };
		Scroll(grid);
		foreach (var (id, name, text) in list.OrderBy(item => item.Name))
		{
			var fitted = held.Contains(id);
			var enabled = Offering ? !fitted && slot >= 0 : fitted ? !spells || held.Length > 1 : held.Length < limit;
			var item = Press(grid, (fitted ? "-  " : "") + name, () =>
				Edit(Offering ? new("offer", id, slot) : new(fitted ? "remove" : "add", id)), fitted && Fighting, enabled);
			item.TooltipText = KeywordText.Plain(text);
		}
	}

	void Kits()
	{
		Tell("Les favoris gardent les sorts et reliques de base. Charger un favori relance le combat.");
		foreach (var index in Enumerable.Range(1, 3))
		{
			var file = Path.Combine(folder, $"kit-{index}.txt");
			var row = new HBoxContainer();
			rows.AddChild(row);
			try
			{
				var kit = File.Exists(file) ? File.ReadAllText(file).Trim() : "";
				row.AddChild(Caption($"Favori {index}", Ui.Gold));
				Press(row, "Charger", () => Edit(new("kit", kit)), enabled: Fighting && kit != "");
				var confirm = kit == "";
				var save = Press(row, confirm ? "Enregistrer" : "Remplacer");
				save.Pressed += () =>
				{
					if (confirm)
						SaveKit(file, index);
					else
					{
						confirm = true;
						save.Text = "Confirmer";
					}
				};
				var label = Caption(kit == "" ? "Vide" : Describe(kit.Split(',')));
				label.ClipText = false;
				label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
				label.MaxLinesVisible = 2;
				rows.AddChild(label);
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				row.AddChild(Caption($"Favori {index} illisible.", Ui.Red));
			}
		}
	}

	void SaveKit(string file, int index)
	{
		try
		{
			Directory.CreateDirectory(folder);
			File.WriteAllText(file + ".tmp", run.LabKit);
			File.Move(file + ".tmp", file, true);
			Present(page);
			Tell($"Favori {index} enregistré.", Ui.Teal);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			Tell("Enregistrement impossible. Vérifie le dossier de l’atelier.", Ui.Red);
		}
	}

	void Route()
	{
		var header = new HBoxContainer();
		rows.AddChild(header);
		header.AddChild(Caption("Graine", Ui.Gold));
		var seed = Number(run.Seed.ToString(), 20);
		header.AddChild(seed);
		var grid = new GridContainer { Columns = 3 };
		Scroll(grid);
		void ListDoors(string text)
		{
			Clear(grid);
			if (!ulong.TryParse(text, out var value))
			{
				Tell("Entre une graine valide, un entier positif ou nul.", Ui.Red);
				return;
			}
			Tell("Chaque porte lance une nouvelle partie avec ton équipement de base.");
			foreach (var (fight, doors) in run.LabDoors(value).Index())
				foreach (var (door, board) in doors.Index())
					Press(grid, $"{fight + 1}   {(board.Boss ? "BOSS   " : "")}{board.Id}", () =>
					{
						close();
						jump(fight, door, value);
					}, board.Boss);
		}
		seed.TextChanged += ListDoors;
		ListDoors(seed.Text);
	}

	string Describe(IEnumerable<string> ids) => string.Join("   /   ", ids.Select(id =>
		content.Spells.GetValueOrDefault(id)?.Name ?? content.Relics.GetValueOrDefault(id)?.Name ?? "?"));

	void Scroll(Control child)
	{
		var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
		rows.AddChild(scroll);
		child.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		scroll.AddChild(child);
	}

	static void Clear(Control parent)
	{
		foreach (var child in parent.GetChildren().OfType<Control>())
		{
			child.Hide();
			child.QueueFree();
		}
	}

	void Tell(string text, Color? colour = null)
	{
		feedback.Text = text;
		feedback.AddThemeColorOverride("font_color", colour ?? Ui.Dim);
	}

	static Label Caption(string text, Color? tint = null)
	{
		var label = new Label { Text = text, ClipText = true, ThemeTypeVariation = "Pixel", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		label.AddThemeColorOverride("font_color", tint ?? Ui.Text);
		return label;
	}

	static LineEdit Number(string text, int length) => new()
	{
		Text = text, MaxLength = length, Alignment = HorizontalAlignment.Center,
		CustomMinimumSize = new Vector2(length * 8 + 14, 20), SelectAllOnFocus = true,
	};

	static Button Press(Container parent, string text, Action? action = null, bool gold = false, bool enabled = true, bool stretch = true)
	{
		var button = new Button
		{
			Text = text, Disabled = !enabled, ThemeTypeVariation = gold ? "GoldButton" : "Button",
			SizeFlagsHorizontal = stretch ? SizeFlags.ExpandFill : SizeFlags.ShrinkEnd,
		};
		if (action is not null)
			button.Pressed += action;
		parent.AddChild(button);
		return button;
	}
}
