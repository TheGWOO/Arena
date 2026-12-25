using Arena.Core.Content;
using Arena.Core.Fights;
using Godot;
using PlateKind = Arena.Game.Fx.Plate.Kind;

namespace Arena.Game.View;

/// <summary>
/// The one tooltip, beside what the pointer is over (<see cref="TipPlace"/>), and its keywords' definitions anchored beside it with no second hover
/// (docs/design/keywords.md). The lines are <see cref="FightScreen.HoverInfo"/>'s.
/// </summary>
sealed partial class Overlay
{
	/// <summary>At most this many definitions beside a tooltip: past it, a wall of text.</summary>
	const int MaxDefinitions = 3;

	/// <summary>The definitions' width, in canvas pixels.</summary>
	const int DefinitionWidth = 148;

	// Fit the inspected opponent in the left rail without covering its reach on the board.
	const int EnemyWidth = 130;

	PanelContainer? definitions;
	VBoxContainer? definitionList;
	Control enemyHeader = null!;
	Unit? inspected;
	readonly StyleBoxFlat enemyPanel = new()
	{
		BgColor = new Color("1d1020"),
		BorderColor = Hud.Line, BorderWidthBottom = 1,
		ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 4, ContentMarginBottom = 6,
		ExpandMarginLeft = 4, ExpandMarginRight = 4, ExpandMarginTop = 4,
	};

	void Tooltip()
	{
		Unit? enemy = null;
		var info = s.RunOpen || s.Busy ? null : s.HoverInfo(out enemy);
		if (info is not { Count: > 0 } || s.Mouse is null)
		{
			tooltip.Visible = false;
			if (definitions is not null)
				definitions.Visible = false;
			tipKey = null;
			return;
		}
		var margin = s.Between ? dealMargin : 0;
		var key = $"{margin}:{enemy?.Def.Id}:{enemy?.Hp}\n" + string.Join("\n", info);
		if (key != tipKey)
		{
			tipKey = key;
			// The title is a plain label: its tags go, the first one's colour stays.
			var (title, colour) = Ui.Plain(info[0]);
			tipTitle.Text = title;
			tipTier = colour is null ? TipTier() : Arena.Game.Fx.Tactile.Tier.Common;
			tipTitle.Modulate = colour ?? Colors.White;
			Mark(s.HoverKind(), s.HoverRare());
			Inspect(enemy);
			tipBody.Text = Ui.Rich(string.Join("\n", info.Skip(1)));
			tipBody.Visible = info.Count > 1;
			// Leave room for the lifted print, the screen inset and the tooltip's own padding.
			var room = margin == 0 ? DefinitionWidth : Math.Min(DefinitionWidth, margin - 8 - 4 - 12);
			if (enemy is null)
				FitTipTitle(title, room);
			else
				room = EnemyWidth;
			Wrap(tipBody, Math.Min(TipWidth, room));
			tooltip.ResetSize();
			Define(info.SelectMany(Keywords.In).Distinct().ToList(), room);
		}
		tooltip.Visible = true;
		// a tier above common names it in its colour (the legendary's turns with its prism)
		if (tipTier != Arena.Game.Fx.Tactile.Tier.Common)
			tipTitle.Modulate = Arena.Game.Fx.Tactile.TierColour(tipTier, Time.GetTicksMsec() / 1000.0) with { A = 1 };
		PlaceTip();
	}

	// RichTextLabel can finish wrapping after the frame's regular layout pass.
	void PlaceTip()
	{
		if (!tooltip.Visible || s.Mouse is not { } mouse)
			return;
		var size = tooltip.Size.Max(tooltip.GetCombinedMinimumSize());
		var defs = definitions is { Visible: true } ? definitions.Size.Max(definitions.GetCombinedMinimumSize()) : Vector2.Zero;
		var (anchor, neighbours) = TipAnchor(mouse);
		// Inspect pieces from either the queue or the board without covering their reach.
		float height = size.Y + (defs == Vector2.Zero ? 0 : TipPlace.Inner + defs.Y);
		float width = Math.Max(size.X, defs.X);
		if (BoardTip && width <= 166 && height <= TipBounds.Size.Y)
		{
			Stack(4, Math.Min(inspected is null ? 8 : 4, TipBounds.End.Y - height));
			return;
		}
		// Spare pieces and the other offers even when hovering a different group, e.g. the player's hand.
		var clear = new List<Rect2>(neighbours);
		if (s.Planning && !s.Between)
		{
			foreach (var unit in s.AllViews().Where(u => !u.Dead && !u.Gone))
				clear.Add(new Rect2(Stage.Foot(unit) - new Vector2(22, 32), new Vector2(44, 44)));
			foreach (var cell in s.ShownRocks)
				clear.Add(new Rect2(Ui.CellCentre(cell.X, cell.Y) - new Vector2(16, 16), new Vector2(32, 32)));
		}
		if (s.Between)
			clear.AddRange(Choices().Select(Local));
		// Read beside the nearest choice. The paid pack occupies the right, the purse and relics the top left.
		if (s.Between && dealMargin > 0 && width <= dealMargin - 8)
		{
			float left = TipBounds.Position.X, right = TipBounds.End.X - width;
			var leftTop = s.Run.Relics.Count == 0 ? 36 : s.Hud.RelicCentre(s.Run.Relics.Count - 1).Y - GetGlobalRect().Position.Y + 16;
			var preferLeft = anchor.GetCenter().X < ChoiceCentre && leftTop + size.Y <= 300;
			var (near, far) = preferLeft ? (left, right) : (right, left);
			bool Fits(float x, float y, float h)
			{
				var rect = new Rect2(x, y, width, h);
				return y >= TipBounds.Position.Y && !anchor.Intersects(rect) && clear.All(n => !n.Intersects(rect));
			}
			foreach (var x in new[] { near, far })
			{
				float y = Math.Min(82, 300 - height);
				if (x == left && y < leftTop)
				{
					if (leftTop + height <= 300)
						y = leftTop;
					else if (Fits(right, y, height))
						continue;
				}
				if (Fits(x, y, height))
				{
					Stack(x, y);
					return;
				}
			}
			// A reward with several keywords can use both margins.
			var top = Math.Min(82, 300 - Math.Max(size.Y, defs.Y));
			if (definitions is { Visible: true } && Fits(near, top, size.Y) && Fits(far, top, defs.Y))
			{
				tooltip.Position = new Vector2(near, top);
				definitions.Position = new Vector2(far, top);
				return;
			}
		}
		// On the short shelves leave the purse, the hand and the active purchase visible together.
		var compact = s.Between && dealMargin == 0;
		var bounds = compact ? new Rect2(4, 34, Ui.W - 8, 266) : TipBounds;
		var placed = TipPlace.Place(anchor, size, defs, bounds, clear);
		if (compact && placed.Covered > 0)
			placed = TipPlace.Place(anchor, size, defs, TipBounds, clear);
		if (placed.Covered > 0)
			placed = TipPlace.Place(anchor, size, defs, TipBounds, neighbours);
		tooltip.Position = placed.Tip.Position;
		if (definitions is { Visible: true })
			definitions.Position = placed.Defs.Position;

		void Stack(float x, float y)
		{
			tooltip.Position = new Vector2(x, y);
			if (definitions is { Visible: true })
				definitions.Position = new Vector2(x, y + size.Y + TipPlace.Inner);
		}
	}

	bool BoardTip => s.Planning && !s.Between && s.HoverUi is null && (s.HoveredUnit is not null || s.Hovered is not null);

	Arena.Game.Fx.Tactile.Tier tipTier;

	/// <summary>The tier of what the tooltip is about: the card under the pointer's, a held relic's; common for the rest.</summary>
	Arena.Game.Fx.Tactile.Tier TipTier()
	{
		if (offers.GetChildren().OfType<OfferCard>().FirstOrDefault(c => c.Hand.Hovered) is { Hand.Rarity: not Arena.Game.Fx.Tactile.Tier.Common } card)
			return card.Hand.Rarity;
		if (s.HoverUi is { } r && r.StartsWith("relic") && int.TryParse(r[5..], out var i) && i < s.Run.Relics.Count)
			return Hud.TierOf(s.Run.Relics[i]);
		// a door: the best its loot holds, a legendary when its boss promises one
		if (s.HoverUi is { } d && d.StartsWith("door") && int.TryParse(d[4..], out var door) && door < s.Run.Doors.Count)
			return s.Run.LegendaryPromised(s.Run.Doors[door]) ? Arena.Game.Fx.Tactile.Tier.Legendary
				: s.Run.Doors[door].LootKind == Arena.Core.Content.Reward.Rare ? Arena.Game.Fx.Tactile.Tier.Rare : Arena.Game.Fx.Tactile.Tier.Common;
		return Arena.Game.Fx.Tactile.Tier.Common;
	}

	/// <summary>The header's token of the kind (graphic-grammar.md, "The tooltip's anatomy"), left of the name.</summary>
	Control? kindMark;

	PlateKind? markKind;

	bool markRare;

	/// <summary>The kind's token before the title, art's 11×14; none for what has no kind (a unit, a cell, the HUD's numbers).</summary>
	void Mark(PlateKind? kind, bool rare)
	{
		if (kindMark is null)
		{
			tooltip.Resized += PlaceTip;
			tipTitle.AddThemeFontOverride("font", Hud.Display);
			tipTitle.AddThemeFontSizeOverride("font_size", 11);
			tipTitle.AddThemeColorOverride("font_color", Hud.Paper);
			var row = new BoxContainer { MouseFilter = MouseFilterEnum.Ignore };
			row.AddThemeConstantOverride("separation", 4);
			var column = tipTitle.GetParent();
			column.AddChild(row);
			column.MoveChild(row, tipTitle.GetIndex());
			tipTitle.Reparent(row, false);
			kindMark = new Control { CustomMinimumSize = new Vector2(11, 14), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
			kindMark.Draw += () =>
			{
				if (markKind is { } k)
					Arena.Game.Fx.Plate.KindToken(kindMark, k, new Rect2(Vector2.Zero, kindMark.Size), markRare, shadow: 0);
			};
			row.AddChild(kindMark);
			row.MoveChild(kindMark, 0);
			enemyHeader = new Control
			{
				CustomMinimumSize = new Vector2(EnemyWidth, 58),
				TextureFilter = TextureFilterEnum.LinearWithMipmaps,
				MouseFilter = MouseFilterEnum.Ignore,
			};
			enemyHeader.Draw += DrawEnemy;
			row.AddChild(enemyHeader);
		}
		markKind = kind;
		markRare = rare;
		kindMark.Visible = kind is not null;
		kindMark.QueueRedraw();
	}

	// A single opaque panel takes the hero's place during inspection from the board or initiative.
	void Inspect(Unit? enemy)
	{
		inspected = enemy;
		tipTitle.Visible = enemy is null;
		enemyHeader.Visible = enemy is not null;
		InspectionStyle(tooltip);
		if (enemy is not null)
			enemyHeader.QueueRedraw();
	}

	void InspectionStyle(PanelContainer panel)
	{
		if (inspected is not null)
			panel.AddThemeStyleboxOverride("panel", enemyPanel);
		else if (panel.HasThemeStyleboxOverride("panel"))
			panel.RemoveThemeStyleboxOverride("panel");
	}

	void DrawEnemy()
	{
		if (inspected is not { } foe)
			return;
		var portrait = Fx.Art.Portrait(foe.Def.Id);
		Fx.Prints.Draw(enemyHeader, portrait, new Rect2(68, 0, 62, 58));
		var name = foe.Def.Name;
		var size = Hud.Display.GetStringSize(name, fontSize: 13).X <= 66 ? 13 : 11;
		Ui.Write(enemyHeader, name, 0, 17, size, Hud.Paper, align: HorizontalAlignment.Left);
		Ui.Glyph(enemyHeader, "heart", 0, 33, Hud.Hot, 2);
		Ui.Write(enemyHeader, Ui.Number(foe.Hp), 18, 39, foe.Hp >= 1000 ? 11 : 16, Hud.Paper, align: HorizontalAlignment.Left);
	}

	// A long single word (Transposition, Fragmentation) needs the whole line beside three rewards.
	void FitTipTitle(string title, int width)
	{
		var row = tipTitle.GetParent<BoxContainer>();
		var narrow = width < DefinitionWidth;
		row.Vertical = narrow && kindMark!.Visible && title.Split(' ').Any(word => Hud.Display.GetStringSize(word, fontSize: 11).X > width - 15);
		tipTitle.AutowrapMode = narrow ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
		tipTitle.CustomMinimumSize = narrow ? new Vector2(width - (kindMark!.Visible && !row.Vertical ? 15 : 0), 0) : Vector2.Zero;
	}

	/// <summary>Where tooltips may stand: the screen's 640×360, a margin in.</summary>
	public static readonly Rect2 TipBounds = new(4, 4, Ui.W - 8, Ui.H - 8);

	/// <summary>A tooltip's text wider than this wraps.</summary>
	const int TipWidth = 146;

	/// <summary>A tooltip line at its own width up to <see cref="TipWidth"/>, wrapped past it.</summary>
	static void Wrap(RichTextLabel label, int width)
	{
		label.AutowrapMode = TextServer.AutowrapMode.Off;
		label.CustomMinimumSize = Vector2.Zero;
		if (width == TipWidth && label.GetContentWidth() <= width)
			return;
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		label.CustomMinimumSize = new Vector2(width, 0);
		if (width < TipWidth)
			label.Size = label.CustomMinimumSize;
	}

	/// <summary>
	/// What the tooltip is about, in this overlay's pixels, and what it must leave in sight beside it: a choice's
	/// fellow choices, a slot's or a relic's fellows. The hovered control (its tip or unit), else the board's cell (a
	/// figurine stands up out of it), else the pointer.
	/// </summary>
	internal (Rect2 Anchor, List<Rect2> Neighbours) TipAnchor(Vector2 mouse)
	{
		// The medallion lights up the spells below it. Keep the whole hand readable.
		if (!s.Between && s.HoverUi == "trait")
			return (new Rect2(0, 0, 150, 226), []);
		for (var control = GetViewport().GuiGetHoveredControl(); control is not null; control = control.GetParentControl())
		{
			if (!control.HasMeta("tip") && !control.HasMeta("unit"))
				continue;
			if (control.GetParent() is OfferCard parent)
				control = parent;
			var choices = Choices();
			var fellows = choices.Contains(control) ? choices
				: control.GetParent().GetChildren().OfType<Control>().Where(c => c.HasMeta("tip") && c.IsVisibleInTree());
			return (Local(control), fellows.Where(c => c != control).Select(Local).ToList());
		}
		if (s.Hovered is { } cell)
			return (new Rect2(Ui.CellCentre(cell.X, cell.Y) - new Vector2(26, 29), new Vector2(52, 54)), []);
		return (new Rect2(mouse - new Vector2(6, 6), new Vector2(12, 12)), []);
	}

	/// <summary>The choices on screen between two fights: the offers, the plate shown beside them, the services.</summary>
	List<Control> Choices()
	{
		var list = offers.GetChildren().OfType<Control>().Where(c => c.IsVisibleInTree()).ToList();
		foreach (var c in new Control[] { shown, rest, reroll, confirm, destination, counter, caution, sideTitle, sideNote })
		{
			if (c.IsVisibleInTree() && c is not Label { Text: "" })
				list.Add(c);
		}
		return list;
	}

	/// <summary>A control's rectangle in this overlay's pixels.</summary>
	internal Rect2 Local(Control control)
	{
		var rect = control.GetGlobalRect();
		rect.Position -= GetGlobalRect().Position;
		return rect;
	}

	/// <summary>
	/// The run panel's keywords: each its pictogram and word in its family's colour, then its definition, as beside a
	/// tooltip.
	/// </summary>
	void KeywordGrid(Rules rules, params string[] keys)
	{
		var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
		grid.AddThemeConstantOverride("h_separation", 10);
		grid.AddThemeConstantOverride("v_separation", 1);
		foreach (var id in keys)
		{
			var key = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
			key.AddThemeConstantOverride("separation", 3);
			key.AddChild(new TextureRect { Texture = Keywords.Glyph(id), StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Ignore });
			key.AddChild(new Label { Text = Keywords.Word(id), ThemeTypeVariation = "Pixel", Modulate = Keywords.Colour(id) });
			grid.AddChild(key);
			var define = Keywords.Bare(Keywords.Define(id, rules, s.Draft));
			var rich = Rich($"{char.ToUpperInvariant(define[0])}{define[1..]}");
			rich.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			grid.AddChild(rich);
		}
		into.AddChild(grid);
	}

	/// <summary>Fills the definitions' panel with the first keywords, each its pictogram, word and few words.</summary>
	void Define(IReadOnlyList<string> keys, int width)
	{
		if (definitions is null)
		{
			definitions = new PanelContainer { ThemeTypeVariation = "Tooltip", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
			definitions.Resized += PlaceTip;
			definitionList = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
			definitionList.AddThemeConstantOverride("separation", 3);
			definitions.AddChild(definitionList);
			AddChild(definitions);
			MoveChild(definitions, tooltip.GetIndex());
		}
		InspectionStyle(definitions);
		foreach (var child in definitionList!.GetChildren())
		{
			definitionList.RemoveChild(child);
			child.QueueFree();
		}
		foreach (var id in keys.Take(MaxDefinitions))
		{
			// The word as a title, its definition under it.
			var define = Keywords.Bare(Keywords.Define(id, s.Fight.Rules, s.Draft));
			var text = $"{{{id}|{Keywords.Word(id)}}}\n{char.ToUpperInvariant(define[0])}{define[1..]}";
			definitionList.AddChild(new RichTextLabel
			{
				BbcodeEnabled = true,
				Text = Ui.Rich(text),
				FitContent = true,
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
				CustomMinimumSize = new Vector2(width, 0),
				Size = new Vector2(width, 0),
				ScrollActive = false,
				MouseFilter = MouseFilterEnum.Ignore,
			});
		}
		definitions.Visible = keys.Count > 0;
		definitions.ResetSize();
	}

	internal bool TipShown => tooltip.Visible;

	/// <summary>
	/// The shown tooltip against its rule, for the tips check (<c>--play tips</c>): on the screen, over neither the
	/// hovered thing nor its neighbours. Null when none is shown or it keeps the rule.
	/// </summary>
	internal string? TipProblem()
	{
		if (!tooltip.Visible || s.Mouse is not { } mouse)
			return null;
		var (anchor, neighbours) = TipAnchor(mouse);
		var rects = new List<(string Name, Rect2 Rect)> { ("tooltip", tooltip.GetRect()) };
		if (definitions is { Visible: true })
			rects.Add(("definitions", definitions.GetRect()));
		if (s.Between && dealMargin > 0)
		{
			// Check the actual edges at rest, including the gaps. A half pixel is just integer rounding.
			var cards = offers.GetChildren().OfType<OfferCard>().ToArray();
			var centre = (cards.Min(c => c.Position.X) + cards.Max(c => c.Position.X + c.Width)) / 2;
			if (Math.Abs(centre - Ui.W / 2) > .5f || new[] { heading, detail }.Any(h => h.GetRect().GetCenter().X != Ui.W / 2))
				return $"deal centred at {centre}, title at {heading.GetRect().GetCenter().X}, subtitle at {detail.GetRect().GetCenter().X}";
			// With both margins free, an outer choice should read on its own side.
			if (anchor.Size.X >= 110 && anchor.Size.Y >= 148 && !shown.Visible && s.Run.Relics.Count == 0
				&& rects.Max(r => r.Rect.End.Y) - rects.Min(r => r.Rect.Position.Y) <= 300 - 36
				&& (anchor.End.X <= centre && tooltip.Position.X > centre || anchor.Position.X >= centre && tooltip.Position.X < centre))
				return $"tooltip across the deal from {anchor}";
			neighbours.AddRange(Choices().Select(Local));
		}
		if (rects.Count == 2 && rects[0].Rect.Intersects(rects[1].Rect))
			return "tooltip covers its keyword definitions";
		foreach (var (name, rect) in rects)
		{
			if (s.Between && (dealMargin > 0 || anchor.Size.X >= 110 && anchor.Size.Y >= 148) && rect.End.Y > 304)
				return $"{name} {rect} covers the hand during a wide deal";
			if (BoardTip && rect.End.X > AmberGrid.At(0, Ui.N).X)
				return $"{name} {rect} covers the board during inspection";
			if (!TipBounds.Encloses(rect))
				return $"{name} {rect} leaves the screen";
			if (TipPlace.Overlap(rect, anchor) > 0)
				return $"{name} {rect} covers the hovered {anchor}";
			if (neighbours.FirstOrDefault(n => TipPlace.Overlap(rect, n) > 0) is var n && n != default)
				return $"{name} {rect} covers a neighbour {n}";
		}
		return null;
	}
}
