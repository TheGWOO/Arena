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
	Control shown = null!;
	Control offers = null!, buttons = null!;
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

	/// <summary>Cards out of their container: taken or leaving, over the panels.</summary>
	Control ghosts = null!;


	public FightScreen Screen { get => s; set => s = value; }

	/// <summary>The rarity's moment around the cards dealt (the flow plays it).</summary>
	public RarityFx Rarity { get; } = new();

	/// <summary>Dev (<c>--tiers 0,1,2,3</c>): the tier each card on screen wears, by its key, whatever it is.</summary>
	public static int[]? ForcedTiers { get; set; }

	public override void _Ready()
	{
		edge = GetNode<TextureRect>("%Edge");
		toast = GetNode<PanelContainer>("%Toast");
		toastTitle = GetNode<Label>("%ToastTitle");
		toastHint = GetNode<Label>("%ToastHint");
		dim = GetNode<Control>("%Dim");
		runPanel = GetNode<PanelContainer>("%RunPanel");
		// The offers lie under the run panel and its veil: Tab over the shop reads the run, not the shelves.
		MoveChild(GetNode("Reward"), dim.GetIndex());
		runBody = GetNode<VBoxContainer>("%RunBody");
		tooltip = GetNode<PanelContainer>("%Tooltip");
		tipTitle = GetNode<Label>("%TipTitle");
		tipBody = GetNode<RichTextLabel>("%TipBody");
		reward = GetNode<Control>("%Reward");
		offers = GetNode<Control>("%Offers");
		buttons = GetNode<VBoxContainer>("%Services");
		// What a pack or a replacement is about: the opened pack's plate, the plate being placed; its name on hover.
		shown = new Control { CustomMinimumSize = new Vector2(160, Fx.Plate.PlateSize.Y), MouseFilter = MouseFilterEnum.Pass };
		buttons.AddChild(shown);
		buttons.MoveChild(shown, 0);
		rest = GetNode<Button>("%RestButton");
		rest.Pressed += () => s.Rest();
		reroll = GetNode<Button>("%RerollButton");
		reroll.Pressed += () => s.Reroll();
		shelves = GetNode<Control>("%Shelves");
		// The rarity's moment: its light under the cards, over the shelves; its sparks over the cards.
		Rarity.Offers = offers;
		reward.AddChild(Rarity);
		reward.MoveChild(Rarity, offers.GetIndex());
		reward.AddChild(Rarity.Front);
		reward.MoveChild(Rarity.Front, offers.GetIndex() + 1);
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
		// Only the run panel dims the screen: between fights the arena is away instead, and the build stays in sight.
		var dimmed = s.RunOpen;
		dimA += ((dimmed ? 1 : 0) - dimA) * Math.Min(1, 16 * (float)delta);
		dim.Visible = dimA > 0.01f;
		dim.Modulate = Ui.A(Colors.White, dimA);
		RunPanel();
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

	/// <summary>
	/// The run's end card freezes the fight under it (its process disabled): the toast goes, so the card is alone; it
	/// comes back by itself (each frame) if the fight goes on, as in the endless climb.
	/// </summary>
	public override void _Notification(int what)
	{
		if (what == NotificationDisabled && toast is not null)
			toast.Visible = false;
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
			: $"Combat {s.TableauIndex + 1}/{s.TableauCount} · Espace";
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
}
