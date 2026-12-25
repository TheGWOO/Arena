using Arena.Game.Fx;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The run's end, over its last picture: the word stamped (gold VICTOIRE or red DÉFAITE), the run in three figures
/// (fights, best turn, gold; in the endless climb, its stage), then again (Espace) or the menu (Échap). After the final
/// boss, Espace climbs on into the endless climb instead (docs/design/climb.md). What the run's bosses opened stands
/// under the figures: each archetype's sign on its enamel, each hero's figure (docs/design/pool.md §9.2). Keys answer after
/// <see cref="LockMs"/>, so a key held from the last fight does not skip it.
/// </summary>
public partial class EndCard : Control
{
	public const int LockMs = 350;

	public event Action? Again;
	public event Action? ClimbOn;
	public event Action? ToMenu;

	public required FightScreen.RunOutcome Outcome { get; init; }

	/// <summary>The hero beat the final boss and lives: Espace climbs on.</summary>
	public bool CanClimbOn { get; init; }

	/// <summary>The endless climb's stage reached, from 1; 0 if the run never got there.</summary>
	public int EndlessStage { get; init; }

	/// <summary>The archetypes and heroes this run's bosses just opened.</summary>
	public IReadOnlyList<Arena.Core.Content.ArchetypeDef> Opened { get; init; } = [];
	public IReadOnlyList<Arena.Core.Content.HeroDef> HeroesOpened { get; init; } = [];

	Button again = null!;
	ulong openedAt;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		ProcessMode = ProcessModeEnum.Always;
		openedAt = Time.GetTicksMsec();
		AddChild(Look.Veil());
		var area = Look.SafeArea();
		AddChild(area);

		var won = Outcome.Won;
		var word = new Label { Text = won ? "VICTOIRE" : "DÉFAITE", ThemeTypeVariation = "PixelHuge", HorizontalAlignment = HorizontalAlignment.Center };
		word.AddThemeColorOverride("font_color", won ? Ui.Gold : Ui.Red);
		word.AddThemeColorOverride("font_shadow_color", Colors.Black);
		word.AddThemeConstantOverride("shadow_offset_y", 3);
		var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		column.AddThemeConstantOverride("separation", 14);
		column.AddChild(word);
		var stats = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		stats.AddThemeConstantOverride("separation", 18);
		stats.AddChild(EndlessStage > 0
			? Stat("inf", EndlessStage.ToString(), Ui.Gold)
			: Stat("flag", $"{Outcome.FightsWon}/{Outcome.Fights}", Ui.Text));
		if (Outcome.BestTurn > 0)
			stats.AddChild(Stat("explosion", Ui.Number(Outcome.BestTurn), Ui.Gold));
		stats.AddChild(Stat("coin", Outcome.Gold.ToString(), Ui.Gold));
		column.AddChild(stats);
		if (Outcome.Discoveries != default)
		{
			var signs = new Control { CustomMinimumSize = new Vector2(328, 32), MouseFilter = MouseFilterEnum.Ignore };
			signs.Draw += () => Outcome.Discoveries.Draw(signs, MathF.Round(signs.Size.X / 2), 16);
			column.AddChild(signs);
		}
		var opened = Unlocked();
		if (opened is not null)
		{
			var caption = new Label { Text = "À LA PROCHAINE PARTIE", HorizontalAlignment = HorizontalAlignment.Center };
			caption.AddThemeFontOverride("font", Hud.Detail);
			caption.AddThemeFontSizeOverride("font_size", 10);
			caption.AddThemeColorOverride("font_color", Hud.Quiet);
			column.AddChild(caption);
			column.AddChild(opened);
		}
		var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		actions.AddThemeConstantOverride("separation", 8);
		again = Look.Slab(CanClimbOn ? "inf" : "play", CanClimbOn ? "CONTINUER" : "REJOUER", () => Press(CanClimbOn ? ClimbOn : Again), gold: true, key: "ESPACE");
		again.CustomMinimumSize = new Vector2(212, Look.SlabHeight);
		actions.AddChild(again);
		actions.AddChild(Look.Slab("home", "MENU", () => Press(ToMenu), back: true, key: "ÉCHAP"));
		column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
		column.AddChild(actions);
		var panel = new PanelContainer { ThemeTypeVariation = "MenuPanel" };
		panel.AddChild(column);
		area.AddChild(panel);
		Look.Middle(panel);
		Look.Focus(again);
		Kit.Stamp(CreateTween().SetParallel(), word);
		if (opened is not null)
		{
			// What opened lands after the word, as a second stamp.
			var after = CreateTween();
			after.TweenInterval(Kit.StampMs / 1000.0);
			after.TweenCallback(Callable.From(() =>
			{
				// Stamp returns to the incoming colour. The row must stay visible after it settles.
				opened.Modulate = Colors.White;
				Kit.Stamp(CreateTween().SetParallel(), opened);
			}));
			opened.Modulate = Colors.Transparent;
		}
	}

	/// <summary>The row of what opened, or null: each archetype's sign ×2 on a disc of its enamel, each hero's figure.</summary>
	HBoxContainer? Unlocked()
	{
		if (Opened.Count == 0 && HeroesOpened.Count == 0)
			return null;
		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		row.AddThemeConstantOverride("separation", 10);
		foreach (var a in Opened)
		{
			var enamel = new Color(a.Colour);
			var disc = new Control { CustomMinimumSize = new Vector2(26, 26), SizeFlagsVertical = SizeFlags.ShrinkCenter };
			disc.Draw += () =>
			{
				Token.Draw(disc, Token.Shape.Disc, new Rect2(Vector2.Zero, disc.Size), enamel);
				// Ink on a light enamel, warm white on a dark one (docs/art/style.md, "Signs").
				var ink = enamel.Luminance > 0.5f ? new Color("181425") : new Color("f4ecdf");
				disc.DrawTextureRect(Art.Sign(a.Id), new Rect2(4, 4, 18, 18), false, ink);
			};
			row.AddChild(disc);
			var promise = a.Id switch
			{
				"artificier" => "Pose une bombe",
				"geomancien" => "Laisse des runes",
				"horloger" => "Frappe au tour suivant",
				_ => a.Name,
			};
			var label = new Label { Text = promise, SizeFlagsVertical = SizeFlags.ShrinkCenter };
			label.AddThemeFontOverride("font", Hud.Detail);
			label.AddThemeFontSizeOverride("font_size", 11);
			label.AddThemeColorOverride("font_color", Ui.Text);
			row.AddChild(label);
		}
		foreach (var hero in HeroesOpened)
		{
			row.AddChild(new TextureRect
			{
				Texture = Art.Sprite(Art.HeroSprite(hero.Id)),
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				TextureFilter = TextureFilterEnum.Nearest,
				CustomMinimumSize = new Vector2(38, 38),
			});
		}
		return row;
	}

	static HBoxContainer Stat(string glyph, string value, Color colour)
	{
		var box = new HBoxContainer();
		box.AddThemeConstantOverride("separation", 5);
		box.AddChild(new TextureRect { Texture = Glyphs.Texture(glyph, colour), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(14, 20) });
		var label = new Label { Text = value, ThemeTypeVariation = "PixelBig" };
		label.AddThemeColorOverride("font_color", colour);
		box.AddChild(label);
		return box;
	}

	void Press(Action? action)
	{
		if (Time.GetTicksMsec() - openedAt < LockMs)
			return;
		action?.Invoke();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (!e.IsActionPressed("ui_cancel"))
			return;
		Look.Audio?.Cue("back");
		Press(ToMenu);
		GetViewport().SetInputAsHandled();
	}
}
