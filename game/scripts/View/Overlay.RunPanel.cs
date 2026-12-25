using Arena.Core.Runs;
using Arena.Core.Content;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

sealed partial class Overlay
{
	// ---- The run panel: the rules in one place, built from the content ----

	StageRoute? shownRoute;
	bool shownReplacement;

	void RunPanel()
	{
		runPanel.Visible = s.RunOpen;
		if (!s.RunOpen)
		{
			runShown = runNext = false;
			return;
		}
		if (runNext)
		{
			runNext = false;
			CentreRunPanel();
			s.Flow.PanelIn(runPanel, runPanel.Scale);
		}
		// Victory can turn a fight into a reward without rebuilding the hand.
		if (!ReferenceEquals(shownRoute, s.Route) || shownReplacement != (s.Pending is not null))
		{
			Clear(runBody);
			BuildRunPanel();
			shownRoute = s.Route;
			shownReplacement = s.Pending is not null;
		}
		if (!runShown)
		{
			runShown = runNext = true;
			runPanel.Modulate = Colors.Transparent;
		}
	}

	public void Invalidate(bool reroll = false)
	{
		builtFor = "";
		shownRoute = null;
		keepClasp = reroll && s.Run.Reserved is not null;
	}

	void BuildRunPanel()
	{
		var f = s.Fight;
		// Give the forecast and glossary their own column beside the build and controls.
		var columns = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		columns.AddThemeConstantOverride("separation", 16);
		runBody.AddChild(columns);
		var left = Column(columns);
		var right = Column(columns);
		into = left;
		Forecast();
		Gap();
		Title("Mots-clés", "Pixel", Ui.Gold);
		KeywordGrid(f.Rules, "mult", "dos", "tourner", "collision", "explosion", "meche", "vue", "garde", "fureur");
		if (f.Rules.SharedRicochet)
			KeywordGrid(f.Rules, "proie");
		into = right;
		Title("Sorts équipés", "Pixel", Ui.Teal);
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
		Gap();
		Title("Touches · Tab pour fermer", "Pixel", Ui.Blue);
		if (s.PendingOffer is { } pending)
			Grid(4, ($"1–{(pending.IsRelic ? s.Run.Relics.Count : s.Bar.Count)}", "choisir"),
				("Échap", "annuler"), ("Même touche", "confirmer"));
		else if (s.DoorsOpen)
			Grid(4, ($"1–{s.Run.Doors.Count}", "choisir une porte"));
		else if (s.Run.Status == RunStatus.Shop)
		{
			Grid(4, ("Chiffre", "acheter"), ("Maj + chiffre", "réserver ou libérer"), ("R", "relancer"), ("Espace", "fin des achats"));
			if (s.Run.CanChooseDepot)
				Grid(("D", "changer de sortie"));
		}
		else if (s.Run.Status is RunStatus.Reward or RunStatus.Pack)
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

	void Forecast()
	{
		var run = s.Run;
		var route = s.Route;
		var stage = route.Stage >= run.StageCount ? $"Infini · Étage {route.Stage + 1}" : $"Étage {route.Stage + 1}/{run.StageCount}";
		var fight = route.DoorHp.Count > 0 ? "Prochain combat" : "Combat";
		Title($"{stage} · {fight} {route.Step + 1}/{route.StepCount}", "Pixel", Ui.Gold);

		var doors = run.NextDoors;
		if (route.DoorHp.Count > 0 && doors is not [{ Boss: true }])
			Line("Ennemis · " + string.Join("   ou   ", doors.Select((d, i) => $"{StageRoute.Label(d)} ({Ui.Number(route.DoorHp[i])} PV)")));
		else if (doors.Count > 1)
			Line("Portes suivantes · " + string.Join(" ou ", doors.Select(StageRoute.Label)));
		foreach (var door in doors.Where(d => d.Challenge != Challenge.None))
			Line($"Défi · {StageRoute.Label(door)} · {StageRoute.Feat(door.Challenge)} · {{teal:Relance offerte}}");
		foreach (var service in doors.Select(run.EngravingFor).OfType<Offer>())
			Line($"Porte Relique · {{gold:Gravure}} · {CardText.Engraving(service)}");

		if (route.BossHp > 0)
		{
			var pact = route.PactIncluded ? " · Pacte inclus" : "";
			if (route.Fork is { } fork)
			{
				Line($"{{gold:{route.Boss}}} · {Ui.Number(fork.SoloHp)} PV seul ou {Ui.Number(route.BossHp)} PV avec le {fork.Escort}.");
				if (route.Depot is { } depot)
					Line($"{{teal:Dépôt · Fourgon}} · {Ui.Number(depot.SoloHp)} PV seul ou {Ui.Number(depot.EscortedHp)} PV avec le {fork.Escort}.");
			}
			else
				Line($"Boss · {{gold:{route.Boss}}} {route.Company ?? "et alliés"} · {Ui.Number(route.BossHp)} PV au départ{pact}");
			if (route.Hint.Length > 0)
				Line(route.Hint);
			if (route.Promised)
				Line(route.Stage == run.StageCount - 1
					? "{gold:Relique légendaire si tu choisis « Continuer ».}"
					: "{gold:Relique légendaire garantie après le boss.}");
		}
		var signs = Discoveries.Read(run, s.Draft);
		if (signs.Hunt is { } hunt)
			Line($"{{gold:{hunt}}}");
		if (signs.Mark is { } mark && !run.Endless)
			Line($"{{teal:{mark}}}");
		if (route.Plan is { } plan)
		{
			var bonus = plan.Clean > 0 ? $" · +{plan.Clean} or sans perte nette de PV" : "";
			Line($"Prochaine victoire · {{gold:+{plan.Win} or}}{bonus}");
			var prices = new List<string>();
			if (plan.Forge is { } forge)
				prices.Add($"Forge {forge} or");
			if (plan.RarePack is { } pack)
				prices.Add($"Paquet rare {pack} or si disponible");
			if (prices.Count > 0)
				Line("À prévoir · " + string.Join(" · ", prices));
		}
		if (run.Reserved is { } held)
		{
			if (run.IsLastChance(held))
				Line($"{{teal:Dernière chance}} · {held.Name} à {held.Price} or. Expire au départ.");
			else
			{
				Line($"{{teal:{ReservationLine(run, held)}}}");
				if (run.Status is RunStatus.Shop or RunStatus.Doors)
				{
					if (run.FinalShopAhead)
						Line("Si tu continues après le boss final.");
					if (s.Shortfall(held) is { } missing)
						Line(missing);
				}
			}
		}
		if (!s.Between)
		{
			Gap();
			Line("Vide la barre des ennemis. Dégâts = {teal:Base} × Mult du coup.");
			Line("Les ennemis avancent puis frappent. Les hachures signalent un pas risqué.");
		}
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
