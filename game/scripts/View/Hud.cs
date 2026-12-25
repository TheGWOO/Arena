using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>The hand stands beside the arena, then folds into a single row to leave the shelves clear.</summary>
sealed partial class Hud : Control
{
	static readonly PackedScene CardScene = GD.Load<PackedScene>("res://scenes/ui/spell_card.tscn");
	static readonly PackedScene RowScene = GD.Load<PackedScene>("res://scenes/ui/queue_row.tscn");

	readonly List<SpellCard> cards = [];
	readonly List<QueueRow> rows = [];
	FightScreen s = null!;

	/// <summary>The slot the overlay makes pulse (a new spell's), unless an offer under the pointer shows its own.</summary>
	int pulse = -1;

	/// <summary>Between fights, the offer under the pointer: the build it would make, and what in the build it echoes.</summary>
	Loadout? next;
	Arena.Core.Runs.BuildEcho? echo;

	public FightScreen Screen { get => s; set => s = value; }

	Label turn = null!, gold = null!, poolValue = null!, incoming = null!;
	Pips par = null!;
	Control turns = null!;
	Bit fury = null!, incomingIcon = null!;
	GoalBar pool = null!;
	HeroStats stats = null!;
	TextureRect portrait = null!;

	/// <summary>The hero's trait, a medallion on the portrait's corner (a relic built in).</summary>
	Control trait = null!;
	Texture2D? traitEmblem;
	Control slots = null!;
	VBoxContainer queue = null!;
	GridContainer relics = null!;
	Button end = null!, undo = null!, run = null!;
	Control side = null!, score = null!;
	Climb climb = null!;
	Control challenge = null!;
	(Challenge Goal, bool Met) feat;
	bool? folded;
	bool spent;
	int relicCount;
	(long Mult, long Total, string Cause) displayed = (1, 0, "");


	/// <summary>The fight's own pieces, which leave between two fights: the enemies' HP bar, the queue, the turn's count.</summary>
	public Control GoalPiece => GetNode<Control>("%Goal");
	public Control QueuePanel => GetNode<Control>("QueuePanel");
	public IReadOnlyList<Control> TurnParts => [turns];

	internal static Font Display => Ui.Display;
	internal static readonly Font Detail = new SystemFont { FontNames = ["Segoe UI", "Arial"], FontWeight = 600 };

	internal static void Caption(CanvasItem g, string value, float x, float y, int size, Color ink,
		HorizontalAlignment align = HorizontalAlignment.Center) =>
		Ui.Write(g, value, x, y, size, ink, align: align, typeface: Detail);

	internal static readonly Color Ink = new("210f20"), Paper = new("ffebb6"), Amber = new("ffb336"),
		Mint = new("6ee2b6"), Hot = new("ff584b"), Line = new("593043"), Quiet = new("c49d94");

	public override void _Ready()
	{
		turns = GetNode<Control>("TurnPanel");
		turn = GetNode<Label>("%Turn");
		par = GetNode<Pips>("%ParPips");
		fury = GetNode<Bit>("%Fury");
		gold = GetNode<Label>("%Gold");
		run = GetNode<Button>("%RunButton");
		relics = GetNode<GridContainer>("%Relics");
		queue = GetNode<VBoxContainer>("%Queue");
		incoming = GetNode<Label>("%Incoming");
		incomingIcon = GetNode<Bit>("%IncomingIcon");
		incomingIcon.Zoom = 2;
		pool = GetNode<GoalBar>("%Pool");
		poolValue = GetNode<Label>("%PoolValue");
		portrait = GetNode<TextureRect>("%Portrait");
		portrait.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		var portraitBox = portrait.GetParent<Control>();
		trait = new Control
		{
			Size = new Vector2(20, 20),
			MouseFilter = MouseFilterEnum.Stop,
			Visible = false,
		};
		trait.SetMeta("tip", "trait");
		trait.Draw += () =>
		{
			// the hero's mint rim: the trait is the hero's own, not a relic found
			if (traitUntil > s.Clock.Now)
				trait.DrawCircle(new Vector2(10, 10), 12, Paper);
			trait.DrawCircle(new Vector2(10, 10), 10, Mint);
			trait.DrawCircle(new Vector2(10, 10), 9, Ui.Panel2);
			if (traitEmblem is not null)
				trait.DrawTexture(traitEmblem, new Vector2(1, 1));
		};
		portraitBox.AddSibling(trait);
		stats = GetNode<HeroStats>("%Stats");
		slots = GetNode<Control>("%Slots");
		end = GetNode<Button>("%EndButton");
		undo = GetNode<Button>("%UndoButton");

		side = GetNode<Control>("Sidebar");
		climb = new Climb();
		climb.SetMeta("tip", "climb");
		AddChild(climb);
		challenge = new Control { Position = new Vector2(550, 235), Size = new Vector2(86, 43) };
		challenge.SetMeta("tip", "challenge");
		challenge.Draw += DrawChallenge;
		AddChild(challenge);
		score = new Control { Position = new Vector2(550, 282), Size = new Vector2(86, 71) };
		score.SetMeta("tip", "total");
		score.Draw += DrawScore;
		AddChild(score);
		PaintControls();

		end.Pressed += () => s.OnEndButton();
		undo.Pressed += () => s.Undo();
		run.Pressed += () => s.ToggleRunPanel();
	}

	/// <summary>The screen supplies its catalogue after the HUD enters the tree.</summary>
	void MakeSlots(int count)
	{
		for (var i = 0; i < count; i++)
		{
			var card = CardScene.Instantiate<SpellCard>();
			slots.AddChild(card);
			var slot = i;
			card.Pressed += () => s.OnSlot(slot);
			cards.Add(card);
		}
	}

	/// <summary>Fills the bar's slots with a fight's spells (the rest stay hollow), and the relics' icons.</summary>
	public void Setup(IReadOnlyList<SpellDef> bar, IReadOnlyList<RelicDef> held)
	{
		if (cards.Count == 0)
			MakeSlots(s.Content.Rules.MaxSpells);
		for (var i = 0; i < cards.Count; i++)
		{
			if (i < bar.Count)
				cards[i].Setup(i, bar[i]);
			else
				cards[i].SetupEmpty(i);
		}
		foreach (var child in relics.GetChildren())
			child.QueueFree();
		grown.Clear();
		ResetReactions();
		relicCount = held.Count;
		folded = null;
		for (var i = 0; i < held.Count; i++)
		{
			grown[held[i].Id] = s.Restored is null ? s.Fight.Loadout.StacksOf(held[i])
				: s.Between ? s.Run.StacksOf(held[i]) : s.Fight.Stacks.GetValueOrDefault(held[i].Id);
			relics.AddChild(RelicIcon(held[i], i));
		}
		portrait.Texture = Art.Portrait(Art.HeroSprite(s.Fight.Loadout.Hero.Id));
		traitEmblem = s.Fight.Loadout.Hero.Trait is { } t ? Art.RelicEmblem(t) : null;
		trait.Visible = traitEmblem is not null;
		trait.QueueRedraw();
	}

	/// <summary>The purse's centre on the canvas: where a victory's gains fly.</summary>
	public Vector2 PurseCentre => gold.GetParent<Control>().GetGlobalRect().GetCenter();

	/// <summary>The build's pieces that answer a victory, in order: relics, spell slots, the purse.</summary>
	public List<Control> VictoryPieces()
	{
		var pieces = relics.GetChildren().OfType<Control>().Where(c => !c.IsQueuedForDeletion()).ToList();
		pieces.AddRange(cards.Take(s.Bar.Count));
		pieces.Add(gold.GetParent<Control>());
		return pieces;
	}

	/// <summary>The centre of a bar slot on the canvas: where a spell taken flies.</summary>
	public Vector2 SlotCentre(int slot) => cards[Math.Clamp(slot, 0, cards.Count - 1)].GetGlobalRect().GetCenter();

	/// <summary>The centre of relic tile <paramref name="index"/> on the canvas, the next one's if it isn't there yet.</summary>
	public Vector2 RelicCentre(int index)
	{
		var tiles = relics.GetChildren().OfType<Control>().Where(c => !c.IsQueuedForDeletion()).ToList();
		if (index < tiles.Count)
			return tiles[index].GetGlobalRect().GetCenter();
		var columns = Columns(index + 1);
		var step = new Vector2(28 + relics.GetThemeConstant("h_separation"), 24 + relics.GetThemeConstant("v_separation"));
		return relics.GlobalPosition + new Vector2(14 + step.X * (index % columns), 12 + step.Y * (index / columns));
	}

	/// <summary>The relics' column holds this many; past it, they stand two abreast, so all 16 fit above the bar.</summary>
	const int RelicRows = 8;

	int Columns(int count) => folded == true ? count > RelicRows ? 2 : 1 : 5;

	/// <summary>Makes the slot a pending spell would fill pulse, or none (-1).</summary>
	public void PulseSlot(int slot) => pulse = slot;

	/// <summary>Reads the offer under the pointer: its build, its echo, the slot it goes to.</summary>
	void Preview()
	{
		var hover = s.HoverOffer;
		next = hover is { } h ? s.Run.LoadoutWith(h.Offer, h.Replace) : null;
		echo = hover is not { } e ? null
			: CardText.Source(e.Offer.Relic) is { } source
				? new BuildEcho(Enumerable.Range(0, s.Run.Bar.Count).Where(i => source(s.Run.Bar[i])).ToList())
				: s.Run.Echo(e.Offer);
		var slot = pulse;
		if (hover is { Offer: var offer, Replace: var replace })
		{
			slot = offer.Upgrade is { } up ? up.Slot
				: offer.IsRelic ? -1
				: replace >= 0 ? replace
				: s.Run.Bar.Count < s.Content.Rules.MaxSpells ? s.Run.Bar.Count : -1;
		}
		for (var i = 0; i < cards.Count; i++)
		{
			cards[i].Pulse = i == slot;
			// While picking, number keys belong to the offers. They return for a replacement.
			cards[i].ShowShortcut = !s.Between || s.Pending is not null;
		}
	}

	/// <summary>Repeat the offer's print inside the archetype ring. Only the artwork hops.</summary>
	Control RelicIcon(RelicDef relic, int index)
	{
		var box = new PanelContainer { CustomMinimumSize = new Vector2(28, 24) };
		box.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
		box.SetMeta("tip", $"relic{index}");
		box.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		var print = Prints.Get(relic.Id);
		var art = print ?? Art.RelicEmblem(relic);
		box.Draw += () =>
		{
			var pulse = active.GetValueOrDefault(relic.Id);
			Medallion(box, relic, pulse is not null, TierOf(relic), art, print is not null);
			if (pulse is not null)
				DrawPulse(box, pulse);
			else if (relic.Grows && GrownLabel(relic, Stacks(relic.Id)) is { } label)
				Ui.Write(box, label, box.Size.X - 1, box.Size.Y - 4, 10, Ui.Gold, Ui.Ink, HorizontalAlignment.Right);
		};
		icons[relic.Id] = box;
		return box;
	}

	/// <summary>Each held relic's growths as shown, moved on by its Grew events.</summary>
	readonly Dictionary<string, int> grown = [];

	int Stacks(string id) => grown.GetValueOrDefault(id);

	/// <summary>A held relic's growths as shown.</summary>
	public int GrownStacks(string id) => Stacks(id);

	/// <summary>A held relic grew (the fight's Grew event): its medallion pulses and its amount moves on.</summary>
	public void Grew(string relicId, int stacks)
	{
		grown[relicId] = stacks;
		if (s.Content.Relics.TryGetValue(relicId, out var relic))
			LightRelic(relicId, GrownLabel(relic, stacks), Mint);
	}

	/// <summary>
	/// What a growing relic gives now, short, for its medallion and its tooltip: its first growing effect's amount
	/// (« +14 », « ×3 »), or null before it has grown.
	/// </summary>
	public static string? GrownLabel(RelicDef relic, int stacks)
	{
		if (stacks <= 0 || relic.Effects.FirstOrDefault(e => e.Grow is not null) is not { } e)
			return null;
		var n = e.Grown(stacks);
		return e.Kind == Arena.Core.Content.EffectKind.Times ? $"×{n}" : $"+{n}";
	}

	/// <summary>A relic's tier, as its plate wears it.</summary>
	internal static Tactile.Tier TierOf(RelicDef relic) => Tactile.TierOf(relic.Rarity);

	/// <summary>
	/// A held relic's medallion; above common it wears its tier as its plate does, small: a rim (silver, then gold) and,
	/// astride its foot, the plates' small seal (<see cref="Tactile.SmallSeal"/>: one to three gems, read in grey by their count).
	/// </summary>
	void Medallion(Control box, RelicDef relic, bool hop, Tactile.Tier tier, Texture2D art, bool printed)
	{
		var zones = relic.Zones;
		var centre = (box.Size / 2).Round() + (hop && s.ShakeScale > 0 ? Vector2.Up : Vector2.Zero);
		if (hop || tier != Tactile.Tier.Common)
			box.DrawCircle(centre, 11, hop || tier >= Tactile.Tier.Rare ? Ui.Gold : new Color("8b9bb4"), true, -1, true);
		var ring = zones.Count > 0 ? Archetypes.Colour(zones[0]) : Ui.Line2;
		box.DrawCircle(centre, 10, ring, true, -1, true);
		if (zones.Count > 1)
			box.DrawArc(centre, 9.5f, -Mathf.Pi / 2, Mathf.Pi / 2, 32, Archetypes.Colour(zones[1]), 1, true);
		box.DrawCircle(centre, 9, Ink);
		if (printed)
			RelicPlate.DrawPrint(box, relic.Id, art, centre, 9);
		else
			box.DrawTextureRect(art, new Rect2(centre - new Vector2(8, 8), new Vector2(16, 16)), false);
		Tactile.SmallSeal(box, centre.X, centre.Y + 9, tier);
	}

	public override void _Process(double delta) => UpdateDisplay();

	internal void UpdateDisplay()
	{
		var f = s.Fight;
		UpdateReactions();
		// During the slide the flow owns the alpha. Once the offers open, remove hit targets too.
		GoalPiece.Visible = QueuePanel.Visible = turns.Visible = !s.RewardOpen && !s.DoorsOpen;
		climb.Visible = !s.Between;
		challenge.Visible = !s.Between && f.Tableau.Challenge != Challenge.None;
		var currentFeat = (f.Tableau.Challenge, f.ChallengeMet);
		if (currentFeat != feat)
		{
			feat = currentFeat;
			challenge.QueueRedraw();
		}

		Layout(s.RewardOpen || s.DoorsOpen);
		Preview();
		Hero(f);
		Spells(f);
		Goal();
		Queue();

		turn.Text = f.Turn.ToString();
		turn.Modulate = f.Fury > 0 ? Hot : Paper;
		par.Count = f.Par;
		par.Full = Math.Min(f.Turn, f.Par);
		fury.Colour = f.Fury > 0 ? Hot : new Color("894653");
		Number(gold, (s.Run.Gold - s.GoldInFlight).ToString(), folded == true ? 26 : 39);

		var playing = f.Status == FightStatus.Playing;
		end.Disabled = s.Busy || s.DoorsOpen;
		// A zero-cost spell or a safe step can still matter at zero AP.
		var outOfActions = s.Planning && playing && f.MovementPoints == 0 && cards.All(card => card.Disabled);
		if (spent != outOfActions)
		{
			spent = outOfActions;
			end.QueueRedraw();
		}
		undo.Disabled = s.Busy || !playing || !f.CanUndo;
		end.Text = s.DoorsOpen ? "CHOISIS UNE PORTE"
			: s.Pending is not null ? "ANNULER"
			: s.RewardOpen && s.Run.CanChooseDepot ? s.Run.DepotSelected ? "VERS LE DÉPÔT" : "VERS LE COLOSSE"
			: s.RewardOpen && s.Run.Status == RunStatus.Shop ? "FIN DES ACHATS"
			: s.ConfirmSkip ? "OUI, RENONCER"
			: s.RewardOpen ? "RENONCER"
			: playing ? "FIN DU TOUR" : "CONTINUER";
		score.Visible = !s.Between && (playing || s.Busy) && !s.Flow.Between;
		// During playback the core already knows the whole chain. Follow the landed hits instead.
		var current = s.Planning ? (f.TurnMult, f.TurnTotal, s.Meter.LastRaise) : (s.Meter.TurnMult, s.Meter.Cast, s.Meter.LastRaise);
		if (displayed != current)
		{
			displayed = current;
			score.QueueRedraw();
		}
	}

	void Number(Label label, string value, int width)
	{
		if (label.Text == value && label.GetMeta("width", -1).AsInt32() == width)
			return;
		label.Text = value;
		label.SetMeta("width", width);
		var size = label == gold ? 14 : label == incoming ? 18 : 16;
		while (size > 9 && Display.GetStringSize(value, fontSize: size).X > width)
			size--;
		label.AddThemeFontSizeOverride("font_size", size);
	}

	void DrawChallenge()
	{
		var accent = feat.Met ? Mint : Amber;
		Ui.R(challenge, 0, 0, 90, 43, Ink);
		Ui.R(challenge, 0, 0, 2, 43, accent);
		Caption(challenge, feat.Met ? "DÉFI RÉUSSI" : "DÉFI", 44, 8, 9, accent);
		var goal = StageRoute.Feat(feat.Goal);
		Caption(challenge, goal, 44, 21, Detail.GetStringSize(goal, fontSize: 10).X > 82 ? 9 : 10, Paper);
		Caption(challenge, "Relance offerte", 44, 34, 9, accent);
	}

	void DrawScore()
	{
		var (mult, total, cause) = displayed;
		Ui.R(score, 0, 0, 90, 71, Ink);
		Caption(score, step?.Header ?? "MULT DU TOUR", 43, 11, 9, step is null ? Quiet : Paper);
		var value = step?.Value ?? $"×{Ui.Number(mult)}";
		Ui.Write(score, value, 43, 26, value.Length > 6 ? 10 : 18, step?.Ink ?? Amber);
		cause = step?.Cause ?? cause;
		if (cause.Length > 0)
		{
			var size = 10;
			while (size > 7 && Detail.GetStringSize(cause, fontSize: size).X > 82)
				size--;
			Caption(score, cause, 43, 41, size, Mint);
		}
		else
			Ui.R(score, 8, 41, 70, 1, Line);
		bool first = step is null && total == 0 && cause.Length == 0;
		Caption(score, first ? "FRAPPE DE DOS" : "TOTAL DU TOUR", 43, 53, 9, Quiet);
		Ui.Write(score, first ? $"+{s.Content.Rules.FigureMult} MULT" : Ui.Number(total), 43, 64, 10, first ? Amber : Paper);
	}

	// Reposition only when changing rooms, so the victory animation owns these controls until then.
	void Layout(bool between)
	{
		if (folded == between)
			return;
		folded = between;
		side.QueueRedraw();
		static void Place(Control c, int x, int y, int w, int h)
		{
			c.Position = new Vector2(x, y);
			c.Size = new Vector2(w, h);
		}
		var box = portrait.GetParent<Control>();
		var purse = gold.GetParent<Control>();
		stats.Compact = between;
		undo.Visible = !between;
		relics.Scale = Vector2.One;
		relics.Columns = Columns(relicCount);
		relics.Size = Vector2.Zero;
		if (between)
		{
			Place(box, 0, 297, 72, 63);
			Place(stats, 72, 309, 132, 44);
			Place(end, 505, 311, 125, 41);
			Place(purse, 7, 2, 46, 28);
			Place(run, 53, 2, 63, 28);
			relics.Position = new Vector2(8, 39);
		}
		else
		{
			Place(box, 0, 1, 96, 84);
			Place(stats, 0, 0, 150, 134);
			Place(end, 47, 260, 94, 41);
			Place(purse, 9, 302, 65, 28);
			Place(run, 78, 302, 63, 28);
			Place(climb, 5, 331, 140, 24);
			relics.Position = new Vector2(5, 231);
			if (relicCount == 6)
			{
				relics.Columns = 6;
				relics.Scale = Vector2.One * (5f / 6);
				relics.Position = new Vector2(5, 233);
			}
			else if (relicCount > 6)
			{
				relics.Columns = 10;
				relics.Scale = Vector2.One * .5f;
				relics.Position = new Vector2(5, 236);
			}
		}
		run.QueueRedraw();
		portrait.Size = box.Size;
		// Pin the trait to the trailing shoulder, clear of the face in both layouts.
		trait.Position = box.Position + new Vector2(2, box.Size.Y - trait.Size.Y - 1);
		// Scale the hit areas and landing points with the prints in the larger inventory.
		var columns = between ? cards.Count : (cards.Count + 1) / 2;
		var width = (columns - 1) * SpellCard.Spacing + 40;
		var scale = Math.Min(1f, (between ? 270f : 132f) / width);
		slots.Scale = Vector2.One * scale;
		if (between)
			Place(slots, 217, 312 + Mathf.RoundToInt(20 * (1 - scale)), width, 40);
		else
			Place(slots, 9, 140 + Mathf.RoundToInt(43 * (1 - scale)), width, 86);
		for (var i = 0; i < cards.Count; i++)
			cards[i].Position = new Vector2(i % columns, i / columns) * SpellCard.Spacing;
		end.QueueRedraw();
	}

	// Keep the real hit areas, keyboard handling and tooltip metadata.
	internal static void Bare(Button button)
	{
		var empty = new StyleBoxEmpty();
		foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
			button.AddThemeStyleboxOverride(state, empty);
		button.MouseDefaultCursorShape = CursorShape.PointingHand;
	}

	/// <summary>A flat cut corner, in whole canvas pixels.</summary>
	internal static void Stamp(CanvasItem g, float x, float y, float w, float h, Color colour, int cut = 2)
	{
		Ui.R(g, x, y + cut, w, h - 2 * cut, colour);
		for (var i = 0; i < cut; i++)
		{
			var dx = cut - i;
			Ui.R(g, x + dx, y + i, w - 2 * dx, 1, colour);
			Ui.R(g, x + dx, y + h - 1 - i, w - 2 * dx, 1, colour);
		}
	}

	/// <summary>Rounded paper edges in whole canvas pixels. At radius three the first two insets are three and one.</summary>
	public static void RoundBox(CanvasItem g, float x, float y, float w, float h, Color fill, int radius = 3)
	{
		// Separate rows keep a translucent wash even at the corners.
		var r = Math.Min(radius, (int)(Math.Min(w, h) / 2));
		var row = 0;
		while (row < r)
		{
			var inset = MathF.Round(r - MathF.Sqrt(row * (2 * r - row)));
			if (inset == 0)
				break;
			Ui.R(g, x + inset, y + row, w - 2 * inset, 1, fill);
			Ui.R(g, x + inset, y + h - 1 - row, w - 2 * inset, 1, fill);
			row++;
		}
		Ui.R(g, x, y + row, w, h - 2 * row, fill);
	}

	/// <summary>The hero: in a fight what is left this turn; between fights the build as the run holds it.</summary>
	void Hero(Fight f)
	{
		var between = s.Between;
		var loadout = between ? s.Run.Loadout : f.Loadout;
		var ready = (between || f.TraitReady) && loadout.CanUseSignature(f.Rules);
		trait.Modulate = ready ? Colors.White : new Color("867789");
		stats.Hp = between ? s.Run.Hp : s.HeroHpShown;
		stats.MaxHp = loadout.MaxHp;
		var cost = between ? 0 : s.Selected is { } slot ? f.Bar[slot].Cost : s.HoverSlot is { } h && s.Planning ? f.Bar[h].Cost : 0;
		stats.ApMax = loadout.ActionPoints;
		stats.Ap = between ? stats.ApMax : f.ActionPoints;
		stats.ApBlink = Math.Min(cost, stats.Ap);
		stats.MpMax = loadout.MovementPoints;
		stats.Mp = between ? stats.MpMax : f.MovementPoints;
		stats.MpBlink = between ? 0 : Math.Min(s.HoverPath.Count, f.MovementPoints);
		stats.HpNext = next?.Hp ?? (int)MathF.Round(stats.Hp);
		stats.MaxHpNext = next?.MaxHp ?? stats.MaxHp;
		stats.ApNext = next?.ActionPoints ?? stats.Ap;
		stats.MpNext = next?.MovementPoints ?? stats.Mp;
	}

	/// <summary>The bar: castable or not in a fight; between fights the whole build, lit, to read while choosing.</summary>
	void Spells(Fight f)
	{
		var planning = s.Planning && f.Status == FightStatus.Playing;
		var bar = s.Bar;
		for (var i = 0; i < bar.Count && i < cards.Count; i++)
		{
			var sp = bar[i];
			cards[i].Echoed = s.HoverUi == "trait" ? f.Loadout.Hero.Supports(sp)
				: echo is { } e ? e.Slots.Contains(i) : null;
			if (s.Between)
				cards[i].Show(true, false, sp.Uses, sp.Unlimited, true);
			else
				cards[i].Show(planning && f.CanCast(i), s.Selected == i, sp.Uses - f.UsesThisTurn(i), sp.Unlimited,
					sp.Cost <= f.ActionPoints, queueable: s.ShowNext && !s.Locked && f.CanCast(i));
		}
	}

	/// <summary>The goal: the enemies' remaining HP, one bar and one number over the board.</summary>
	void Goal()
	{
		var foes = s.AllViews().Where(v => !v.IsHero && !v.Inert).ToList();
		var max = (float)s.Fight.StartEnemyHp;
		var left = foes.Where(v => !v.Dead).Sum(v => Math.Max(0, MathF.Round(v.Hpd)));
		pool.Ratio = max <= 0 ? 0 : left / max;
		Number(poolValue, Ui.Number((long)left), 57);
	}

	void Queue()
	{
		var foes = s.QueueViews();
		while (rows.Count < foes.Count)
		{
			var row = RowScene.Instantiate<QueueRow>();
			queue.AddChild(row);
			rows.Add(row);
		}
		while (rows.Count > foes.Count)
		{
			rows[^1].QueueFree();
			rows.RemoveAt(rows.Count - 1);
		}
		for (var i = 0; i < foes.Count; i++)
		{
			var v = foes[i].View;
			var health = v.IsHero ? s.HeroHpShown / Math.Max(1, s.Fight.MaxHp) : v.Max <= 0 ? 0 : Math.Max(0, v.Hpd) / v.Max;
			string? support = null;
			if (s.Fight.UnitById(v.Id) is { } unit)
			{
				if (unit.Def.AllyRange > 0)
					support = s.Fight.HasLineOfSight(unit.Cell, s.Fight.Hero) ? "Te voit" : "Te perd";
				else if (s.Fight.SpotterOf(unit) is { } spotter)
					support = $"+{spotter.Def.AllyRange} portée";
				else if (unit.Def.AllySteps > 0)
					support = unit.Def.Name;
				else if (s.Fight.LeaderOf(unit) is { } leader)
					support = $"+{leader.Def.AllySteps} pas";
			}
			rows[i].Show(v, health, foes[i].Damage, s.ShowStandingRisk && foes[i].Threat, s.HoveredUnit == v.Id, support);
		}

		incomingIcon.Visible = s.ShowStandingRisk;
		if (!s.ShowStandingRisk)
		{
			Number(incoming, "—", 44);
			incoming.Modulate = Quiet;
			return;
		}
		var hurt = s.IncomingDamage;
		Number(incoming, hurt > 0 ? $"-{Ui.Badge(hurt)}" : "0", 44);
		incoming.Modulate = hurt > 0 ? Hot : Mint;
		incomingIcon.Glyph = hurt > 0 ? "heart" : "shield";
		incomingIcon.Colour = hurt > 0 ? Hot : Mint;
	}

	void PaintControls()
	{
		side.Draw += () =>
		{
			if (folded == true)
			{
				Ui.R(side, 0, 304, 640, 56, Ink);
				Ui.R(side, 0, 304, 640, 1, Line);
				Ui.R(side, 0, 0, 120, 32, Ink);
				return;
			}
			Ui.R(side, 0, 0, 150, 360, Ink);
			// Echo the menu's engraved sun behind the portrait. The band below clips its foot.
			var sun = new Vector2(48, 48);
			var dye = s.Fight.Loadout.Hero.Id == "rodeur" ? new Color("10454c") : new Color("672037");
			side.DrawCircle(sun, 43, dye, true, -1, true);
			for (int dy = -35; dy < 35; dy += 5)
			{
				float dx = MathF.Round(MathF.Sqrt(43 * 43 - dy * dy));
				Ui.R(side, sun.X - dx, sun.Y + dy, 2 * dx, 1, Ui.A(Ink, .28f));
			}
			Ui.R(side, 0, 85, 150, 48, new Color("2c162d"));
			Ui.R(side, 9, 329, 132, 1, Line);
		};
		turns.Draw += () =>
		{
			RoundBox(turns, 0, 0, 86, 28, Ink);
			Caption(turns, "TOUR", 23, 10, 9, Paper);
		};
		foreach (var label in new[] { turn, poolValue, gold, incoming })
		{
			label.AddThemeFontOverride("font", Display);
			label.AddThemeFontSizeOverride("font_size", 16);
			label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
			label.AddThemeColorOverride("font_color", Colors.White);
		}
		par.Colour = Amber;
		poolValue.AddThemeColorOverride("font_color", Paper);
		var goal = GoalPiece;
		goal.Draw += () =>
		{
			RoundBox(goal, 0, 0, 277, 28, Ink);
			Ui.Glyph(goal, "skull", 10, 8, Hot, 2);
		};
		var panel = QueuePanel;
		panel.Draw += () =>
		{
			Ui.R(panel, 0, 0, 90, panel.Size.Y, Ink);
			Caption(panel, "INITIATIVE", 43, 11, 9, Quiet);
		};
		panel.Resized += panel.QueueRedraw;
		var danger = incoming.GetParent<Control>();
		danger.Draw += () =>
		{
			Ui.R(danger, 0, 0, 90, 42, new Color("38192c"));
			Caption(danger, "SI TU RESTES", 43, 10, 9, Paper);
		};
		incoming.AddThemeColorOverride("font_color", Colors.White);
		gold.AddThemeColorOverride("font_color", Paper);
		var purse = gold.GetParent<Control>();
		purse.Draw += () =>
		{
			Glyphs.Draw(purse, "coin", 2, 7, Amber, 2);
		};

		Bare(run);
		Bare(undo);
		Bare(end);
		run.Draw += () =>
		{
			var c = run.IsHovered() ? Amber : Quiet;
			for (var i = 0; i < 3; i++)
				Ui.R(run, 12, 9 + 4 * i, 10, 2, c);
			Caption(run, "PARTIE", 44, 14, 9, c);
		};
		undo.Draw += () =>
		{
			var c = undo.Disabled ? new Color("815764") : undo.IsHovered() ? Amber : Paper;
			RoundBox(undo, 0, 0, 32, 41, undo.ButtonPressed ? Line : new Color("381b31"));
			undo.DrawArc(new Vector2(17, 15), 5, -Mathf.Pi / 2, Mathf.Pi * .68f, 20, c, 1.55f, true);
			undo.DrawLine(new Vector2(10, 10), new Vector2(17, 10), c, 1.55f, true);
			undo.DrawPolyline([new(14, 6), new(10, 10), new(14, 14)], c, 1.55f, true);
			Ui.Write(undo, "Z", 16, 31, 10, c);
		};
		// Keep the caption for accessibility. The stamped face also shows the key on a second line.
		end.AddThemeFontOverride("font", Ui.Pixel);
		end.AddThemeFontSizeOverride("font_size", 10);
		foreach (var state in new[] { "", "hover_", "pressed_", "hover_pressed_", "disabled_", "focus_" })
			end.AddThemeColorOverride($"font_{state}color", Colors.Transparent);
		end.Draw += DrawEnd;
	}

	void DrawEnd()
	{
		var y = end.ButtonPressed ? 2 : 0;
		var lit = !end.Disabled && (end.IsHovered() || spent || s.ConfirmSkip || !s.Between && s.Fight.Status != FightStatus.Playing);
		var face = lit ? end.IsHovered() ? new Color("ffd66a") : Amber : new Color("3c2036");
		var rim = lit ? new Color("a13f25") : end.Disabled ? Line : new Color("995048");
		var text = lit ? Ink : end.Disabled ? Quiet : Paper;
		var w = end.Size.X;
		RoundBox(end, 0, y, w, 41 - y, rim);
		RoundBox(end, 1, y + 1, w - 2, 37, face, 2);
		Ui.Write(end, end.Text, w / 2, y + (s.DoorsOpen ? 19 : 13), s.DoorsOpen ? 10 : 11, text);
		if (!s.DoorsOpen)
			Caption(end, s.Pending is not null ? "ÉCHAP" : "ESPACE", w / 2, y + 27, 9, lit ? new Color("6b341c") : Quiet);
	}
}
