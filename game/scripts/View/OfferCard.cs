using Arena.Core.Runs;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One offer between two fights (scenes/ui/offer_card.tscn): its emblem, key, name, directions and one line of what
/// it does. Pressed, it is taken.
/// </summary>
sealed partial class OfferCard : Button
{
	TextureRect icon = null!;
	Label key = null!, title = null!, zones = null!, text = null!;

	public override void _Ready()
	{
		icon = GetNode<TextureRect>("%Icon");
		key = GetNode<Label>("%Key");
		title = GetNode<Label>("%Name");
		zones = GetNode<Label>("%Zones");
		text = GetNode<Label>("%Text");
	}

	public void Setup(int index, Offer offer)
	{
		SetMeta("tip", $"offer{index}");
		var zone = offer.Zones.FirstOrDefault() ?? "";
		icon.Texture = Ui.Icon(offer.Spell is { } spell ? Ui.EmblemOf(spell.Id) : "gem");
		icon.Modulate = Ui.ZoneColour(zone);
		key.Text = (index + 1).ToString();
		title.Text = offer.Spell is { } s ? $"{s.Name} · {s.Cost} PA" : offer.Name;
		zones.Text = string.Join(" · ", offer.Zones.Select(Ui.ZoneName));
		zones.Modulate = Ui.ZoneColour(zone);
		text.Text = offer.Text;
	}
}
