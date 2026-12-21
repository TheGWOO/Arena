using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The interface around the board (scenes/ui/hud.tscn), laid out as B2 (docs/design/graphic-grammar.md): the
/// enemies' HP over the board, the fight's one goal; the run and the turn top left, the relics under them; the turn's
/// order on the right; a bottom bar with you, six fixed spell slots and FIN. Few words: glyphs, numbers, names on
/// hover. It shows the screen's state and forwards the buttons; it decides nothing.
/// </summary>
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
	Pips floorPips = null!, par = null!;
	Climb climb = null!;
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
	Panel score = null!;
	(long Mult, long Total) displayed;


	/// <summary>The fight's own pieces, which leave between two fights: the enemies' HP bar, the queue, the turn's count.</summary>
	public Control GoalPiece => GetNode<Control>("%Goal");
	public Control QueuePanel => GetNode<Control>("QueuePanel");
	public IReadOnlyList<Control> TurnParts => [GetNode<Control>("TurnPanel/TurnIcon"), turn, par, fury];

	public override void _Ready()
	{
		floorPips = GetNode<Pips>("%FloorPips");
		// the climb takes the floor's pips' place, wider: three stages of fights
		climb = new Climb { Position = floorPips.Position, Size = new Vector2(150, floorPips.Size.Y), MouseFilter = MouseFilterEnum.Pass };
		climb.SetMeta("tip", "climb");
		floorPips.Visible = false;
		floorPips.AddSibling(climb);
		turn = GetNode<Label>("%Turn");
		par = GetNode<Pips>("%ParPips");
		fury = GetNode<Bit>("%Fury");
		gold = GetNode<Label>("%Gold");
		run = GetNode<Button>("%RunButton");
		relics = GetNode<GridContainer>("%Relics");
		queue = GetNode<VBoxContainer>("%Queue");
		incoming = GetNode<Label>("%Incoming");
		incomingIcon = GetNode<Bit>("%IncomingIcon");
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
			// the hero's blue rim: the trait is the hero's own, not a relic found
			trait.DrawCircle(new Vector2(10, 10), 10, new Color("4f86c6"));
			trait.DrawCircle(new Vector2(10, 10), 9, Ui.Panel2);
			if (traitEmblem is not null)
				trait.DrawTexture(traitEmblem, new Vector2(1, 1));
		};
		portraitBox.AddSibling(trait);
		stats = GetNode<HeroStats>("%Stats");
		slots = GetNode<Control>("%Slots");
		end = GetNode<Button>("%EndButton");
		undo = GetNode<Button>("%UndoButton");

		// The turn's number stands on a slab token (Fx.Token), a counter on the table rather than a label.
		// As the label's own box, so it leaves with the label between two fights.
		var slab = Arena.Game.Fx.Token.Texture(Arena.Game.Fx.Token.Shape.Slab, new Vector2I((int)turn.Size.X, (int)turn.Size.Y - 4), Ui.Panel2);
		turn.AddThemeStyleboxOverride("normal", new StyleBoxTexture { Texture = slab, ExpandMarginTop = -2, ExpandMarginBottom = -2 });
		turn.HorizontalAlignment = HorizontalAlignment.Center;
		// The purse: a gold disc token.
		var goldBox = GetNode<Control>("TurnPanel/GoldBox");
		goldBox.Draw += () => Arena.Game.Fx.Token.Draw(goldBox, Arena.Game.Fx.Token.Shape.Disc, new Rect2(0, 6, 9, 9), Ui.Gold, shadow: 0.7f);

		// The relics can fill two columns. The turn stays beside them, outside the board.
		score = new Panel { Position = new Vector2(72, 68), Size = new Vector2(96, 80), Visible = false };
		score.SetMeta("tip", "total");
		score.Draw += DrawScore;
		AddChild(score);
		end.Pressed += () => s.OnEndButton();
		undo.Pressed += () => s.Undo();
		run.Pressed += () => s.ToggleRunPanel();
		for (var i = 0; i < SlotCount; i++)
		{
			var card = CardScene.Instantiate<SpellCard>();
			slots.AddChild(card);
			card.Position = new Vector2(i * SpellCard.Spacing, 0);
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
		relics.Columns = Columns(held.Count);
		for (var i = 0; i < held.Count; i++)
		{
			grown[held[i].Id] = s.Fight.Loadout.StacksOf(held[i]);
			relics.AddChild(RelicIcon(held[i], i));
		}
		portrait.Texture = Art.Sprite(Art.HeroSprite(s.Fight.Loadout.Hero.Id));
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

	static int Columns(int relics) => relics > RelicRows ? 2 : 1;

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
			cards[i].Pulse = i == slot;
	}

	/// <summary>
	/// A relic as a medallion token (Fx.Token): a disc in its archetype's enamel (two archetypes: half and half), a
	/// socket in it, its emblem on top; its name and text are in its tooltip.
	/// </summary>
	Control RelicIcon(RelicDef relic, int index)
	{
		var box = new PanelContainer { CustomMinimumSize = new Vector2(28, 24) };
		box.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
		box.SetMeta("tip", $"relic{index}");
		box.Draw += () =>
		{
			// It just grew: the medallion hops a pixel, gold for a beat.
			var hop = grewAt.TryGetValue(relic.Id, out var at) && s.Clock.Now - at < GrewMs;
			Medallion(box, relic.Zones, hop, TierOf(relic));
			if (relic.Grows && GrownLabel(relic, Stacks(relic.Id)) is { } label)
				Ui.Write(box, label, box.Size.X - 1, box.Size.Y - 4, 10, Ui.Gold, Ui.Ink, HorizontalAlignment.Right);
		};
		box.AddChild(new TextureRect
		{
			// Art's emblem carries its own colour: no tint.
			Texture = Art.RelicEmblem(relic),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
			MouseFilter = MouseFilterEnum.Ignore,
		});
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
	static void Medallion(Control box, IReadOnlyList<string> zones, bool hop = false, Tactile.Tier tier = Tactile.Tier.Common)
	{
		const int d = 22;
		var at = new Rect2(MathF.Round((box.Size.X - d) / 2), MathF.Round((box.Size.Y - d) / 2) - (hop ? 1 : 0), d, d);
		if (hop)
			Arena.Game.Fx.Token.Draw(box, Arena.Game.Fx.Token.Shape.Disc, at.Grow(1), tier >= Tactile.Tier.Rare ? Colors.White : Ui.Gold, shadow: 0);
		else if (tier != Tactile.Tier.Common)
			Arena.Game.Fx.Token.Draw(box, Arena.Game.Fx.Token.Shape.Disc, at.Grow(1), tier == Tactile.Tier.Uncommon ? new Color("8b9bb4") : Ui.Gold, shadow: 0);
		var a = zones.Count > 0 ? Arena.Game.Fx.Archetypes.Colour(zones[0]) : Ui.Line2;
		var b = zones.Count > 1 ? Arena.Game.Fx.Archetypes.Colour(zones[1]) : a;
		Arena.Game.Fx.Token.Draw(box, Arena.Game.Fx.Token.Shape.Disc, at, a, shadow: 0.7f);
		if (b != a)
		{
			var right = Arena.Game.Fx.Token.Texture(Arena.Game.Fx.Token.Shape.Disc, new Vector2I(d, d), b);
			box.DrawTextureRectRegion(right, new Rect2(at.Position + new Vector2(d / 2, 0), new Vector2(d / 2, d)), new Rect2(d / 2, 0, d / 2, d));
		}
		Arena.Game.Fx.Token.Draw(box, Arena.Game.Fx.Token.Shape.Disc, at.Grow(-3), Ui.Panel, sunk: true);
		Tactile.SmallSeal(box, at.GetCenter().X, at.End.Y - 3, tier);
	}

	public override void _Process(double delta)
	{
		var f = s.Fight;
		(climb.Stages, climb.Steps, climb.Stage, climb.Step) = (s.Run.StageCount, s.Run.StepCount, s.Run.Stage, s.Run.Step);
		// the next boss promises a legendary (the run's rendezvous): its skull wears the prism
		climb.Promised = s.Content.Tableaux.FirstOrDefault(t => t.Boss) is { } boss && s.Run.LegendaryPromised(boss);
		climb.Modulate = floorPips.Modulate;

		Preview();
		Hero(f);
		Spells(f);
		Goal();
		Queue();

		turn.Text = f.Turn.ToString();
		// Its alpha is the flow's (it fades between two fights).
		turn.Modulate = (f.Fury > 0 ? Ui.Red : Colors.White) with { A = turn.Modulate.A };
		par.Count = f.Par;
		par.Full = Math.Min(f.Turn, f.Par);
		fury.Colour = f.Fury > 0 ? Ui.Red : new Color("5a2a2e");
		gold.Text = (s.Run.Gold - s.GoldInFlight).ToString();

		Purse(delta);

		var playing = f.Status == FightStatus.Playing;
		// During playback the core is already at the result. Never reveal it before the last hit lands.
		score.Visible = !s.Between && playing && !s.Flow.Between;
		if (s.Planning && displayed != (f.TurnMult, f.TurnTotal))
		{
			displayed = (f.TurnMult, f.TurnTotal);
			score.QueueRedraw();
		}
		// Between two fights the end slot goes on (Espace), or gives up a replacement (Échap); at the doors, a door does.
		end.Disabled = s.Busy || s.DoorsOpen;
		end.Text = s.DoorsOpen ? "CHOISIS UNE PORTE"
			: s.Pending is not null ? "ANNULER\nÉCHAP"
			: s.RewardOpen && s.Run.Status == RunStatus.Shop ? "FIN DES ACHATS\nESPACE"
			: s.ConfirmSkip ? "OUI, RENONCER\nESPACE"
			: s.RewardOpen ? "RENONCER\nESPACE"
			: playing ? "FIN DU TOUR\nESPACE" : "CONTINUER\nESPACE";
		end.AddThemeFontSizeOverride("font_size", 10);
		var ready = !s.DoorsOpen && s.Pending is null
			&& (s.RewardOpen ? s.Run.Status == RunStatus.Shop : !playing || s.Planning && NothingLeft(f));
		end.ThemeTypeVariation = ready ? "GoldButton" : "";
		undo.Disabled = s.Busy || !playing || !f.CanUndo;
	}

	void DrawScore()
	{
		var (mult, total) = displayed;
		Ui.Write(score, "MULT DU TOUR", 48, 10, 10, Ui.Text);
		var value = $"×{Ui.Number(mult)}";
		Ui.Write(score, value, 48, 27, value.Length > 7 ? 10 : 20, Ui.Gold);
		Ui.Write(score, "BASE × MULT", 48, 44, 10, Ui.Teal);
		Ui.R(score, 7, 52, 82, 1, Ui.Line2);
		Ui.Write(score, total == 0 ? "FRAPPE DE DOS" : "TOTAL DU TOUR", 48, 60, 10, Ui.Dim);
		Ui.Write(score, total == 0 ? $"+{s.Content.Rules.FigureMult} MULT" : Ui.Number(total), 48, 71, 10, total == 0 ? Ui.Gold : Ui.Text);
	}

	/// <summary>
	/// Between two fights the turn's count is gone: the left panel draws in to what it still holds, the gold and the
	/// run panel's button, at its left; it opens again as the next fight arrives.
	/// </summary>
	void Purse(double delta)
	{
		var panel = GetNode<Control>("TurnPanel");
		var wide = s.Flow.Between ? 60f : 160f;
		var w = Mathf.Round(Mathf.MoveToward(panel.Size.X, wide, 900 * (float)delta));
		panel.Size = panel.Size with { X = w };
		var box = gold.GetParent<Control>();
		box.Position = box.Position with { X = w - 54 };
		run.Position = run.Position with { X = w - 22 };
	}

	/// <summary>Whether the turn has nothing left to do: no spell can be cast and no step can be taken.</summary>
	bool NothingLeft(Fight f)
	{
		if (f.MovementPoints > 0 && s.Reach.Count > 0)
			return false;
		for (var i = 0; i < f.Bar.Count; i++)
		{
			if (f.CanCast(i) && f.CastTargets(i).Count > 0)
				return false;
		}
		return true;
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
		poolValue.Text = Ui.Number((long)left);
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

		var hurt = s.ShowDanger ? s.IncomingDamage : 0;
		incoming.Text = hurt > 0 ? $"-{hurt}" : "0";
		incoming.Modulate = hurt > 0 ? Ui.Red : Ui.Teal;
		incomingIcon.Glyph = hurt > 0 ? "heart" : "shield";
		incomingIcon.Colour = hurt > 0 ? Ui.Red : Ui.Teal;
	}
}
