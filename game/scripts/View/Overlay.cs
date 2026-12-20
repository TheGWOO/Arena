using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// What sits over everything, after the post-process (scenes/ui/overlay.tscn): the screen-edge flash, the end of a
/// fight, the offers between two fights, the run panel (Tab) and the one tooltip for whatever is under the pointer.
/// </summary>
sealed partial class Overlay : Control
{
	static readonly PackedScene OfferScene = GD.Load<PackedScene>("res://scenes/ui/offer_card.tscn");

	PanelContainer reward = null!;
	Label rewardTitle = null!;
	HBoxContainer offers = null!, stats = null!, buttons = null!;
	Button rest = null!, reroll = null!;
	string builtFor = "";
	TextureRect edge = null!;
	PanelContainer toast = null!, runPanel = null!, tooltip = null!;
	Label toastTitle = null!, toastHint = null!, tipTitle = null!;
	RichTextLabel tipBody = null!;
	Control dim = null!;
	VBoxContainer runBody = null!;
	FightScreen s = null!;
	(FightStatus Fight, RunStatus Run) shownStatus = (FightStatus.Playing, RunStatus.Fighting);
	string? tipKey;

	public FightScreen Screen { get => s; set => s = value; }

	public override void _Ready()
	{
		edge = GetNode<TextureRect>("%Edge");
		toast = GetNode<PanelContainer>("%Toast");
		toastTitle = GetNode<Label>("%ToastTitle");
		toastHint = GetNode<Label>("%ToastHint");
		dim = GetNode<Control>("%Dim");
		runPanel = GetNode<PanelContainer>("%RunPanel");
		runBody = GetNode<VBoxContainer>("%RunBody");
		tooltip = GetNode<PanelContainer>("%Tooltip");
		tipTitle = GetNode<Label>("%TipTitle");
		tipBody = GetNode<RichTextLabel>("%TipBody");
		reward = GetNode<PanelContainer>("%Reward");
		rewardTitle = GetNode<Label>("%RewardTitle");
		offers = GetNode<HBoxContainer>("%Offers");
		stats = GetNode<HBoxContainer>("%Stats");
		buttons = GetNode<HBoxContainer>("%Buttons");
		rest = GetNode<Button>("%RestButton");
		rest.Pressed += () => s.Rest();
		reroll = GetNode<Button>("%RerollButton");
		reroll.Pressed += () => s.Reroll();
	}

	public override void _Process(double delta)
	{
		Edge();
		Toast();
		Reward();
		dim.Visible = s.RunOpen || s.RewardOpen || s.PathOpen;
		runPanel.Visible = s.RunOpen;
		if (s.RunOpen && runBody.GetChildCount() == 0)
			BuildRunPanel();
		Tooltip();
	}

	void Edge()
	{
		var a = s.Fx.Edge is { } e ? s.Clock.Real - e.T0 : -1;
		var on = s.Fx.Edge is not null && a >= 0 && a <= s.Fx.Edge.Life;
		edge.Visible = on;
		if (on)
			edge.Modulate = Ui.A(s.Fx.Edge!.Col, 0.5f * (float)(1 - a / s.Fx.Edge.Life));
	}

	void Toast()
	{
		var status = s.Planning ? (s.Fight.Status, s.Run.Status) : (FightStatus.Playing, RunStatus.Fighting);
		toast.Visible = status.Item1 != FightStatus.Playing;
		if (status == shownStatus)
			return;
		shownStatus = status;
		if (status.Item1 == FightStatus.Playing)
			return;
		var won = status.Item1 == FightStatus.Won;
		toastTitle.Text = status.Item2 == RunStatus.Won ? "Partie gagnée" : won ? "Victoire" : "Défaite";
		toastTitle.Modulate = won ? Ui.Gold : Ui.Red;
		toastHint.Text = status.Item2 == RunStatus.Reward
			? $"PV {s.Fight.Hp} → {s.Run.Hp} · Espace"
			: $"Combat {s.TableauIndex + 1}/{s.TableauCount} · Espace · nouvelle partie";
		var style = (StyleBoxFlat)toast.GetThemeStylebox("panel").Duplicate();
		style.BorderColor = won ? Ui.Gold : Ui.Red;
		toast.AddThemeStyleboxOverride("panel", style);
		toast.PivotOffset = toast.Size / 2;
		toast.Scale = Vector2.One * 1.3f;
		CreateTween().TweenProperty(toast, "scale", Vector2.One, 0.25).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	// ---- The offers between two fights ----

	/// <summary>
	/// The panel between two fights: the offers after a win (with rest and reroll), then the doors to the next fight;
	/// both above the hero's current stats, bar and relics, so a pick is made knowing what it adds to.
	/// </summary>
	void Reward()
	{
		var open = s.RewardOpen || s.PathOpen;
		reward.Visible = open;
		if (!open)
		{
			builtFor = "";
			return;
		}
		var run = s.Run;
		var key = s.PathOpen ? $"path{run.FightIndex}" : $"offers{string.Join(",", run.Offers.Select(o => o.Id + o.Upgrade))}{run.Hp}";
		if (key == builtFor)
			return;
		builtFor = key;
		Clear(offers);
		Stats(run);
		if (s.PathOpen)
		{
			rewardTitle.Text = $"Combat {run.FightIndex + 1}/{run.FightCount}";
			var doors = run.Doors;
			for (var i = 0; i < doors.Count; i++)
			{
				var card = OfferScene.Instantiate<OfferCard>();
				offers.AddChild(card);
				card.Setup(i, doors[i], s.Content);
				var index = i;
				card.Pressed += () => s.ChooseDoor(index);
			}
			buttons.Visible = false;
		}
		else
		{
			rewardTitle.Text = run.RewardKind switch { "spell" => "Un sort", "relic" => "Une relique", _ => "Une amélioration" };
			for (var i = 0; i < run.Offers.Count; i++)
			{
				var card = OfferScene.Instantiate<OfferCard>();
				offers.AddChild(card);
				card.Setup(i, run.Offers[i]);
				var index = i;
				card.Pressed += () => s.Choose(index);
			}
			buttons.Visible = true;
			var heal = Math.Min(run.MaxHp - run.Hp, s.Fight.Rules.RestHeal);
			rest.Text = $"4  Repos  +{heal} PV";
			rest.Disabled = heal <= 0;
			reroll.Text = $"5  Relancer  -{run.RerollCost} PV";
			reroll.Disabled = !run.CanReroll;
		}
		reward.ResetSize();
		CallDeferred(MethodName.CentreReward);
	}

	/// <summary>Empties a container at once, so its size is measured without the old children.</summary>
	static void Clear(Node container)
	{
		foreach (var child in container.GetChildren())
		{
			container.RemoveChild(child);
			child.QueueFree();
		}
	}

	/// <summary>The hero as the run stands: HP, AP, MP, then the bar's emblems and the relics.</summary>
	void Stats(Run run)
	{
		Clear(stats);
		var l = run.Loadout;
		Stat($"PV {run.Hp}/{run.MaxHp}", Ui.Red, "hp");
		Stat($"PA {l.ActionPoints}", Ui.Gold, "ap");
		Stat($"PM {l.MovementPoints}", Ui.Blue, "mp");
		stats.AddChild(new Control { CustomMinimumSize = new Vector2(4, 0) });
		for (var i = 0; i < run.Bar.Count; i++)
			Icon(Ui.EmblemOf(run.Bar[i].Id), Ui.ZoneColour(run.Bar[i].Zones.FirstOrDefault() ?? ""), $"spell{i}");
		for (var i = 0; i < run.Relics.Count; i++)
			Icon("gem", Ui.ZoneColour(run.Relics[i].Zones.FirstOrDefault() ?? ""), $"relic{i}");

		void Stat(string text, Color colour, string tip)
		{
			var label = new Label { Text = text, ThemeTypeVariation = "Pixel", Modulate = colour, MouseFilter = MouseFilterEnum.Pass };
			label.SetMeta("tip", tip);
			stats.AddChild(label);
		}

		void Icon(string name, Color colour, string tip)
		{
			var icon = new TextureRect { Texture = Ui.Icon(name), Modulate = colour, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Pass };
			icon.SetMeta("tip", tip);
			stats.AddChild(icon);
		}
	}

	void CentreReward()
	{
		var size = reward.GetCombinedMinimumSize();
		reward.Size = size;
		reward.Position = new Vector2(MathF.Round((Ui.W - size.X) / 2), MathF.Round(Ui.BY + (Ui.N * Ui.C - size.Y) / 2));
	}

	// ---- The run panel: the rules in one place, built from the content ----

	public void Invalidate()
	{
		foreach (var child in runBody.GetChildren())
			child.QueueFree();
	}

	void BuildRunPanel()
	{
		var f = s.Fight;
		Title("La partie", "PixelBig");
		Gap();
		Line("Vide la barre des ennemis pour gagner. Chaque coup : {teal:Base} × {gold:Mult}.");
		Line("Les ennemis avancent puis frappent. {red:Rouge} : ce que coûte une case si tu finis ton tour dessus.");
		Gap();
		Title("Mots-clés", "Pixel", Ui.Gold);
		Grid(new[] { Keywords.Dos, Keywords.Chain, Keywords.Collision, Keywords.Explosion, Keywords.Fuse, Keywords.Sight, Keywords.Guard }
			.Select(k => (k, Keywords.Define(k, f.Rules))).ToArray());
		Gap();
		Title("Sorts", "Pixel", Ui.Teal);
		Grid(f.Bar.Select((sp, i) => ($"{i + 1} {sp.Name} · {sp.Cost} PA", SpellLine(sp))).ToArray());
		if (s.Run.Relics.Count > 0)
		{
			Gap();
			Title("Reliques", "Pixel", Ui.Gold);
			Grid(s.Run.Relics.Select(r => (r.Name, r.Text)).ToArray());
		}
		Gap();
		Title("Touches", "Pixel", Ui.Blue);
		Grid(
			("Espace", "fin du tour    Z  annuler le pas    R  rejouer le combat / relancer"),
			("Clic droit", "lâcher le sort    clic pendant un sort : passer"),
			("M", "musique    F11  plein écran    Tab  fermer"));
		runPanel.ResetSize();
		CallDeferred(MethodName.CentreRunPanel);
	}

	void CentreRunPanel()
	{
		var size = runPanel.GetCombinedMinimumSize();
		runPanel.Size = size;
		runPanel.Position = ((new Vector2(Ui.W, Ui.H) - size) / 2).Round();
	}

	void Title(string text, string variation, Color? colour = null)
	{
		var label = new Label { Text = text, ThemeTypeVariation = variation };
		if (colour is { } c)
			label.Modulate = c;
		runBody.AddChild(label);
	}

	void Line(string text) => runBody.AddChild(Rich(text));

	void Gap() => runBody.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });

	void Grid(params (string Key, string Text)[] lines)
	{
		var grid = new GridContainer { Columns = 2 };
		grid.AddThemeConstantOverride("h_separation", 10);
		grid.AddThemeConstantOverride("v_separation", 3);
		foreach (var (key, text) in lines)
		{
			grid.AddChild(new Label { Text = key, ThemeTypeVariation = "Pixel" });
			var rich = Rich(text);
			rich.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			grid.AddChild(rich);
		}
		runBody.AddChild(grid);
	}

	static RichTextLabel Rich(string text) => new()
	{
		BbcodeEnabled = true,
		Text = Ui.Rich(text),
		FitContent = true,
		AutowrapMode = TextServer.AutowrapMode.Off,
		ScrollActive = false,
		MouseFilter = MouseFilterEnum.Ignore,
	};

	/// <summary>A spell's line: its Base when it strikes, then its own text from the content.</summary>
	public static string SpellLine(SpellDef sp) => sp.Base > 0 ? $"{{teal:Base {sp.Base}}} · {sp.Text}" : sp.Text;

	// ---- One tooltip, beside the pointer ----

	void Tooltip()
	{
		var info = s.RunOpen || s.Busy ? null : s.HoverInfo();
		if (info is not { Count: > 0 } || s.Mouse is not { } mouse)
		{
			tooltip.Visible = false;
			tipKey = null;
			return;
		}
		var key = string.Join("\n", info);
		if (key != tipKey)
		{
			tipKey = key;
			tipTitle.Text = info[0];
			tipBody.Text = Ui.Rich(string.Join("\n", info.Skip(1)));
			tipBody.Visible = info.Count > 1;
			tooltip.ResetSize();
		}
		tooltip.Visible = true;
		var size = tooltip.GetCombinedMinimumSize();
		var x = mouse.X + 10;
		var y = mouse.Y + 10;
		if (x + size.X > Ui.W - 4)
			x = mouse.X - size.X - 6;
		if (y + size.Y > Ui.H - 4)
			y = mouse.Y - size.Y - 6;
		tooltip.Position = new Vector2(MathF.Round(x), MathF.Round(y));
	}
}
