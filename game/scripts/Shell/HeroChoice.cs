using Arena.Core.Content;
using Arena.Game.Fx;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The hero's choice, before a run (docs/design/pool.md §7): one card per hero (the figurine, the name, HP, AP and MP,
/// the starting bar, the trait), one click or Espace on the focused card, ←/→ between them; the last hero chosen has
/// the focus. Échap goes back. Little text: the trait's line is the only sentence.
/// </summary>
public partial class HeroChoice : Control
{
	public event Action<HeroDef>? Chosen;
	public event Action? Back;

	public required IReadOnlyList<HeroDef> Heroes { get; init; }

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		ProcessMode = ProcessModeEnum.Always;
		AddChild(Look.Veil());
		var area = Look.SafeArea();
		AddChild(area);

		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 16);
		Button? focus = null;
		foreach (var hero in Heroes)
		{
			var (panel, hit) = Card(hero);
			row.AddChild(panel);
			if (focus is null || hero.Id == Settings.Hero)
				focus = hit;
		}
		area.AddChild(row);
		Look.Middle(row);
		if (focus is not null)
			Look.Focus(focus);
	}

	/// <summary>
	/// A hero's card: a menu panel (the figurine ×3 on top), under a clear button that takes the focus and the click;
	/// focused, its rim and its name turn gold.
	/// </summary>
	(PanelContainer Panel, Button Hit) Card(HeroDef hero)
	{
		var panel = new PanelContainer { ThemeTypeVariation = "MenuPanel", CustomMinimumSize = new Vector2(150, 0) };
		var rest = (StyleBoxFlat)GD.Load<Theme>("res://ui/theme.tres").GetStylebox("panel", "MenuPanel").Duplicate();
		var lit = (StyleBoxFlat)rest.Duplicate();
		lit.BorderColor = Ui.Gold;
		panel.AddThemeStyleboxOverride("panel", rest);
		var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin, MouseFilter = MouseFilterEnum.Ignore };
		column.AddThemeConstantOverride("separation", 6);

		var sprite = Art.Sprite(Art.HeroSprite(hero.Id));
		column.AddChild(new TextureRect
		{
			Texture = sprite,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = TextureFilterEnum.Nearest,
			CustomMinimumSize = new Vector2(sprite.GetWidth(), sprite.GetHeight()) * 3,
			MouseFilter = MouseFilterEnum.Ignore,
		});
		var name = new Label { Text = hero.Name.ToUpperInvariant(), ThemeTypeVariation = "PixelBig", HorizontalAlignment = HorizontalAlignment.Center };
		column.AddChild(name);

		var stats = Row(8);
		stats.AddChild(Stat("heart", hero.Hp, Ui.Red));
		stats.AddChild(Stat("gem", hero.ActionPoints, Ui.Gold));
		stats.AddChild(Stat("boot", hero.MovementPoints, Ui.Blue));
		column.AddChild(stats);

		var bar = Row(2);
		foreach (var spell in hero.Bar)
			bar.AddChild(Picture(Art.SpellEmblem(spell)));
		column.AddChild(bar);

		if (hero.Trait is { } trait)
		{
			var line = Row(4);
			line.AddChild(Picture(Art.RelicEmblem(trait)));
			var label = new Label { Text = trait.Name, ThemeTypeVariation = "Pixel", VerticalAlignment = VerticalAlignment.Center };
			label.AddThemeColorOverride("font_color", Ui.Gold);
			line.AddChild(label);
			column.AddChild(line);
			var text = new Label
			{
				Text = KeywordText.Plain(trait.Text),
				ThemeTypeVariation = "PixelDim",
				HorizontalAlignment = HorizontalAlignment.Center,
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
				CustomMinimumSize = new Vector2(134, 0),
			};
			column.AddChild(text);
		}

		panel.AddChild(column);
		var hit = new Button { Flat = true, FocusMode = FocusModeEnum.All };
		hit.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		hit.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		panel.AddChild(hit);
		hit.MouseEntered += () => hit.GrabFocus();
		hit.FocusEntered += Look.Hover;
		hit.FocusEntered += () =>
		{
			panel.AddThemeStyleboxOverride("panel", lit);
			name.AddThemeColorOverride("font_color", Ui.Gold);
		};
		hit.FocusExited += () =>
		{
			panel.AddThemeStyleboxOverride("panel", rest);
			name.RemoveThemeColorOverride("font_color");
		};
		hit.Pressed += () =>
		{
			Look.Audio?.Cue("click");
			Settings.Set("hero", hero.Id);
			Chosen?.Invoke(hero);
		};
		return (panel, hit);
	}

	static HBoxContainer Row(int separation)
	{
		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", separation);
		return row;
	}

	static TextureRect Picture(Texture2D texture) => new()
	{
		Texture = texture,
		StretchMode = TextureRect.StretchModeEnum.KeepCentered,
		CustomMinimumSize = new Vector2(18, 18),
		MouseFilter = MouseFilterEnum.Ignore,
	};

	static HBoxContainer Stat(string glyph, int value, Color colour)
	{
		var box = Row(3);
		box.AddChild(new TextureRect { Texture = Glyphs.Texture(glyph, colour, 1), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(8, 12), MouseFilter = MouseFilterEnum.Ignore });
		var label = new Label { Text = value.ToString(), ThemeTypeVariation = "Pixel" };
		label.AddThemeColorOverride("font_color", colour);
		box.AddChild(label);
		return box;
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (!e.IsActionPressed("ui_cancel"))
			return;
		Look.Audio?.Cue("back");
		Back?.Invoke();
		GetViewport().SetInputAsHandled();
	}
}
