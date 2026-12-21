using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

sealed partial class Overlay
{
	// ---- The run panel: the rules in one place, built from the content ----

	void RunPanel()
	{
		runPanel.Visible = s.RunOpen;
		if (!s.RunOpen)
		{
			runShown = false;
			return;
		}
		if (runNext)
		{
			runNext = false;
			CentreRunPanel();
			s.Flow.PanelIn(runPanel, runPanel.Scale);
		}
		if (runBody.GetChildCount() == 0)
			BuildRunPanel();
		if (!runShown)
		{
			runShown = runNext = true;
			runPanel.Modulate = Colors.Transparent;
		}
	}

	public void Invalidate()
	{
		builtFor = "";
		foreach (var child in runBody.GetChildren())
			child.QueueFree();
	}

	void BuildRunPanel()
	{
		var f = s.Fight;
		// Two columns, so the whole panel fits the screen even with a full build: the rules, keywords and keys, then
		// the build.
		var columns = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		columns.AddThemeConstantOverride("separation", 16);
		runBody.AddChild(columns);
		var left = Column(columns);
		var right = Column(columns);
		into = left;
		Line("Vide la barre des ennemis. Dégâts = {teal:Base} × Mult du coup.");
		Line("Les ennemis avancent puis frappent. Le {red:rouge} indique le danger en fin de tour.");
		Gap();
		Title("Mots-clés", "Pixel", Ui.Gold);
		KeywordGrid(f.Rules, "mult", "dos", "tourner", "collision", "explosion", "meche", "vue", "garde", "fureur");
		into = right;
		Title("Sorts", "Pixel", Ui.Teal);
		Grid(s.Bar.Select(s.BarReading).Select((sp, i) =>
			($"{i + 1} {sp.Name} · {sp.Cost} PA", $"Portée {CardText.Range(sp)} · {CardText.Effect(sp, f.Rules)}")).ToArray());
		if (s.Run.Relics.Count > 0)
		{
			Gap();
			Title("Reliques", "Pixel", Ui.Gold);
			Grid(s.Run.Relics.Select(r => (r.Name, CardText.Relic(r))).ToArray());
			// a relic above common names itself in its tier's colour
			var names = ((GridContainer)into.GetChild(into.GetChildCount() - 1)).GetChildren().OfType<Label>().ToList();
			for (var i = 0; i < names.Count && i < s.Run.Relics.Count; i++)
				if (Hud.TierOf(s.Run.Relics[i]) is var tier && tier != Tactile.Tier.Common)
					names[i].Modulate = Tactile.TierColour(tier) with { A = 1 };
		}
		into = left;
		Gap();
		Title("Touches", "Pixel", Ui.Blue);
		if (s.PendingOffer is { } pending)
			Grid(4, ($"1–{(pending.IsRelic ? s.Run.Relics.Count : s.Bar.Count)}", "choisir"),
				("Échap", "annuler"), ("Même touche", "confirmer"));
		else if (s.DoorsOpen)
			Grid(4, ($"1–{s.Run.Doors.Count}", "choisir une porte"));
		else if (s.Run.Status == RunStatus.Shop)
			Grid(4, ("Chiffre", "acheter"), ("R", "relancer"), ("Espace", "quitter la boutique"));
		else if (s.RewardOpen)
			Grid(4, ("Chiffre", "prendre"), ("Espace", "renoncer au choix"));
		else
			Grid(4,
				("Espace", "fin du tour"), ("Z", "annuler le pas"),
				("R", "rejouer"), ("Clic droit", "lâcher le sort"),
				("Clic", "accélérer"), ("Échap", "pause"));
		into = runBody;
		runPanel.ResetSize();
		CallDeferred(MethodName.CentreRunPanel);
	}

	void CentreRunPanel()
	{
		var size = runPanel.GetCombinedMinimumSize();
		runPanel.Size = size;
		float fit = Math.Min(1, Math.Min((Ui.W - 8) / size.X, (Ui.H - 8) / size.Y));
		runPanel.PivotOffset = size / 2;
		runPanel.Scale = Vector2.One * fit;
		runPanel.Position = ((new Vector2(Ui.W, Ui.H) - size) / 2).Round();
	}

	/// <summary>Where the run panel's lines go: its body, or one of its columns.</summary>
	Container into = null!;

	static VBoxContainer Column(Container parent)
	{
		var column = new VBoxContainer { CustomMinimumSize = new Vector2(292, 0), MouseFilter = MouseFilterEnum.Ignore };
		column.AddThemeConstantOverride("separation", 2);
		parent.AddChild(column);
		return column;
	}

	void Title(string text, string variation, Color? colour = null)
	{
		var label = new Label { Text = text, ThemeTypeVariation = variation };
		if (colour is { } c)
			label.Modulate = c;
		into.AddChild(label);
	}

	void Line(string text) => into.AddChild(Rich(text));

	void Gap() => into.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });

	void Grid(params (string Key, string Text)[] lines) => Grid(2, lines);

	/// <summary>Keys and their texts, <paramref name="columns"/> cells a row (two per pair).</summary>
	void Grid(int columns, params (string Key, string Text)[] lines)
	{
		var grid = new GridContainer { Columns = columns };
		grid.AddThemeConstantOverride("h_separation", 10);
		grid.AddThemeConstantOverride("v_separation", 2);
		foreach (var (key, text) in lines)
		{
			grid.AddChild(new Label { Text = key, ThemeTypeVariation = "Pixel" });
			var rich = Rich(text);
			rich.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			grid.AddChild(rich);
		}
		into.AddChild(grid);
	}

	static RichTextLabel Rich(string text) => new()
	{
		BbcodeEnabled = true,
		Text = Ui.Rich(text),
		FitContent = true,
		AutowrapMode = TextServer.AutowrapMode.WordSmart,
		SizeFlagsHorizontal = SizeFlags.ExpandFill,
		ScrollActive = false,
		MouseFilter = MouseFilterEnum.Ignore,
	};
}
