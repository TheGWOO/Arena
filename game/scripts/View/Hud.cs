using Arena.Core.Content;
using Arena.Core.Fights;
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

	public FightScreen Screen { get => s; set => s = value; }

	Label turn = null!, gold = null!, poolValue = null!, incoming = null!;
	Pips floorPips = null!, par = null!;
	Bit fury = null!, incomingIcon = null!;
	GoalBar pool = null!;
	HeroStats stats = null!;
	TextureRect portrait = null!;
	Control slots = null!;
	VBoxContainer queue = null!, relics = null!;
	Button end = null!, undo = null!, run = null!;

	/// <summary>The enemies' HP bar on the canvas, where a cast's total crashes.</summary>
	public Rect2 GoalRect => pool.GetGlobalRect();

	public override void _Ready()
	{
		floorPips = GetNode<Pips>("%FloorPips");
		turn = GetNode<Label>("%Turn");
		par = GetNode<Pips>("%ParPips");
		fury = GetNode<Bit>("%Fury");
		gold = GetNode<Label>("%Gold");
		run = GetNode<Button>("%RunButton");
		relics = GetNode<VBoxContainer>("%Relics");
		queue = GetNode<VBoxContainer>("%Queue");
		incoming = GetNode<Label>("%Incoming");
		incomingIcon = GetNode<Bit>("%IncomingIcon");
		pool = GetNode<GoalBar>("%Pool");
		poolValue = GetNode<Label>("%PoolValue");
		portrait = GetNode<TextureRect>("%Portrait");
		stats = GetNode<HeroStats>("%Stats");
		slots = GetNode<Control>("%Slots");
		end = GetNode<Button>("%EndButton");
		undo = GetNode<Button>("%UndoButton");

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
				cards[i].Setup(i, bar[i], Ui.EmblemOf(bar[i].Id));
			else
				cards[i].SetupEmpty(i);
		}
		foreach (var child in relics.GetChildren())
			child.QueueFree();
		for (var i = 0; i < held.Count; i++)
			relics.AddChild(RelicIcon(held[i], i));
		portrait.Texture = Ui.Sprite("hero");
	}

	/// <summary>The centre of a bar slot on the canvas: where a spell taken flies.</summary>
	public Vector2 SlotCentre(int slot) => cards[Math.Clamp(slot, 0, SlotCount - 1)].GetGlobalRect().GetCenter();

	/// <summary>The centre of relic tile <paramref name="index"/> on the canvas, the next one's if it isn't there yet.</summary>
	public Vector2 RelicCentre(int index)
	{
		var tiles = relics.GetChildren().OfType<Control>().Where(c => !c.IsQueuedForDeletion()).ToList();
		if (index < tiles.Count)
			return tiles[index].GetGlobalRect().GetCenter();
		var step = 24 + relics.GetThemeConstant("separation");
		return relics.GlobalPosition + new Vector2(14, 12 + step * index);
	}

	/// <summary>Makes the slot a pending spell would fill pulse, or none (-1).</summary>
	public void PulseSlot(int slot)
	{
		for (var i = 0; i < cards.Count; i++)
			cards[i].Pulse = i == slot;
	}

	/// <summary>A relic as one tile in the colour of its archetype; its name and text are in its tooltip.</summary>
	static Control RelicIcon(RelicDef relic, int index)
	{
		var box = new PanelContainer { ThemeTypeVariation = "Inset", CustomMinimumSize = new Vector2(28, 24) };
		box.SetMeta("tip", $"relic{index}");
		box.AddChild(new TextureRect
		{
			Texture = Ui.RelicIcon(relic),
			Modulate = Ui.ZoneColour(relic.Zones.FirstOrDefault() ?? ""),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
			MouseFilter = MouseFilterEnum.Ignore,
		});
		return box;
	}

	public override void _Process(double delta)
	{
		var f = s.Fight;
		floorPips.Count = s.TableauCount;
		floorPips.Full = s.TableauIndex + 1;

		Hero(f);
		Spells(f);
		Goal();
		Queue();

		turn.Text = f.Turn.ToString();
		turn.Modulate = f.Fury > 0 ? Ui.Red : Colors.White;
		par.Count = f.Par;
		par.Full = Math.Min(f.Turn, f.Par);
		fury.Colour = f.Fury > 0 ? Ui.Red : new Color("5a2a2e");
		gold.Text = s.Run.Gold.ToString();

		var playing = f.Status == FightStatus.Playing;
		end.Disabled = s.Busy || s.RewardOpen;
		end.Text = playing ? "FIN" : ">>";
		var ready = !playing || s.Planning && NothingLeft(f);
		end.ThemeTypeVariation = ready ? "GoldButton" : "";
		undo.Disabled = s.Busy || !playing || !f.CanUndo;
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
	}

	/// <summary>The bar: castable or not in a fight; between fights the whole build, lit, to read while choosing.</summary>
	void Spells(Fight f)
	{
		var planning = s.Planning && f.Status == FightStatus.Playing;
		var bar = s.Bar;
		for (var i = 0; i < bar.Count && i < cards.Count; i++)
		{
			var sp = bar[i];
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
