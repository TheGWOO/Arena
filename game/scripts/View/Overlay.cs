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
	Button rest = null!, reroll = null!, skip = null!;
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
		skip = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 24), SizeFlagsHorizontal = SizeFlags.ExpandFill };
		skip.Pressed += () => s.SkipOrCancel();
		buttons.AddChild(skip);
	}

	public override void _Process(double delta)
	{
		Edge();
		Toast();
		Reward();
		dim.Visible = s.RunOpen || s.RewardOpen || s.PathOpen;
		// Between fights the spell bar stays in sight, under the dim's edge.
		dim.OffsetBottom = s.RunOpen ? 0 : 300 - Ui.H;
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
			? $"+{s.Run.LastGold} or{(s.Run.LastClean ? " · sans dégât" : "")} · PV {s.Fight.Hp} → {s.Run.Hp} · Espace"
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
	/// The panel between two fights: the free loot after a win, the shop, an open pack, the slot a pick replaces, then
	/// the doors to the next fight; all above the hero's current stats, bar and relics, so a pick is made knowing what
	/// it adds to.
	/// </summary>
	void Reward()
	{
		var open = s.RewardOpen || s.PathOpen;
		reward.Visible = open;
		if (!open)
		{
			if (builtFor != "")
				s.PulseSlot(-1);
			builtFor = "";
			return;
		}
		var run = s.Run;
		var key = $"{run.Status}{run.FightIndex}{s.Pending}";
		if (key == builtFor)
			return;
		builtFor = key;
		Clear(offers);
		Stats(run);
		buttons.Visible = !s.PathOpen;
		rest.Visible = reroll.Visible = run.Status == RunStatus.Shop && s.Pending is null;
		skip.Text = s.Pending is not null ? "Annuler · Échap" : run.Status == RunStatus.Shop ? "Partir · Espace" : "Passer · Espace";
		if (s.PathOpen)
			Doors(run);
		else if (s.Pending is { } p)
			Replaced(run, p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index]);
		else if (run.Status == RunStatus.Shop)
			Shop(run);
		else
			Loot(run);
		s.PulseSlot(NewSpellSlot(run));
		reward.ResetSize();
		CallDeferred(MethodName.CentreReward);
	}

	/// <summary>The bar slot a spell on offer would fill, or -1: none on offer, or the bar is full.</summary>
	int NewSpellSlot(Run run)
	{
		if (s.PathOpen || s.Pending is not null || run.Bar.Count >= s.Content.Rules.MaxSpells)
			return -1;
		var shown = run.Status == RunStatus.Shop ? run.Cards.Where(c => c is not null).Select(c => c!) : run.Offers;
		return shown.Any(o => o.IsSpell) ? run.Bar.Count : -1;
	}

	void Doors(Run run)
	{
		rewardTitle.Text = $"Combat {run.FightIndex + 1}/{run.FightCount}";
		for (var i = 0; i < run.Doors.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Doors[i], s.Content);
			lastCard.Pressed += () => s.ChooseDoor(index);
		}
	}

	void Loot(Run run)
	{
		rewardTitle.Text = run.Status == RunStatus.Pack ? run.OpenedPack?.Name ?? "Paquet" : "Butin";
		for (var i = 0; i < run.Offers.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Offers[i]);
			lastCard.Pressed += () => s.Choose(index);
		}
	}

	void Shop(Run run)
	{
		rewardTitle.Text = "Boutique";
		for (var i = 0; i < run.Cards.Count; i++)
		{
			if (run.Cards[i] is not { } offer)
				continue;
			var index = i;
			Card().Setup(i, offer, run.CanBuy(i));
			lastCard.Pressed += () => s.Choose(index);
		}
		if (run.Pack is { } pack)
		{
			Card().Setup(run.Cards.Count, pack, run.CanOpenPack);
			lastCard.Pressed += () => s.Choose(run.Cards.Count);
		}
		if (run.Pact is { } pact)
		{
			Card().Setup(run.Cards.Count + 1, pact, run.CanTakePact);
			lastCard.Pressed += () => s.Choose(run.Cards.Count + 1);
		}
		var heal = Math.Min(run.MaxHp - run.Hp, run.ShopRules.RestHeal);
		rest.Text = $"Repos +{heal} PV · {run.ShopRules.RestPrice} or";
		rest.Disabled = !run.CanRest;
		reroll.Text = $"R  Relancer · {run.RerollCost} or";
		reroll.Disabled = !run.CanReroll;
	}

	/// <summary>The bar is full: what the pending pick replaces.</summary>
	void Replaced(Run run, Offer offer)
	{
		rewardTitle.Text = $"{offer.Name} remplace…";
		if (offer.IsRelic)
		{
			for (var i = 0; i < run.Relics.Count; i++)
			{
				var index = i;
				Card().Setup(i, run.Relics[i]);
				lastCard.Pressed += () => s.Replace(index);
			}
			return;
		}
		for (var i = 0; i < run.Bar.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Bar[i]);
			lastCard.Pressed += () => s.Replace(index);
		}
	}

	OfferCard lastCard = null!;

	OfferCard Card()
	{
		lastCard = OfferScene.Instantiate<OfferCard>();
		offers.AddChild(lastCard);
		return lastCard;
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
		stats.AddChild(new Bit { Glyph = "coin", Colour = Ui.Gold, CustomMinimumSize = new Vector2(8, 12), MouseFilter = MouseFilterEnum.Ignore });
		Stat(run.Gold.ToString(), Ui.Gold, "gold");
		if (run.Relics.Count > 0)
			stats.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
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
		reward.Position = new Vector2(MathF.Round((Ui.W - size.X) / 2), MathF.Round(Math.Max(4, (300 - size.Y) / 2)));
	}

	// ---- The run panel: the rules in one place, built from the content ----

	public void Invalidate()
	{
		builtFor = "";
		foreach (var child in runBody.GetChildren())
			child.QueueFree();
	}

	void BuildRunPanel()
	{
		var f = s.Fight;
		Title("La partie", "PixelBig");
		Gap();
		Line("Vide la barre des ennemis pour gagner. Chaque coup : {teal:Base} × {gold:Mult du tour}.");
		Line("Les ennemis avancent puis frappent. {red:Rouge} : ce que coûte une case si tu finis ton tour dessus.");
		Gap();
		Title("Mots-clés", "Pixel", Ui.Gold);
		Grid(new[] { Keywords.Chain, Keywords.Dos, Keywords.Turn, Keywords.Collision, Keywords.Explosion, Keywords.Fuse, Keywords.Sight, Keywords.Guard, Keywords.Fury }
			.Select(k => (k, Keywords.Define(k, f.Rules))).ToArray());
		Gap();
		Title("Sorts", "Pixel", Ui.Teal);
		Grid(f.Bar.Select((sp, i) => ($"{i + 1} {sp.Name} · {sp.Cost} PA", $"{Ui.Reach(sp)} · {SpellLine(sp)}")).ToArray());
		if (s.Run.Relics.Count > 0)
		{
			Gap();
			Title("Reliques", "Pixel", Ui.Gold);
			Grid(s.Run.Relics.Select(r => (r.Name, r.Text)).ToArray());
		}
		Gap();
		Title("Touches", "Pixel", Ui.Blue);
		Grid(
			("Espace", "fin du tour    Z  annuler le pas    R  rejouer le combat / relancer la boutique"),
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
