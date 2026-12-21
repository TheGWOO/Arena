using Arena.Core.Content;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One of the bar's six fixed slots (scenes/ui/spell_card.tscn): the spell's emblem, its key, its uses left and its
/// AP as small gold pips. Its name and text are in its tooltip. An empty slot is drawn hollow.
/// </summary>
sealed partial class SpellCard : Button
{
	TextureRect icon = null!;
	Label key = null!, uses = null!;
	Pips cost = null!;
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
		cost = GetNode<Pips>("%Cost");
		// the key and the uses sit on small ink chips over the emblem's corners, like a hotbar's shortcut
		foreach (var label in new[] { key, uses })
		{
			var chip = new StyleBoxFlat { BgColor = new Color(0.102f, 0.078f, 0.125f, 0.85f) };
			chip.SetContentMarginAll(0);
			chip.ContentMarginLeft = chip.ContentMarginRight = 1;
			label.AddThemeStyleboxOverride("normal", chip);
		}
	}

	/// <summary>Shrinks a chip to its text, or hides it when empty.</summary>
	static void Fit(Label label)
	{
		label.Visible = label.Text != "";
		label.Size = Vector2.Zero;
	}

	public void Setup(int slot, SpellDef spell, string emblem)
	{
		Slot = slot;
		empty = false;
		SetMeta("tip", $"spell{slot}");
		zones = spell.Zones;
		QueueRedraw();
		// the emblem in colour (art's); the one passed by name is the former white one, kept for the caller's sake
		_ = emblem;
		icon.Texture = Ui.SpellEmblem(spell.Id);
		icon.Visible = cost.Visible = true;
		key.Text = (slot + 1).ToString();
		Fit(key);
		cost.Count = spell.Cost;
		cost.Full = spell.Cost;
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
		QueueRedraw();
		icon.Visible = cost.Visible = false;
		key.Text = (slot + 1).ToString();
		uses.Text = "";
		Fit(key);
		Fit(uses);
		Disabled = true;
		SetPressedNoSignal(false);
		Modulate = new Color(1, 1, 1, 0.45f);
	}

	/// <summary>Whether an offer under the pointer echoes this spell (null: none hovered); the others dim.</summary>
	public bool? Echoed { get; set; }

	bool raised, framed;

	/// <summary>The spell's archetypes, its frame's enamel.</summary>
	IReadOnlyList<string> zones = [];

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
		SetPressedNoSignal(selected);
		// Only on a change, so a victory's bob can move the slot meanwhile.
		if (selected != raised)
		{
			raised = selected;
			Position = new Vector2(Slot * Spacing, selected ? -3 : 0);
		}
		key.Modulate = selected ? Ui.Gold : Colors.White;
		// colour stays the emblem's: dimmed in grey when it cannot be cast, never tinted with a meaning colour
		icon.Modulate = usable || selected ? Colors.White : new Color(0.45f, 0.45f, 0.45f);
		if (selected != framed)
		{
			framed = selected;
			QueueRedraw();
		}
		cost.Colour = usable ? (selected ? Ui.Gold : new Color("9c7a30")) : affordable ? Ui.Line2 : Ui.Red;
		Modulate = new Color(1, 1, 1, (usable ? 1 : 0.6f) * (Echoed == false ? 0.4f : 1));
	}
}
