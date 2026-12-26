using Arena.Core.Runs;
using Arena.Game.Shell;
using Arena.Game.View;
using Godot;
using static Arena.Game.Lab.CombatInspection;

namespace Arena.Game.Lab;

/// <summary>A paused, read-only view. Resolve forecasts on demand, never during playback.</summary>
internal sealed partial class InspectorPanel : Control
{
	readonly GridContainer rows = new() { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
	readonly ScrollContainer scroll = new()
	{
		SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
	};
	readonly List<Button> tabs = [];
	Action close = null!;
	CombatInspection inspection = null!;
	bool invincible;
	Page page;

	internal void Open(CombatInspection combat, Run run, Action cancel)
	{
		(inspection, invincible, close) = (combat, run.Invincible, cancel);
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(Look.Veil());
		var area = Look.SafeArea();
		AddChild(area);
		var panel = new PanelContainer { ThemeTypeVariation = "MenuPanel", CustomMinimumSize = new(596, 324) };
		area.AddChild(panel);
		var body = new VBoxContainer();
		panel.AddChild(body);
		var header = new HBoxContainer();
		body.AddChild(header);
		header.AddChild(new Label { Text = "Combat", ThemeTypeVariation = "PixelBig" });
		var fighting = run.Status == RunStatus.Fighting;
		header.AddChild(new Label
		{
			Text = $"   Salle {run.FightIndex + 1}   /   Tour {combat.Fight.Turn}" + (fighting ? "" : "   /   Terminée"),
			ThemeTypeVariation = "PixelDim", SizeFlagsHorizontal = SizeFlags.ExpandFill
		});
		var back = new Button { Text = "Reprendre   F3", ThemeTypeVariation = "GoldButton" };
		header.AddChild(back);
		back.Pressed += close;

		var nav = new HBoxContainer();
		body.AddChild(nav);
		void Tab(Page target, string name)
		{
			var button = new Button { Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
			tabs.Add(button);
			nav.AddChild(button);
			button.Pressed += () => Present(target);
		}
		Tab(Page.State, "État");
		Tab(Page.Cast, "Dernier sort");
		Tab(Page.Transition, "Fin de tour passée");
		if (fighting)
			Tab(Page.Forecast, "Si je finis mon tour");
		body.AddChild(new HSeparator());
		body.AddChild(scroll);
		scroll.AddChild(rows);
		body.AddChild(new HSeparator());
		body.AddChild(new Label
		{
			Text = "Gauche / droite   Onglets       Haut / bas   Défiler       Échap   Fermer",
			ThemeTypeVariation = "PixelDim"
		});
		Present(Page.State);
		Look.Middle(panel);
	}

	void Present(Page next)
	{
		page = next;
		for (var i = 0; i < tabs.Count; i++)
			tabs[i].ThemeTypeVariation = i == (int)next ? "GoldButton" : "Button";
		foreach (var child in rows.GetChildren())
		{
			rows.RemoveChild(child);
			child.QueueFree();
		}
		scroll.ScrollVertical = 0;
		var lines = inspection.Read(page, invincible).ToList();
		foreach (var row in lines)
		{
			var colour = row.Ink switch
			{
				Ink.Heading => Ui.Teal, Ink.Hit => Ui.Gold, Ink.Cost => Ui.Red, _ => Ui.Text
			};
			Cell(row.Label, row.Ink == Ink.Plain ? Ui.Dim : colour, 148);
			Cell(row.Value, colour, 0);
		}
		if (OS.GetCmdlineUserArgs().Contains("--trace"))
			GD.Print($"lab inspector: {page} / {string.Join(" | ", lines.Select(r => $"{r.Label}   {r.Value}"))}");
	}

	void Cell(string text, Color colour, int width)
	{
		var label = new Label
		{
			Text = text, ThemeTypeVariation = "Pixel", CustomMinimumSize = new(width, 0),
			SizeFlagsHorizontal = width == 0 ? SizeFlags.ExpandFill : SizeFlags.Fill,
			SizeFlagsVertical = SizeFlags.ShrinkBegin, AutowrapMode = TextServer.AutowrapMode.WordSmart
		};
		label.AddThemeColorOverride("font_color", colour);
		rows.AddChild(label);
	}

	public override void _Input(InputEvent e)
	{
		if (e is not InputEventKey { Pressed: true } key)
			return;
		switch (key.Keycode)
		{
			case Key.Escape or Key.F3 when !key.Echo:
				close();
				break;
			case Key.Left or Key.Right when !key.Echo:
				Present((Page)(((int)page + tabs.Count + (key.Keycode == Key.Right ? 1 : -1)) % tabs.Count));
				break;
			case Key.Up or Key.Down:
				scroll.ScrollVertical += key.Keycode == Key.Down ? 30 : -30;
				break;
			default: return;
		}
		GetViewport().SetInputAsHandled();
	}
}
