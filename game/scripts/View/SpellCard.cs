using Arena.Core.Content;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One of the bar's six fixed slots (scenes/ui/spell_card.tscn): the spell's emblem, its key, its uses left and its
/// AP in a gold gem. Its name and text are in its tooltip. An empty slot is drawn hollow.
/// </summary>
sealed partial class SpellCard : Button
{
	TextureRect icon = null!, shade = null!;
	Label key = null!, uses = null!;
	Control cost = null!;
	int ap;
	Color gem = Ui.Gold;
	bool empty;
	double pulseFrom = -1;

	/// <summary>The distance between two slots of the bar.</summary>
	public const int Spacing = 46;

	public int Slot { get; private set; }

	public override void _Ready()
	{
		icon = GetNode<TextureRect>("%Icon");
		key = GetNode<Label>("%Key");
		uses = GetNode<Label>("%Uses");
		cost = GetNode<Control>("%Cost");
		cost.Draw += () =>
		{
			Token.Draw(cost, Token.Shape.Gem, new Rect2(Vector2.Zero, cost.Size), gem);
			Ui.Write(cost, ap.ToString(), 8, 8, 10, Ui.Ink);
		};
		// under the hand the emblem lifts off its slot a pixel, its shadow staying behind (as the plates do)
		shade = new TextureRect
		{
			ExpandMode = icon.ExpandMode,
			StretchMode = icon.StretchMode,
			MouseFilter = MouseFilterEnum.Ignore,
			Modulate = new Color(0, 0, 0, 0.5f),
			Visible = false,
		};
		AddChild(shade);
		MoveChild(shade, icon.GetIndex());
		shade.Size = icon.Size;
		shade.Position = icon.Position + new Vector2(0, 1);
		home = icon.Position;
		MouseEntered += () => Lift(!Disabled);
		MouseExited += () => Lift(false);
		// the key and the uses sit on small ink chips over the emblem's corners, like a hotbar's shortcut
		foreach (var label in new[] { key, uses })
		{
			var chip = new StyleBoxFlat { BgColor = new Color(0.102f, 0.078f, 0.125f, 0.85f) };
			chip.SetContentMarginAll(0);
			chip.ContentMarginLeft = chip.ContentMarginRight = 1;
			if (label == key)
			{
				chip.SetBorderWidthAll(1);
				chip.BorderColor = Ui.Line2;
				key.CustomMinimumSize = new Vector2(11, 11);
			}
			label.AddThemeStyleboxOverride("normal", chip);
		}
	}

	Vector2 home;

	void Lift(bool up)
	{
		if (shade is null)
			return;
		shade.Texture = icon.Texture;
		shade.Visible = up && icon.Visible;
		icon.Position = home - new Vector2(0, up && icon.Visible ? 1 : 0);
	}

	/// <summary>Shrinks a chip to its text, or hides it when empty.</summary>
	static void Fit(Label label)
	{
		label.Visible = label.Text != "";
		label.Size = Vector2.Zero;
	}

	public void Setup(int slot, SpellDef spell)
	{
		Slot = slot;
		empty = false;
		SetMeta("tip", $"spell{slot}");
		zones = spell.Zones;
		tier = Tactile.TierOf(spell.Rarity);
		QueueRedraw();
		// the emblem in colour (art's)
		icon.Texture = Art.SpellEmblem(spell.Id);
		icon.Visible = cost.Visible = true;
		key.Text = (slot + 1).ToString();
		Fit(key);
		ap = spell.Cost;
		gem = Ui.Gold;
		cost.QueueRedraw();
		Disabled = false;
		Modulate = Colors.White;
	}

	/// <summary>A slot with no spell yet: hollow, with its key.</summary>
	public void SetupEmpty(int slot)
	{
		Slot = slot;
		empty = true;
		RemoveMeta("tip");
		zones = [];
		tier = Tactile.Tier.Common;
		QueueRedraw();
		icon.Visible = cost.Visible = false;
		key.Text = (slot + 1).ToString();
		uses.Text = "";
		Fit(key);
		Fit(uses);
		Disabled = true;
		Lift(false);
		SetPressedNoSignal(false);
		Modulate = new Color(1, 1, 1, 0.45f);
	}

	/// <summary>Whether an offer under the pointer echoes this spell (null: none hovered); the others dim.</summary>
	public bool? Echoed { get; set; }

	bool raised, framed;

	/// <summary>The spell's archetypes, its frame's enamel.</summary>
	IReadOnlyList<string> zones = [];

	/// <summary>The spell's rarity: a fillet inside the enamel and the small seal at the slot's foot (graphic-grammar.md, "Rarity").</summary>
	Tactile.Tier tier;

	/// <summary>Makes the slot pulse gold: the slot a new spell will fill.</summary>
	public bool Pulse
	{
		set
		{
			if (value == pulseFrom >= 0)
				return;
			pulseFrom = value ? Time.GetTicksMsec() : -1;
			QueueRedraw();
		}
	}

	public override void _Process(double delta)
	{
		if (pulseFrom >= 0)
			QueueRedraw();
	}

	public override void _Draw()
	{
		Arena.Game.Fx.Archetypes.Enamel(this, zones, new Rect2(Vector2.Zero, Size));
		Tactile.Fillet(this, new Rect2(new Vector2(2, 2), Size - new Vector2(4, 4)), tier, 1);
		Tactile.SmallSeal(this, Size.X / 2, Size.Y, tier);
		if (framed || pulseFrom >= 0 && Math.Sin(Time.GetTicksMsec() * 0.01) >= 0)
			Frame(Ui.Gold, 1);
	}

	void Frame(Color c, float t)
	{
		var w = Size.X;
		var h = Size.Y;
		Ui.R(this, 0, 0, w, t, c);
		Ui.R(this, 0, h - t, w, t, c);
		Ui.R(this, 0, 0, t, h, c);
		Ui.R(this, w - t, 0, t, h, c);
	}

	/// <summary>Shows the slot's state; a spell castable more than once a turn shows how many casts are left.</summary>
	public void Show(bool usable, bool selected, int usesLeft, bool unlimited, bool affordable)
	{
		if (empty)
			return;
		uses.Text = !unlimited && usesLeft > 1 ? $"×{usesLeft}" : "";
		Fit(uses);
		Disabled = !usable;
		if (Disabled)
			Lift(false);
		SetPressedNoSignal(selected);
		// Only on a change, so a victory's bob can move the slot meanwhile.
		if (selected != raised)
		{
			raised = selected;
			Position = new Vector2(Slot * Spacing, selected ? -3 : 0);
		}
		key.Modulate = Colors.White;
		// colour stays the emblem's: dimmed in grey when it cannot be cast, never tinted with a meaning colour
		icon.Modulate = usable || selected ? Colors.White : new Color(0.45f, 0.45f, 0.45f);
		if (selected != framed)
		{
			framed = selected;
			QueueRedraw();
		}
		var colour = affordable ? Ui.Gold : Ui.Red;
		if (gem != colour)
		{
			gem = colour;
			cost.QueueRedraw();
		}
		Modulate = new Color(1, 1, 1, (usable ? 1 : 0.6f) * (Echoed == false ? 0.4f : 1));
	}
}
