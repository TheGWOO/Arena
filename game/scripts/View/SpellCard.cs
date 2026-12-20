using Arena.Core.Content;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One spell of the bar (scenes/ui/spell_card.tscn): its emblem, name, key and cost. Pressed, it is the spell in hand;
/// greyed out, it cannot be cast now.
/// </summary>
sealed partial class SpellCard : Button
{
	TextureRect icon = null!;
	Label title = null!;
	Label key = null!;
	Pips cost = null!;

	public int Slot { get; private set; }

	public override void _Ready()
	{
		icon = GetNode<TextureRect>("%Icon");
		title = GetNode<Label>("%Name");
		key = GetNode<Label>("%Key");
		cost = GetNode<Pips>("%Cost");
	}

	public void Setup(int slot, SpellDef spell, string emblem)
	{
		Slot = slot;
		SetMeta("tip", $"spell{slot}");
		icon.Texture = Ui.Icon(emblem);
		title.Text = spell.Name;
		key.Text = (slot + 1).ToString();
		cost.Count = spell.Cost;
		cost.Full = spell.Cost;
	}

	/// <summary>Shows the card's state; a spell castable more than once a turn shows how many casts are left.</summary>
	public void Show(bool usable, bool selected, int usesLeft, bool affordable)
	{
		key.Text = usesLeft > 1 ? $"{Slot + 1}  ×{usesLeft}" : (Slot + 1).ToString();
		Disabled = !usable;
		SetPressedNoSignal(selected);
		icon.Modulate = selected ? Ui.Gold : usable ? Ui.Text : Ui.Line2;
		cost.Colour = usable ? Ui.Gold : affordable ? Ui.Line2 : Ui.Red;
		Modulate = new Color(1, 1, 1, usable ? 1 : 0.6f);
	}
}
