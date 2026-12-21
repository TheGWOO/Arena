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

	/// <summary>The bar's fixed number of spell slots.</summary>
	public const int SlotCount = 6;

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
	bool? folded;
	int relicCount;
	(long Mult, long Total) displayed;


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
		incomingIcon.Zoom = 1;
		pool = GetNode<GoalBar>("%Pool");
		poolValue = GetNode<Label>("%PoolValue");
		portrait = GetNode<TextureRect>("%Portrait");
		var portraitBox = portrait.GetParent<Control>();
		trait = new Control
		{
			Position = portraitBox.Position + portraitBox.Size - new Vector2(17, 15),
			Size = new Vector2(20, 20),
			MouseFilter = MouseFilterEnum.Stop,
			Visible = false,
		};
		trait.SetMeta("tip", "trait");
		trait.Draw += () =>
		{
			// the hero's mint rim: the trait is the hero's own, not a relic found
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
		score = new Control { Position = new Vector2(550, 282), Size = new Vector2(86, 71) };
		score.SetMeta("tip", "total");
		score.Draw += DrawScore;
		AddChild(score);
		PaintControls();

		end.Pressed += () => s.OnEndButton();
		undo.Pressed += () => s.Undo();
		run.Pressed += () => s.ToggleRunPanel();
		for (var i = 0; i < SlotCount; i++)
		{
			var card = CardScene.Instantiate<SpellCard>();
			slots.AddChild(card);
			card.Position = new Vector2(i % 3, i / 3) * SpellCard.Spacing;
			var slot = i;
			card.Pressed += () => s.OnSlot(slot);
			cards.Add(card);
		}
	}

	/// <summary>Fills the bar's slots with a fight's spells (the rest stay hollow), and the relics' icons.</summary>
	public void Setup(IReadOnlyList<SpellDef> bar, IReadOnlyList<RelicDef> held)
	{
		for (var i = 0; i < SlotCount; i++)
		{
			if (i < bar.Count)
				cards[i].Setup(i, bar[i]);
			else
				cards[i].SetupEmpty(i);
		}
		foreach (var child in relics.GetChildren())
			child.QueueFree();
		grown.Clear();
		grewAt.Clear();
		relicCount = held.Count;
		folded = null;
		for (var i = 0; i < held.Count; i++)
		{
			grown[held[i].Id] = s.Fight.Loadout.StacksOf(held[i]);
			relics.AddChild(RelicIcon(held[i], i));
		}
		var path = $"res://art/portraits/{Art.HeroSprite(s.Fight.Loadout.Hero.Id)}.png";
		portrait.Texture = ResourceLoader.Exists(path)
			? GD.Load<Texture2D>(path)
			: Art.Sprite(Art.HeroSprite(s.Fight.Loadout.Hero.Id));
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
	public Vector2 SlotCentre(int slot) => cards[Math.Clamp(slot, 0, SlotCount - 1)].GetGlobalRect().GetCenter();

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
		echo = hover is { } e ? s.Run.Echo(e.Offer) : null;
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
		var path = RelicPlate.PrintPath(relic.Id);
		var printed = ResourceLoader.Exists(path);
		var art = printed ? GD.Load<Texture2D>(path) : Art.RelicEmblem(relic);
		box.Draw += () =>
		{
			// It just grew: the medallion hops a pixel, gold for a beat.
			var hop = grewAt.TryGetValue(relic.Id, out var at) && s.Clock.Now - at < GrewMs;
			Medallion(box, relic.Zones, hop, TierOf(relic), art, printed);
			if (relic.Grows && GrownLabel(relic, Stacks(relic.Id)) is { } label)
				Ui.Write(box, label, box.Size.X - 1, box.Size.Y - 4, 10, Ui.Gold, Ui.Ink, HorizontalAlignment.Right);
		};
		return box;
	}

	/// <summary>Each held relic's growths as shown (the fight's, moved on by its Grew events), and when it last grew.</summary>
	readonly Dictionary<string, int> grown = [];
	readonly Dictionary<string, double> grewAt = [];

	const double GrewMs = 320;

	int Stacks(string id) => grown.GetValueOrDefault(id);

	/// <summary>A held relic's growths as shown.</summary>
	public int GrownStacks(string id) => Stacks(id);

	/// <summary>A held relic grew (the fight's Grew event): its medallion pulses and its amount moves on.</summary>
	public void Grew(string relicId, int stacks)
	{
		grown[relicId] = stacks;
		grewAt[relicId] = s.Clock.Now;
		Redraw();
		GetTree().CreateTimer(GrewMs / 1000).Timeout += Redraw;

		void Redraw()
		{
			foreach (var box in relics.GetChildren().OfType<Control>())
				box.QueueRedraw();
		}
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
	static void Medallion(Control box, IReadOnlyList<string> zones, bool hop, Tactile.Tier tier, Texture2D art, bool printed)
	{
		var centre = (box.Size / 2).Round() + (hop ? Vector2.Up : Vector2.Zero);
		if (hop || tier != Tactile.Tier.Common)
			box.DrawCircle(centre, 11, hop || tier >= Tactile.Tier.Rare ? Ui.Gold : new Color("8b9bb4"), true, -1, true);
		var ring = zones.Count > 0 ? Archetypes.Colour(zones[0]) : Ui.Line2;
		box.DrawCircle(centre, 10, ring, true, -1, true);
		if (zones.Count > 1)
			box.DrawArc(centre, 9.5f, -Mathf.Pi / 2, Mathf.Pi / 2, 32, Archetypes.Colour(zones[1]), 1, true);
		box.DrawCircle(centre, 9, Ink);
		if (printed)
			RelicPlate.DrawPrint(box, art, centre, 9);
		else
			box.DrawTextureRect(art, new Rect2(centre - new Vector2(8, 8), new Vector2(16, 16)), false);
		Tactile.SmallSeal(box, centre.X, centre.Y + 9, tier);
	}

	public override void _Process(double delta)
	{
		var f = s.Fight;
		// During the slide the flow owns the alpha. Once the offers open, remove hit targets too.
		GoalPiece.Visible = QueuePanel.Visible = turns.Visible = !s.RewardOpen && !s.DoorsOpen;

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
		Number(gold, (s.Run.Gold - s.GoldInFlight).ToString(), folded == true ? 20 : 39);

		var playing = f.Status == FightStatus.Playing;
		end.Disabled = s.Busy || s.DoorsOpen;
		undo.Disabled = s.Busy || !playing || !f.CanUndo;
		end.Text = s.DoorsOpen ? "CHOISIS UNE PORTE"
			: s.Pending is not null ? "ANNULER"
			: s.RewardOpen && s.Run.Status == RunStatus.Shop ? "FIN DES ACHATS"
			: s.ConfirmSkip ? "OUI, RENONCER"
			: s.RewardOpen ? "RENONCER"
			: playing ? "FIN DU TOUR" : "CONTINUER";
		score.Visible = !s.Between && playing && !s.Flow.Between;
		if (s.Planning && displayed != (f.TurnMult, f.TurnTotal))
		{
			displayed = (f.TurnMult, f.TurnTotal);
			score.QueueRedraw();
		}
	}

	void Number(Label label, string value, int width)
	{
		if (label.Text == value && label.GetMeta("width", -1).AsInt32() == width)
			return;
		label.Text = value;
		label.SetMeta("width", width);
		var size = label == gold ? 14 : 16;
		while (size > 9 && Display.GetStringSize(value, fontSize: size).X > width)
			size--;
		label.AddThemeFontSizeOverride("font_size", size);
	}

	void DrawScore()
	{
		var (mult, total) = displayed;
		Stamp(score, 0, 0, 86, 71, Ink, 4);
		Caption(score, "MULT DU TOUR", 43, 11, 9, Paper);
		var value = $"×{Ui.Number(mult)}";
		Ui.Write(score, value, 43, 27, value.Length > 6 ? 10 : 18, Amber);
		Ui.R(score, 8, 41, 70, 1, Line);
		Caption(score, total == 0 ? "FRAPPE DE DOS" : "TOTAL DU TOUR", 43, 51, 9, Quiet);
		Ui.Write(score, total == 0 ? $"+{s.Content.Rules.FigureMult} MULT" : Ui.Number(total), 43, 63, 10, total == 0 ? Amber : Paper);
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
			Place(box, 4, 305, 62, 54);
			Place(stats, 72, 309, 132, 44);
			Place(slots, 217, 312, 270, 40);
			Place(end, 505, 311, 125, 41);
			Place(purse, 7, 28, 40, 28);
			Place(run, 47, 28, 22, 28);
			Place(climb, 8, 2, 160, 24);
			relics.Position = new Vector2(8, 62);
		}
		else
		{
			Place(box, 7, 8, 88, 77);
			Place(stats, 0, 0, 150, 134);
			Place(slots, 9, 140, 132, 86);
			Place(end, 47, 260, 94, 41);
			Place(purse, 9, 302, 65, 28);
			Place(run, 78, 302, 63, 28);
			Place(climb, 5, 331, 140, 24);
			relics.Position = new Vector2(5, 231);
			// Oversized development kits may exceed the run’s five medallions.
			if (relicCount > 5)
			{
				relics.Columns = 10;
				relics.Scale = Vector2.One * .5f;
				relics.Position = new Vector2(5, 236);
			}
		}
		run.QueueRedraw();
		portrait.Size = box.Size;
		trait.Position = box.Position + box.Size - new Vector2(19, 20);
		for (var i = 0; i < cards.Count; i++)
			cards[i].Position = (between ? new Vector2(i, 0) : new Vector2(i % 3, i / 3)) * SpellCard.Spacing;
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

	/// <summary>The hero: in a fight what is left this turn; between fights the build as the run holds it.</summary>
	void Hero(Fight f)
	{
		var between = s.Between;
		stats.Hp = between ? s.Run.Hp : s.HeroHpShown;
		stats.MaxHp = between ? s.Run.MaxHp : f.MaxHp;
		var cost = between ? 0 : s.Selected is { } slot ? f.Bar[slot].Cost : s.HoverSlot is { } h && s.Planning ? f.Bar[h].Cost : 0;
		stats.Ap = s.ActionPoints;
		stats.ApMax = between ? s.ActionPoints : f.Loadout.ActionPoints;
		stats.ApBlink = Math.Min(cost, s.ActionPoints);
		stats.Mp = s.MovementPoints;
		stats.MpMax = between ? s.MovementPoints : f.Loadout.MovementPoints;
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
			cards[i].Echoed = echo is { } e ? e.Slots.Contains(i) : null;
			if (s.Between)
				cards[i].Show(true, false, sp.Uses, sp.Unlimited, true);
			else
				cards[i].Show(planning && f.CanCast(i), s.Selected == i, sp.Uses - f.UsesThisTurn(i), sp.Unlimited, sp.Cost <= f.ActionPoints);
		}
	}

	/// <summary>The goal: the enemies' remaining HP, one bar and one number over the board.</summary>
	void Goal()
	{
		var foes = s.AllViews().Where(v => !v.IsHero && !v.Inert).ToList();
		var max = foes.Sum(v => (float)v.Max);
		var left = foes.Where(v => !v.Dead).Sum(v => Math.Max(0, MathF.Round(v.Hpd)));
		pool.Ratio = max <= 0 ? 0 : left / max;
		Number(poolValue, Ui.Number((long)left), 57);
		poolValue.Visible = !s.TotalOnBar;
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
			rows[i].Show(v, health, foes[i].Damage, s.ShowDanger && foes[i].Threat, s.HoveredUnit == v.Id);
		}

		incomingIcon.Visible = s.ShowDanger;
		if (!s.ShowDanger)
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
				Stamp(side, 2, 0, 170, 27, Ink);
				Stamp(side, 2, 23, 67, 34, Ink);
				return;
			}
			Ui.R(side, 0, 0, 150, 360, Ink);
			Ui.R(side, 0, 0, 149, 85, new Color("301425"));
			side.DrawColoredPolygon([new(0, 0), new(128, 0), new(0, 86)], new Color("50192d"));
			side.DrawLine(new Vector2(0, 78), new Vector2(120, 0), new Color("803341"), 1, true);
			Ui.R(side, 149, 0, 1, 360, Line);
			foreach (var y in new[] { 85, 329 })
				Ui.R(side, 9, y, 132, 1, Line);
		};
		turns.Draw += () =>
		{
			Stamp(turns, 0, 0, 86, 28, Ink, 4);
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
			Stamp(goal, 0, 0, 277, 28, Ink, 4);
			Ui.Glyph(goal, "skull", 12, 11, Hot);
		};
		var panel = QueuePanel;
		panel.Draw += () =>
		{
			Stamp(panel, 0, 0, panel.Size.X, panel.Size.Y, Ink, 4);
			Caption(panel, "INITIATIVE", 43, 11, 9, Paper);
			Ui.R(panel, 7, 21, 72, 1, Line);
		};
		panel.Resized += panel.QueueRedraw;
		var danger = incoming.GetParent<Control>();
		danger.Draw += () =>
		{
			Ui.R(danger, 7, 0, 72, 1, Line);
			Caption(danger, "SI TU RESTES", 43, 10, 9, Quiet);
		};
		incoming.AddThemeColorOverride("font_color", Colors.White);
		gold.AddThemeColorOverride("font_color", Paper);
		var purse = gold.GetParent<Control>();
		purse.Draw += () =>
		{
			var centre = new Vector2(9, 14);
			purse.DrawCircle(centre, 5, Amber, false, 1.5f, true);
			purse.DrawLine(centre + Vector2.Up * 2, centre + Vector2.Down * 2, Amber, 1.5f, true);
		};

		Bare(run);
		Bare(undo);
		Bare(end);
		run.Draw += () =>
		{
			var c = run.IsHovered() ? Amber : Quiet;
			for (var i = 0; i < 3; i++)
				Ui.R(run, folded == true ? 5 : 12, 9 + 4 * i, 10, 2, c);
			if (folded != true)
				Caption(run, "PARTIE", 44, 14, 9, c);
		};
		undo.Draw += () =>
		{
			var c = undo.Disabled ? new Color("815764") : undo.IsHovered() ? Amber : Paper;
			Stamp(undo, 0, 0, 32, 41, undo.ButtonPressed ? Line : new Color("381b31"), 3);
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
		var face = end.Disabled ? new Color("97604c") : end.IsHovered() ? new Color("ffd66a") : Amber;
		var w = end.Size.X;
		Stamp(end, 0, 3, w, 38, new Color("a13f25"), 4);
		Stamp(end, 0, y, w, 38, face, 4);
		Ui.R(end, 5, y, w - 10, 1, end.Disabled ? Quiet : Paper);
		Ui.Write(end, end.Text, w / 2, y + (s.DoorsOpen ? 19 : 13), s.DoorsOpen ? 10 : 11, Ink);
		if (!s.DoorsOpen)
			Caption(end, s.Pending is not null ? "ÉCHAP" : "ESPACE", w / 2, y + 27, 9, new Color("6b341c"));
	}
}
