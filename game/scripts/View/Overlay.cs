using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// What sits over everything, after the post-process (scenes/ui/overlay.tscn): the screen-edge flash, the end of a
/// fight, the offers between two fights, the run panel (Tab) and the one tooltip for whatever is under the pointer.
/// </summary>
sealed partial class Overlay : Control
{
	static readonly PackedScene OfferScene = GD.Load<PackedScene>("res://scenes/ui/offer_card.tscn");

	Control reward = null!;
	Label rewardTitle = null!;
	Control shown = null!;
	Control offers = null!, stats = null!, buttons = null!;
	Button rest = null!, reroll = null!;
	string builtFor = "";
	TextureRect edge = null!;
	PanelContainer toast = null!, runPanel = null!, tooltip = null!;
	Label toastTitle = null!, toastHint = null!, tipTitle = null!;
	RichTextLabel tipBody = null!, tipNote = null!;
	SpellPlate plate = null!;
	Control dim = null!;
	VBoxContainer runBody = null!;
	FightScreen s = null!;
	(FightStatus Fight, RunStatus Run) shownStatus = (FightStatus.Playing, RunStatus.Fighting);
	string? tipKey;

	/// <summary>The screen whose cards were last dealt: a new one deals again, a rebuild of the same one (a purchase) doesn't.</summary>
	string dealtFor = "";

	/// <summary>Laid out this frame, played the next: a deal, the panel opening, the run panel opening.</summary>
	bool dealNext, openNext, runNext;
	bool rewardShown, closing, runShown;
	float dimA;

	/// <summary>The relics on the panel's stats row: those an offer under the pointer doesn't echo dim.</summary>
	readonly List<Control> relicIcons = [];

	/// <summary>Cards out of their container: taken or leaving, over the panels.</summary>
	Control ghosts = null!;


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
		reward = GetNode<Control>("%Reward");
		rewardTitle = GetNode<Label>("%RewardTitle");
		rewardTitle.Visible = false;
		// What a pack or a replacement is about: the opened pack's plate, the plate being placed; its name on hover.
		shown = new Control { CustomMinimumSize = new Vector2(160, SpellPlate.PlateSize.Y), MouseFilter = MouseFilterEnum.Pass };
		rewardTitle.AddSibling(shown);
		offers = GetNode<Control>("%Offers");
		stats = GetNode<HBoxContainer>("%Stats");
		buttons = GetNode<VBoxContainer>("%Services");
		rest = GetNode<Button>("%RestButton");
		rest.Pressed += () => s.Rest();
		reroll = GetNode<Button>("%RerollButton");
		reroll.Pressed += () => s.Reroll();
		shelves = GetNode<Control>("%Shelves");
		// A spell's sheet: its plate under the name and the glance line, then one line where no code says it.
		var column = tipBody.GetParent();
		plate = new SpellPlate { Visible = false };
		column.AddChild(plate);
		tipNote = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.Off, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
		column.AddChild(tipNote);
		ghosts = new Control { MouseFilter = MouseFilterEnum.Ignore };
		AddChild(ghosts);
		MoveChild(ghosts, tooltip.GetIndex());
	}

	/// <summary>The antechamber's stone shelves, under the offers.</summary>
	Control shelves = null!;

	public override void _Process(double delta)
	{
		Edge();
		Toast();
		Reward();
		for (var i = 0; i < relicIcons.Count; i++)
			relicIcons[i].SelfModulate = Ui.A(Colors.White, s.Hud.RelicEchoed(i) == false ? 0.3f : 1);
		// Only the run panel dims the screen: between fights the arena is away instead, and the build stays in sight.
		var dimmed = s.RunOpen;
		dimA += ((dimmed ? 1 : 0) - dimA) * Math.Min(1, 16 * (float)delta);
		dim.Visible = dimA > 0.01f;
		dim.Modulate = Ui.A(Colors.White, dimA);
		RunPanel();
		Tooltip();
	}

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
			s.Flow.PanelIn(runPanel);
		}
		if (runBody.GetChildCount() == 0)
			BuildRunPanel();
		if (!runShown)
		{
			runShown = runNext = true;
			runPanel.Modulate = Colors.Transparent;
		}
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
		if (won && status.Item2 is RunStatus.Reward or RunStatus.Shop)
		{
			Victory();
			return;
		}
		toastHint.Visible = true;
		Centre(toast);
		toastTitle.Text = status.Item2 == RunStatus.Won ? "Partie gagnée" : won ? "Victoire" : "Défaite";
		toastTitle.Modulate = won ? Ui.Gold : Ui.Red;
		toastHint.Text = status.Item2 == RunStatus.Reward
			? $"+{s.Run.LastGold} or{(s.Run.LastClean ? " · sans dégât" : "")} · PV {s.Fight.Hp} → {s.Run.Hp} · Espace"
			: $"Combat {s.TableauIndex + 1}/{s.TableauCount} · Espace · nouvelle partie";
		var style = (StyleBoxFlat)toast.GetThemeStylebox("panel").Duplicate();
		style.BorderColor = won ? Ui.Gold : Ui.Red;
		toast.AddThemeStyleboxOverride("panel", style);
		s.Flow.Stamp(toast);
	}

	/// <summary>A fight won mid-run: one word, the gains as tokens flying to the purse, then the loot on its own.</summary>
	void Victory()
	{
		toastTitle.Text = "Victoire";
		toastTitle.Modulate = Ui.Gold;
		toastHint.Visible = false;
		var style = (StyleBoxFlat)toast.GetThemeStylebox("panel").Duplicate();
		style.BorderColor = Ui.Gold;
		toast.AddThemeStyleboxOverride("panel", style);
		Centre(toast);
		var shop = s.Content.Shop;
		var gains = new List<int> { shop.GoldPerFight };
		if (s.Run.LastClean)
			gains.Add(shop.GoldClean);
		var hero = Ui.CellCentre(s.Fight.Hero.X, s.Fight.Hero.Y);
		var tokens = gains.Select((g, i) => Token(g, hero + new Vector2((i - (gains.Count - 1) / 2f) * 30, -44))).ToList();
		s.BeginVictory();
		s.Flow.Victory(toast, s.HeroStandIn, s.Hud.VictoryPieces(), tokens, s.Hud.PurseCentre, s.GoldLanded, s.VictoryDone);
	}

	/// <summary>Sizes a panel to its content and centres it over the board.</summary>
	static void Centre(Control panel)
	{
		panel.ResetSize();
		panel.Size = panel.GetCombinedMinimumSize();
		var board = new Vector2(Ui.BX + Ui.N * Ui.C / 2f, Ui.BY + Ui.N * Ui.C / 2f);
		panel.Position = (board - panel.Size / 2).Round();
	}

	/// <summary>A gain of victory: a coin and its amount, centred on <paramref name="at"/>, on the ghost layer.</summary>
	Control Token(int amount, Vector2 at)
	{
		var token = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		token.AddThemeConstantOverride("separation", 2);
		token.AddChild(new Bit { Glyph = "coin", Colour = Ui.Gold, CustomMinimumSize = new Vector2(8, 12), MouseFilter = MouseFilterEnum.Ignore });
		token.AddChild(new Label { Text = $"+{amount}", ThemeTypeVariation = "Pixel", Modulate = Ui.Gold, MouseFilter = MouseFilterEnum.Ignore });
		ghosts.AddChild(token);
		token.ResetSize();
		token.Size = token.GetCombinedMinimumSize();
		token.Position = (at - token.Size / 2).Round();
		return token;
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
		if (!open)
		{
			if (rewardShown)
				Close();
			reward.Visible = closing;
			return;
		}
		reward.Visible = true;
		if (!rewardShown)
		{
			rewardShown = openNext = true;
			closing = false;
			reward.Modulate = Colors.Transparent;
		}
		var run = s.Run;
		var key = $"{run.Status}{run.FightIndex}{s.Pending}";
		if (key == builtFor)
		{
			Arrive();
			return;
		}
		builtFor = key;
		var screen = $"{key}{run.RerollCost}";
		if (screen != dealtFor)
		{
			dealtFor = screen;
			dealNext = true;
			s.Flow.Leave(Ghosts(offers.GetChildren().OfType<Control>()));
			offers.Modulate = Colors.Transparent;
		}
		Clear(offers);
		Stats(run);
		buttons.Visible = !s.PathOpen;
		// Only a pack and a replacement say what they are, in the right column; the shop's services stand there.
		Shown(run);
		stats.Visible = false;
		rest.Visible = reroll.Visible = run.Status == RunStatus.Shop && s.Pending is null;
		if (s.PathOpen)
			Doors(run);
		else if (s.Pending is { } p)
			Replaced(run, p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index]);
		else if (run.Status == RunStatus.Shop)
			Shop(run);
		else
			Loot(run);
		s.PulseSlot(NewSpellSlot(run));
		CallDeferred(MethodName.Lay);
	}

	/// <summary>The frame after a build, once laid out: the panel opens, the cards are dealt.</summary>
	void Arrive()
	{
		if (openNext)
		{
			openNext = false;
			s.Flow.PanelIn(reward);
		}
		if (dealNext)
		{
			dealNext = false;
			offers.Modulate = Colors.White;
			s.Flow.Deal(offers.GetChildren().OfType<Control>().ToList());
		}
	}

	/// <summary>The offers close: the cards left leave, the panel goes.</summary>
	void Close()
	{
		rewardShown = openNext = dealNext = false;
		s.PulseSlot(-1);
		builtFor = dealtFor = "";
		offers.Modulate = Colors.White;
		s.Flow.Leave(Ghosts(offers.GetChildren().OfType<Control>()));
		closing = true;
		s.Flow.PanelOut(reward, () =>
		{
			if (!rewardShown)
				closing = false;
		});
	}

	/// <summary>Takes cards out of their container onto the ghost layer, where they stay put, inert, for an exit.</summary>
	List<Control> Ghosts(IEnumerable<Control> cards)
	{
		var list = cards.ToList();
		foreach (var card in list)
		{
			card.Reparent(ghosts);
			card.MouseFilter = MouseFilterEnum.Ignore;
			card.RemoveMeta("tip");
			if (card is BaseButton button)
				button.Disabled = true;
		}
		return list;
	}

	/// <summary>
	/// The card the player takes (its index as on screen: an offer, a shop card, the pack, the pact, a door, a slot to
	/// replace) flies to <paramref name="to"/>; call before the core changes, while the card is still on screen.
	/// </summary>
	public void Take(int index, Vector2? to)
	{
		if (offers.GetChildren().OfType<OfferCard>().FirstOrDefault(c => c.Index == index) is not { } card)
			return;
		var rest = card.Modulate;
		Ghosts([card]);
		card.Modulate = rest;
		s.Flow.Pick(card, to);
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
		for (var i = 0; i < run.Doors.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Doors[i], s.Content);
			lastCard.Pressed += () => s.ChooseDoor(index);
		}
	}

	void Loot(Run run)
	{
		for (var i = 0; i < run.Offers.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Offers[i], rangeBonus: run.Loadout.RangeBonus);
			lastCard.Pressed += () => s.Choose(index);
		}
	}

	void Shop(Run run)
	{
		for (var i = 0; i < run.Cards.Count; i++)
		{
			if (run.Cards[i] is not { } offer)
				continue;
			var index = i;
			Card(ShopHeight).Setup(i, offer, run.CanBuy(i), run.Loadout.RangeBonus);
			lastCard.Pressed += () => s.Choose(index);
		}
		if (run.Pack is { } pack)
		{
			Card(ShopHeight).Setup(run.Cards.Count, pack, run.CanOpenPack);
			lastCard.Pressed += () => s.Choose(run.Cards.Count);
		}
		if (run.Pact is { } pact)
		{
			Card(ShopHeight).Setup(run.Cards.Count + 1, pact, run.CanTakePact);
			lastCard.Pressed += () => s.Choose(run.Cards.Count + 1);
		}
		var heal = Math.Min(run.MaxHp - run.Hp, run.ShopRules.RestHeal);
		rest.Disabled = !run.CanRest;
		Face(rest, Glyph("heart", Ui.Red), Text($"+{heal}", Ui.Red), Space(), Glyph("coin", Ui.Gold), Text(run.ShopRules.RestPrice.ToString(), Ui.Gold));
		reroll.Disabled = !run.CanReroll;
		Face(reroll, Glyph("die", Ui.Text), Space(), Glyph("coin", Ui.Gold), Text(run.RerollCost.ToString(), Ui.Gold), Space(), KeyChip("R"));
	}

	// ---- A button's face: icons and key chips, no sentence ----

	static void Face(Button button, params Control[] parts)
	{
		button.Text = "";
		if (button.GetNodeOrNull("Face") is { } old)
		{
			button.RemoveChild(old);
			old.QueueFree();
		}
		var face = new HBoxContainer { Name = "Face", MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
		face.AddThemeConstantOverride("separation", 3);
		face.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		face.Modulate = button.Disabled ? Ui.A(Colors.White, 0.4f) : Colors.White;
		foreach (var part in parts)
			face.AddChild(part);
		button.AddChild(face);
	}

	static Bit Glyph(string glyph, Color colour) =>
		new() { Glyph = glyph, Colour = colour, CustomMinimumSize = new Vector2(Ui.GlyphSize(glyph).X, 12), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };

	static Label Text(string text, Color colour) =>
		new() { Text = text, ThemeTypeVariation = "Pixel", Modulate = colour, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };

	static Control Space() => new() { CustomMinimumSize = new Vector2(4, 0), MouseFilter = MouseFilterEnum.Ignore };

	/// <summary>A key's chip: its name in a thin frame.</summary>
	static Control KeyChip(string key)
	{
		var chip = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
		chip.AddThemeStyleboxOverride("panel", new StyleBoxFlat
		{
			BgColor = Colors.Transparent,
			BorderColor = Ui.Dim,
			BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
			ContentMarginLeft = 3, ContentMarginRight = 3, ContentMarginTop = 0, ContentMarginBottom = 0,
		});
		chip.AddChild(new Label { Text = key.ToUpperInvariant(), ThemeTypeVariation = "PixelDim", MouseFilter = MouseFilterEnum.Ignore });
		return chip;
	}

	/// <summary>The right column's plate: the pack opened, or what a full bar is to make room for; none otherwise.</summary>
	void Shown(Run run)
	{
		Clear(shown);
		shown.RemoveMeta("tip");
		var at = new Vector2(MathF.Round((160 - SpellPlate.PlateSize.X) / 2), 0);
		if (s.PathOpen)
		{
			shown.Visible = false;
			return;
		}
		if (s.Pending is { } p)
		{
			var offer = p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index];
			if (offer.Spell is { } spell)
				Plate<SpellPlate>(at).Setup(offer.Upgrade is { } upgrade ? Run.Upgraded(spell, upgrade) : spell, offer.Upgrade is null ? null : spell, run.Loadout.RangeBonus);
			else
				Plate<RelicPlate>(at).Setup(offer.Relic!);
			shown.SetMeta("tip", "placing");
		}
		else if (run.Status == RunStatus.Pack && run.OpenedPack is { } pack)
		{
			Plate<RelicPlate>(at).SetupPack(pack);
			shown.SetMeta("tip", "opened");
		}
		shown.Visible = shown.GetChildCount() > 0;
	}

	T Plate<T>(Vector2 at) where T : Control, new()
	{
		var plate = new T { MouseFilter = MouseFilterEnum.Ignore, Position = at };
		shown.AddChild(plate);
		return plate;
	}

	/// <summary>The bar is full: what the pending pick replaces.</summary>
	void Replaced(Run run, Offer offer)
	{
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
			Card().Setup(i, run.Bar[i], run.Loadout.RangeBonus);
			lastCard.Pressed += () => s.Replace(index);
		}
	}

	OfferCard lastCard = null!;

	/// <summary>The shop's plates are shorter: its two rows breathe under the lamp and over the bottom bar.</summary>
	const float ShopHeight = 100;

	OfferCard Card(float height = 0)
	{
		var card = lastCard = OfferScene.Instantiate<OfferCard>();
		offers.AddChild(card);
		if (height > 0)
			card.Height = height;
		card.MouseEntered += () => s.Flow.Hover(card, true);
		card.MouseExited += () => s.Flow.Hover(card, false);
		return card;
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
		relicIcons.Clear();
		stats.AddChild(new Bit { Glyph = "coin", Colour = Ui.Gold, CustomMinimumSize = new Vector2(8, 12), MouseFilter = MouseFilterEnum.Ignore });
		Stat(run.Gold.ToString(), Ui.Gold, "gold");
		if (run.Relics.Count > 0)
			stats.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
		for (var i = 0; i < run.Relics.Count; i++)
			Icon(Ui.RelicIcon(run.Relics[i]), Ui.ZoneColour(run.Relics[i].Zones.FirstOrDefault() ?? ""), $"relic{i}");

		void Stat(string text, Color colour, string tip)
		{
			var label = new Label { Text = text, ThemeTypeVariation = "Pixel", Modulate = colour, MouseFilter = MouseFilterEnum.Pass };
			label.SetMeta("tip", tip);
			stats.AddChild(label);
		}

		void Icon(Texture2D texture, Color colour, string tip)
		{
			var icon = new TextureRect { Texture = texture, Modulate = colour, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Pass };
			icon.SetMeta("tip", tip);
			stats.AddChild(icon);
			relicIcons.Add(icon);
		}
	}

	/// <summary>
	/// The offers on the antechamber's shelves, centred on the screen: one row (doors on their sill), or the shop's
	/// three cards over its pack and pact. A shop card bought leaves its place empty.
	/// </summary>
	void Lay()
	{
		Clear(shelves);
		var cards = offers.GetChildren().OfType<OfferCard>().ToList();
		var run = s.Run;
		if (s.PathOpen)
		{
			Row(cards, cards.Count, 236, 30, c => cards.IndexOf(c));
			return;
		}
		var split = run.Status == RunStatus.Shop && s.Pending is null ? run.Cards.Count : cards.Count > 3 ? 3 : cards.Count;
		var top = cards.Where(c => c.Index < split).ToList();
		var under = cards.Where(c => c.Index >= split).ToList();
		if (under.Count == 0 && run.Status != RunStatus.Shop)
		{
			Row(top, top.Count, 218, 14, c => top.IndexOf(c));
			return;
		}
		var shop = run.Status == RunStatus.Shop && s.Pending is null;
		Row(top, split, shop ? 140 : 150, 14, c => c.Index);
		Row(under, under.Count, shop ? 280 : 290, 14, c => under.IndexOf(c));
	}

	/// <summary>A shelf of <paramref name="slots"/> places with its top at <paramref name="foot"/>, and the cards in them.</summary>
	void Row(List<OfferCard> cards, int slots, float foot, float gap, Func<OfferCard, int> slot)
	{
		if (slots == 0)
			return;
		var size = SpellPlate.PlateSize;
		var row = slots * size.X + gap * (slots - 1);
		var x = MathF.Round((Ui.W - row) / 2);
		shelves.AddChild(new Shelf { Position = new Vector2(x - 12, foot), Size = new Vector2(row + 24, Shelf.Height) });
		foreach (var card in cards)
		{
			card.Size = card.GetCombinedMinimumSize();
			card.Position = new Vector2(x + slot(card) * (size.X + gap), foot - card.Height);
		}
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
		// Two columns, so the whole panel fits the screen even with a full build: the rules, keywords and keys, then
		// the build.
		var columns = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		columns.AddThemeConstantOverride("separation", 16);
		runBody.AddChild(columns);
		var left = Column(columns);
		var right = Column(columns);
		into = left;
		Line("Vide la barre des ennemis pour gagner. Chaque coup : {teal:Base} × {gold:Mult du tour}.");
		Line("Les ennemis avancent puis frappent. {red:Rouge} : ce que coûte une case si tu finis ton tour dessus.");
		Gap();
		Title("Mots-clés", "Pixel", Ui.Gold);
		Grid(new[] { Keywords.Chain, Keywords.Dos, Keywords.Turn, Keywords.Collision, Keywords.Explosion, Keywords.Fuse, Keywords.Sight, Keywords.Guard, Keywords.Fury }
			.Select(k => (k, Keywords.Define(k, f.Rules))).ToArray());
		into = right;
		Title("Sorts", "Pixel", Ui.Teal);
		Grid(s.Bar.Select((sp, i) => ($"{i + 1} {sp.Name} · {sp.Cost} PA", $"{Ui.Reach(sp)} · {SpellLine(sp)}")).ToArray());
		if (s.Run.Relics.Count > 0)
		{
			Gap();
			Title("Reliques", "Pixel", Ui.Gold);
			Grid(s.Run.Relics.Select(r => (r.Name, r.Text)).ToArray());
		}
		into = left;
		Gap();
		Title("Touches", "Pixel", Ui.Blue);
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
		runPanel.Position = ((new Vector2(Ui.W, Ui.H) - size) / 2).Round();
	}

	/// <summary>Where the run panel's lines go: its body, or one of its columns.</summary>
	Container into = null!;

	static VBoxContainer Column(Container parent)
	{
		var column = new VBoxContainer { CustomMinimumSize = new Vector2(292, 0), MouseFilter = MouseFilterEnum.Ignore };
		column.AddThemeConstantOverride("separation", 3);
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
		grid.AddThemeConstantOverride("v_separation", 3);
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
			// The title is a plain label: its tags go, the first one's colour stays.
			var (title, colour) = Ui.Plain(info[0]);
			tipTitle.Text = title;
			tipTitle.Modulate = colour ?? Colors.White;
			var spell = s.HoverSpell;
			plate.Visible = spell is not null;
			if (spell is { } sp)
				plate.Setup(sp.Spell, sp.Was, sp.RangeBonus);
			// With a plate, the body is the glance line and what follows goes under the plate.
			var body = spell is null ? info.Skip(1) : info.Skip(1).Take(1);
			var note = spell is null ? [] : info.Skip(2).ToList();
			tipBody.Text = Ui.Rich(string.Join("\n", body));
			tipBody.Visible = body.Any();
			tipNote.Text = Ui.Rich(string.Join("\n", note));
			tipNote.Visible = note.Count > 0;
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
