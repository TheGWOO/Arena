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
				plate.Setup(sp.Spell, sp.Was, sp.RangeBonus);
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
		var x = mouse.X + 10;
		var y = mouse.Y + 10;
		if (x + size.X > Ui.W - 4)
			x = mouse.X - size.X - 6;
		if (y + size.Y > Ui.H - 4)
			y = mouse.Y - size.Y - 6;
		tooltip.Position = new Vector2(MathF.Round(x), MathF.Round(y));
		PlaceDefinitions(tooltip.Position, size, mouse);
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
			var text = $"{{{id}|{Keywords.Word(id)}}} {Keywords.Bare(Keywords.Define(id, s.Fight.Rules))}";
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

	/// <summary>Beside the tooltip, top-aligned, on the side away from the pointer when it fits; kept on screen.</summary>
	void PlaceDefinitions(Vector2 at, Vector2 size, Vector2 mouse)
	{
		if (definitions is not { Visible: true })
			return;
		var own = definitions.GetCombinedMinimumSize();
		var right = at.X >= mouse.X;
		var x = right ? at.X + size.X + 2 : at.X - own.X - 2;
		if (x + own.X > Ui.W - 4 || x < 4)
			x = right ? at.X - own.X - 2 : at.X + size.X + 2;
		x = Math.Clamp(x, 4, Ui.W - 4 - own.X);
		var y = Math.Clamp(at.Y, 4, Ui.H - 4 - own.Y);
		definitions.Position = new Vector2(MathF.Round(x), MathF.Round(y));
	}
}
