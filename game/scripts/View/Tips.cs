using Arena.Core.Content;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The one tooltip, beside the pointer, and its keywords' definitions anchored beside it with no second hover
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

	/// <summary>A spell's line: its Base when it strikes, then its own text from the content.</summary>
	public static string SpellLine(SpellDef sp) => sp.Base > 0 ? $"{{teal:Base {sp.Base}}} · {sp.Text}" : sp.Text;

	void Tooltip()
	{
		var info = s.RunOpen || s.Busy ? null : s.HoverInfo();
		if (info is not { Count: > 0 } || s.Mouse is not { } mouse)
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
			tipTitle.Modulate = colour ?? Colors.White;
			var spell = s.HoverSpell;
			plate.Visible = spell is not null;
			if (spell is { } sp)
			{
				plate.Rules = s.Content.Rules;
				plate.Setup(sp.Spell, sp.Was, sp.RangeBonus);
			}
			// With a plate, the body is the glance line and what follows goes under the plate.
			var body = spell is null ? info.Skip(1) : info.Skip(1).Take(1);
			var note = spell is null ? [] : info.Skip(2).ToList();
			tipBody.Text = Ui.Rich(string.Join("\n", body));
			tipBody.Visible = body.Any();
			tipNote.Text = Ui.Rich(string.Join("\n", note));
			tipNote.Visible = note.Count > 0;
			tooltip.ResetSize();
			Define(s.HoverKeywords(info));
		}
		tooltip.Visible = true;
		var size = tooltip.GetCombinedMinimumSize();
		float x, y;
		if (HoveredPlate() is { } card)
		{
			// An offer's plate lives under the hand (it lifts, tilts, catches the light): the tooltip stands beside it.
			x = card.End.X + 4;
			if (x + size.X > Ui.W - 4)
				x = card.Position.X - size.X - 4;
			y = Math.Clamp(card.Position.Y, 4, Ui.H - 4 - size.Y);
		}
		else
		{
			x = mouse.X + 10;
			y = mouse.Y + 10;
			if (x + size.X > Ui.W - 4)
				x = mouse.X - size.X - 6;
			if (y + size.Y > Ui.H - 4)
				y = mouse.Y - size.Y - 6;
		}
		tooltip.Position = new Vector2(MathF.Round(x), MathF.Round(y));
		PlaceDefinitions(tooltip.Position, size, mouse, HoveredPlate() is not null);
	}

	/// <summary>The offer, pack or pact plate under the pointer, in this overlay's pixels; null elsewhere.</summary>
	Rect2? HoveredPlate()
	{
		for (var control = GetViewport().GuiGetHoveredControl(); control is not null; control = control.GetParentControl())
		{
			if (!control.HasMeta("tip"))
				continue;
			var tip = control.GetMeta("tip").AsString();
			if (!tip.StartsWith("offer") && tip is not ("pack" or "pact"))
				return null;
			var rect = control.GetGlobalRect();
			rect.Position -= GetGlobalRect().Position;
			return rect;
		}
		return null;
	}

	/// <summary>
	/// The run panel's keywords: each its pictogram and word in its family's colour, then its definition, as beside a
	/// tooltip.
	/// </summary>
	void KeywordGrid(Rules rules, params string[] keys)
	{
		var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
		grid.AddThemeConstantOverride("h_separation", 10);
		grid.AddThemeConstantOverride("v_separation", 3);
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

	/// <summary>
	/// Beside the tooltip, top-aligned, on the side away from the pointer. Where it doesn't fit: the other side, or,
	/// for a tooltip standing beside a plate, under the tooltip, never over the plate. Kept on screen.
	/// </summary>
	void PlaceDefinitions(Vector2 at, Vector2 size, Vector2 mouse, bool besidePlate)
	{
		if (definitions is not { Visible: true })
			return;
		var own = definitions.GetCombinedMinimumSize();
		var right = at.X >= mouse.X;
		var x = right ? at.X + size.X + 2 : at.X - own.X - 2;
		var y = at.Y;
		if (x + own.X > Ui.W - 4 || x < 4)
		{
			if (besidePlate)
				(x, y) = (at.X, at.Y + size.Y + 2);
			else
				x = right ? at.X - own.X - 2 : at.X + size.X + 2;
		}
		x = Math.Clamp(x, 4, Ui.W - 4 - own.X);
		y = Math.Clamp(y, 4, Ui.H - 4 - own.Y);
		definitions.Position = new Vector2(MathF.Round(x), MathF.Round(y));
	}
}
