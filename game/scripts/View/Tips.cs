using Arena.Core.Content;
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

	PanelContainer? definitions;
	VBoxContainer? definitionList;

	void Tooltip()
	{
		var info = s.RunOpen || s.Busy ? null : s.HoverInfo();
		if (info is not { Count: > 0 } || s.Mouse is null)
		{
			tooltip.Visible = false;
			if (definitions is not null)
				definitions.Visible = false;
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
			tipTier = colour is null ? TipTier() : Arena.Game.Fx.Tactile.Tier.Common;
			tipTitle.Modulate = colour ?? Colors.White;
			Mark(s.HoverKind(), s.HoverRare());
			tipBody.Text = Ui.Rich(string.Join("\n", info.Skip(1)));
			tipBody.Visible = info.Count > 1;
			Wrap(tipBody);
			tooltip.ResetSize();
			Define(info.SelectMany(Keywords.In).Distinct().ToList());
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
			Stack(4, Math.Min(8, TipBounds.End.Y - height));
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
		// The wide deal leaves a reading column on the left. Keep the equipped hand and the skip button visible.
		if (anchor.Size.X >= 110 && anchor.Size.Y >= 148 && s.Between)
		{
			if (width <= 166 && height <= 288)
			{
				float y = Math.Min(96, 300 - height);
				Stack(8, y);
				if (neighbours.All(rect => !rect.Intersects(new Rect2(8, y, width, height))))
					return;
			}
		}
		var placed = TipPlace.Place(anchor, size, defs, TipBounds, clear);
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
				: s.Run.Doors[door].Reward == Arena.Core.Content.Reward.Rare ? Arena.Game.Fx.Tactile.Tier.Rare : Arena.Game.Fx.Tactile.Tier.Common;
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
			var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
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
		}
		markKind = kind;
		markRare = rare;
		kindMark.Visible = kind is not null;
		kindMark.QueueRedraw();
	}

	/// <summary>Where tooltips may stand: the screen's 640×360, a margin in.</summary>
	public static readonly Rect2 TipBounds = new(4, 4, Ui.W - 8, Ui.H - 8);

	/// <summary>A tooltip's text wider than this wraps.</summary>
	const int TipWidth = 146;

	/// <summary>A tooltip line at its own width up to <see cref="TipWidth"/>, wrapped past it.</summary>
	static void Wrap(RichTextLabel label)
	{
		label.AutowrapMode = TextServer.AutowrapMode.Off;
		label.CustomMinimumSize = Vector2.Zero;
		if (label.GetContentWidth() <= TipWidth)
			return;
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		label.CustomMinimumSize = new Vector2(TipWidth, 0);
	}

	/// <summary>
	/// What the tooltip is about, in this overlay's pixels, and what it must leave in sight beside it: a choice's
	/// fellow choices, a slot's or a relic's fellows. The hovered control (its tip or unit), else the board's cell (a
	/// figurine stands up out of it), else the pointer.
	/// </summary>
	internal (Rect2 Anchor, List<Rect2> Neighbours) TipAnchor(Vector2 mouse)
	{
		for (var control = GetViewport().GuiGetHoveredControl(); control is not null; control = control.GetParentControl())
		{
			if (!control.HasMeta("tip") && !control.HasMeta("unit"))
				continue;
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
		foreach (var c in new Control[] { shown, rest, reroll, confirm, nextFight, boss })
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
			var define = Keywords.Bare(Keywords.Define(id, rules));
			var rich = Rich($"{char.ToUpperInvariant(define[0])}{define[1..]}");
			rich.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			grid.AddChild(rich);
		}
		into.AddChild(grid);
	}

	/// <summary>Fills the definitions' panel with the first keywords, each its pictogram, word and few words.</summary>
	void Define(IReadOnlyList<string> keys)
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
		foreach (var child in definitionList!.GetChildren())
		{
			definitionList.RemoveChild(child);
			child.QueueFree();
		}
		foreach (var id in keys.Take(MaxDefinitions))
		{
			// The word as a title, its definition under it.
			var define = Keywords.Bare(Keywords.Define(id, s.Fight.Rules));
			var text = $"{{{id}|{Keywords.Word(id)}}}\n{char.ToUpperInvariant(define[0])}{define[1..]}";
			definitionList.AddChild(new RichTextLabel
			{
				BbcodeEnabled = true,
				Text = Ui.Rich(text),
				FitContent = true,
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
				CustomMinimumSize = new Vector2(DefinitionWidth, 0),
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
		foreach (var (name, rect) in rects)
		{
			if (s.Between && anchor.Size.X >= 110 && anchor.Size.Y >= 148 && rect.End.Y > 304)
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
