using Arena.Core.Content;
using Arena.Core.Fights;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The interface around the board (scenes/ui/hud.tscn). It reads as "you" on the left and "them" on the right:
/// the hero's PV, PA and PM, then the spells that spend them; the enemies' queue, what will hit you, and the end of
/// the turn. Above the board, the cast's meter: Base × Mult, then the total that swells during the chain, where the
/// eye already is. It shows the screen's state and forwards the buttons; it decides nothing.
/// </summary>
sealed partial class Hud : Control
{
	static readonly PackedScene CardScene = GD.Load<PackedScene>("res://scenes/ui/spell_card.tscn");
	static readonly PackedScene RowScene = GD.Load<PackedScene>("res://scenes/ui/queue_row.tscn");

	readonly List<SpellCard> cards = [];
	readonly List<QueueRow> rows = [];
	FightScreen s = null!;

	public FightScreen Screen { get => s; set => s = value; }

	Label combat = null!, heroName = null!, hpValue = null!, turn = null!;
	Label spellName = null!, figure = null!, baseValue = null!, multValue = null!, total = null!, incoming = null!;
	Pips floorPips = null!, ap = null!, mp = null!;
	HpBar hp = null!, pool = null!;
	Label apValue = null!, mpValue = null!;
	TextureRect portrait = null!;
	PanelContainer totalBox = null!, multBox = null!, baseBox = null!;

	/// <summary>"=" while the total is this hit's Base × Mult; "+" once a chain adds several hits into it.</summary>
	Label equals = null!;
	VBoxContainer spells = null!, queue = null!;
	HFlowContainer relics = null!;
	Button end = null!, undo = null!, run = null!;

	/// <summary>The total's box on the canvas, where the flames rise from.</summary>
	public Rect2 TotalRect => totalBox.GetGlobalRect();

	public override void _Ready()
	{
		combat = GetNode<Label>("%Combat");
		floorPips = GetNode<Pips>("%FloorPips");
		portrait = GetNode<TextureRect>("%Portrait");
		heroName = GetNode<Label>("%HeroName");
		hpValue = GetNode<Label>("%HpValue");
		hp = GetNode<HpBar>("%HpBar");
		pool = GetNode<HpBar>("%Pool");
		apValue = GetNode<Label>("%ApValue");
		mpValue = GetNode<Label>("%MpValue");
		ap = GetNode<Pips>("%ApPips");
		mp = GetNode<Pips>("%MpPips");
		spells = GetNode<VBoxContainer>("%Spells");
		turn = GetNode<Label>("%Turn");
		run = GetNode<Button>("%RunButton");
		spellName = GetNode<Label>("%SpellName");
		figure = GetNode<Label>("%Figure");
		baseValue = GetNode<Label>("%Base");
		multValue = GetNode<Label>("%Mult");
		equals = GetNode<Label>("%Equals");
		multBox = GetNode<PanelContainer>("%MultBox");
		baseBox = GetNode<PanelContainer>("%BaseBox");
		total = GetNode<Label>("%Total");
		totalBox = GetNode<PanelContainer>("%TotalBox");
		queue = GetNode<VBoxContainer>("%Queue");
		relics = GetNode<HFlowContainer>("%Relics");
		incoming = GetNode<Label>("%Incoming");
		end = GetNode<Button>("%EndButton");
		undo = GetNode<Button>("%UndoButton");

		end.Pressed += () => s.OnEndButton();
		undo.Pressed += () => s.Undo();
		run.Pressed += () => s.ToggleRunPanel();
	}

	/// <summary>Builds the spell cards for a fight's bar, and the relics' icons.</summary>
	public void Setup(IReadOnlyList<SpellDef> bar, IReadOnlyList<RelicDef> held)
	{
		foreach (var card in cards)
			card.QueueFree();
		cards.Clear();
		for (var i = 0; i < bar.Count; i++)
		{
			var card = CardScene.Instantiate<SpellCard>();
			spells.AddChild(card);
			card.Setup(i, bar[i], Ui.EmblemOf(bar[i].Id));
			var slot = i;
			card.Pressed += () => s.Select(slot);
			cards.Add(card);
		}
		foreach (var child in relics.GetChildren())
			child.QueueFree();
		for (var i = 0; i < held.Count; i++)
			relics.AddChild(RelicIcon(held[i], i));
		relics.GetParent().GetParent<Control>().Visible = held.Count > 0;
		portrait.Texture = Ui.Sprite("hero");
	}

	/// <summary>A relic as one icon, in the colour of its direction; its name and text are in its tooltip.</summary>
	static Control RelicIcon(RelicDef relic, int index)
	{
		var box = new PanelContainer { ThemeTypeVariation = "Inset", CustomMinimumSize = new Vector2(20, 20) };
		box.SetMeta("tip", $"relic{index}");
		box.AddChild(new TextureRect
		{
			Texture = Ui.Icon("gem"),
			Modulate = Ui.ZoneColour(relic.Zones.FirstOrDefault() ?? ""),
			StretchMode = TextureRect.StretchModeEnum.KeepCentered,
			MouseFilter = MouseFilterEnum.Ignore,
		});
		return box;
	}

	public override void _Process(double delta)
	{
		var f = s.Fight;
		combat.Text = s.TableauIndex + 1 == s.TableauCount ? "Boss" : $"Combat {s.TableauIndex + 1}/{s.TableauCount}";
		floorPips.Count = s.TableauCount;
		floorPips.Full = s.TableauIndex + 1;

		Hero(f);
		Spells(f);
		Meter(f);
		Queue();

		turn.Text = f.Turn.ToString();
		var playing = f.Status == FightStatus.Playing;
		end.Disabled = s.Busy;
		end.Disabled = s.Busy || s.RewardOpen;
		end.Text = playing ? "Fin du tour" : s.Run.Status switch
		{
			Arena.Core.Runs.RunStatus.Reward => "Récompense",
			Arena.Core.Runs.RunStatus.Path => "Combat suivant",
			_ => "Nouvelle partie",
		};
		undo.Disabled = s.Busy || !playing || !f.CanUndo;
	}

	void Hero(Fight f)
	{
		heroName.Text = f.Loadout.Hero.Name;
		var shown = (int)MathF.Round(s.HeroHpShown);
		hpValue.Text = $"{shown}/{f.MaxHp}";
		hpValue.Modulate = shown * 3 <= f.MaxHp ? Ui.Red : Ui.Text;
		hp.Ratio = s.HeroHpShown / f.MaxHp;
		ap.Count = Math.Max(f.Loadout.ActionPoints, f.ActionPoints);
		ap.Full = f.ActionPoints;
		var hovered = s.HoverUi is { } ui && ui.StartsWith("spell") && int.Parse(ui[5..]) is var h && h < f.Bar.Count ? h : -1;
		var cost = s.Selected is { } slot ? f.Bar[slot].Cost : hovered >= 0 && s.Planning ? f.Bar[hovered].Cost : 0;
		ap.Blink = Math.Min(cost, f.ActionPoints);
		apValue.Text = $"{f.ActionPoints}/{f.Loadout.ActionPoints}";
		mpValue.Text = $"{f.MovementPoints}/{f.Loadout.MovementPoints}";
		mp.Blink = Math.Min(s.HoverPath.Count, f.MovementPoints);
		var max = s.AllViews().Where(v => !v.IsHero && !v.Inert).Sum(v => (float)v.Max);
		pool.Ratio = max <= 0 ? 0 : s.AllViews().Where(v => !v.IsHero && !v.Inert && !v.Dead).Sum(v => Math.Max(0, MathF.Round(v.Hpd))) / max;
		mp.Count = Math.Max(f.Loadout.MovementPoints, f.MovementPoints);
		mp.Full = f.MovementPoints;
	}

	void Spells(Fight f)
	{
		var planning = s.Planning && f.Status == FightStatus.Playing;
		for (var i = 0; i < cards.Count; i++)
			cards[i].Show(planning && f.CanCast(i), s.Selected == i, f.Bar[i].Uses - f.UsesThisTurn(i), f.Bar[i].Cost <= f.ActionPoints);
	}

	/// <summary>
	/// The meter. Before a cast it previews the spell in hand: its Base, the Mult its figures will reach, and a "?"
	/// where the total will be, since damage is only discovered by casting. During the cast it follows each hit: the
	/// Mult climbs as figures form, and the total swells, bumping on every hit, then stamps gold when the chain ends.
	/// </summary>
	void Meter(Fight f)
	{
		var m = s.Meter;
		var now = s.Clock.Now;
		if (s.MeterOn < 0.5f)
		{
			var spell = s.Selected is { } slot ? f.Bar[slot] : null;
			var strikes = spell is { Base: > 0 };
			spellName.Text = spell?.Name ?? "";
			figure.Text = s.PreviewFigure ?? "";
			figure.Modulate = s.PreviewFigure?.StartsWith("Bloqu") == true ? Ui.Dim : Ui.Gold;
			baseValue.Text = !strikes ? "" : Ui.Number(s.Preview?.Base ?? spell!.Base);
			multValue.Text = !strikes ? "" : Ui.Number(s.Preview?.FirstMult ?? 1);
			total.Text = "?";
			total.AddThemeFontSizeOverride("font_size", 30);
			total.Modulate = spell is null ? Ui.Line : Ui.Line2;
			total.Scale = Vector2.One;
			total.Rotation = 0;
			Rim(totalBox, Ui.Line);
			multBox.Scale = Vector2.One;
			equals.Text = "=";
			baseBox.Modulate = multBox.Modulate = new Color(1, 1, 1, spell is null ? 0.3f : 1);
			return;
		}
		baseBox.Modulate = multBox.Modulate = Colors.White;
		spellName.Text = s.MeterSpell?.Name ?? "";
		if (m.Chain == 0 && s.MeterSpell is { Base: 0 })
		{
			// A spell that strikes nothing (a teleport, a wall): no numbers to show.
			baseValue.Text = multValue.Text = total.Text = figure.Text = "";
			Rim(totalBox, Ui.Line);
			return;
		}

		figure.Text = m.Chain > 1 ? $"Chaîne ×{m.Chain}" : "";
		figure.Modulate = m.Chain > 2 ? Ui.Gold : Ui.Text;
		baseValue.Text = Ui.Number(m.Base);
		multValue.Text = Ui.Number(m.Mult);
		equals.Text = m.Cast > m.Base * m.Mult ? "+" : "=";
		var multAge = now - m.Mt;
		multBox.PivotOffset = multBox.Size / 2;
		multBox.Scale = Vector2.One * (multAge is >= 0 and < 200 ? 1 + 0.3f * (float)(1 - multAge / 200) : 1);

		var v = (long)MathF.Round(m.Shown);
		var text = Ui.Number(v);
		total.Text = text;
		total.AddThemeFontSizeOverride("font_size", text.Length <= 4 ? 30 : 20);
		var a = now - m.Ft;
		var bump = a is >= 0 and < 180 ? 1 + 0.25f * (float)(1 - a / 180) : 1;
		var fin = m.Done && now - m.Fc < 380 ? 1 + 0.4f * (float)(1 - (now - m.Fc) / 380) : 1;
		total.PivotOffset = total.Size / 2;
		total.Scale = Vector2.One * bump * fin;
		total.Rotation = MathF.Sin((float)(now * 0.004)) * 0.02f * s.Heat;
		total.Modulate = m.Done ? Ui.Gold : v >= 100 ? new Color("ffd56b") : Ui.Text;
		var flash = now - m.Fx is >= 0 and < 260;
		Rim(totalBox, flash ? Ui.White : m.Done ? Ui.Gold : s.Heat > 0.5f ? Ui.Ember : Ui.Line2);
	}

	static void Rim(PanelContainer box, Color colour)
	{
		if (box.GetThemeStylebox("panel") is StyleBoxFlat style && style.BorderColor != colour)
		{
			var own = (StyleBoxFlat)style.Duplicate();
			own.BorderColor = colour;
			box.AddThemeStyleboxOverride("panel", own);
		}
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
			rows[i].Show(foes[i].View, foes[i].Damage, s.ShowDanger && foes[i].Threat, s.HoveredUnit == foes[i].View.Id);

		var hurt = s.ShowDanger ? s.IncomingDamage : 0;
		incoming.Text = hurt > 0 ? hurt.ToString() : "À l'abri";
		incoming.ThemeTypeVariation = hurt > 0 ? "PixelBig" : "Pixel";
		incoming.Modulate = hurt > 0 ? Ui.Red : Ui.Teal;
	}
}
