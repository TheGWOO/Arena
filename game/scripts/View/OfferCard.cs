using Arena.Core.Content;
using Arena.Core.Runs;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One choice between two fights (scenes/ui/offer_card.tscn): an offer (its emblem, key, name, directions and what it
/// does) or a door to the next fight (its reward and its enemies). Pressed, it is taken.
/// </summary>
sealed partial class OfferCard : Button
{
	TextureRect icon = null!;
	Label key = null!, cost = null!, title = null!, zones = null!, text = null!;
	HBoxContainer extra = null!;

	public override void _Ready()
	{
		icon = GetNode<TextureRect>("%Icon");
		key = GetNode<Label>("%Key");
		cost = GetNode<Label>("%Cost");
		title = GetNode<Label>("%Name");
		zones = GetNode<Label>("%Zones");
		text = GetNode<Label>("%Text");
		extra = GetNode<HBoxContainer>("%Extra");
	}

	public void Setup(int index, Offer offer)
	{
		SetMeta("tip", $"offer{index}");
		key.Text = (index + 1).ToString();
		var spell = offer.Spell;
		var zone = offer.Zones.FirstOrDefault() ?? "";
		icon.Texture = Ui.Icon(spell is not null ? Ui.EmblemOf(spell.Id) : "gem");
		icon.Modulate = Ui.ZoneColour(zone);
		cost.Text = spell is not null ? $"{spell.Cost} PA" : "";
		if (offer.Upgrade is { } upgrade && spell is not null)
		{
			title.Text = $"{spell.Name} +";
			zones.Text = "Amélioration";
			zones.Modulate = Ui.Gold;
			text.Text = UpgradeLine(spell, upgrade);
			return;
		}
		title.Text = offer.Name;
		zones.Text = string.Join(" · ", offer.Zones.Select(Ui.ZoneName));
		zones.Modulate = Ui.ZoneColour(zone);
		text.Text = spell is { Base: > 0 } ? $"Base {spell.Base}. {offer.Text}" : offer.Text;
	}

	/// <summary>A door to the next fight: what winning it gives, and who waits behind it.</summary>
	public void Setup(int index, TableauDef door, GameContent content)
	{
		key.Text = (index + 1).ToString();
		cost.Text = "";
		(icon.Texture, title.Text) = door.Reward switch
		{
			"spell" => (Ui.Icon("sword"), "Sort"),
			"relic" => (Ui.Icon("gem"), "Relique"),
			_ => (Ui.Icon("up"), "Amélioration"),
		};
		icon.Modulate = Ui.Gold;
		zones.Text = door.HpPercent > 100 ? $"PV ennemis +{door.HpPercent - 100} %" : "";
		zones.Modulate = Ui.Red;
		text.Text = "";
		foreach (var glyph in string.Concat(door.Layout))
		{
			if (content.EnemyByGlyph(glyph) is { IsObject: false } enemy)
				extra.AddChild(new TextureRect { Texture = Ui.Sprite(Ui.SpriteOf(enemy.Id)), MouseFilter = MouseFilterEnum.Ignore });
		}
	}

	static string UpgradeLine(SpellDef s, SpellUpgrade u)
	{
		var after = Run.Upgraded(s, u);
		return u.Kind switch
		{
			UpgradeKind.Base => $"Base {s.Base} → {after.Base}",
			UpgradeKind.Cost => $"Coût {s.Cost} PA → {after.Cost} PA",
			UpgradeKind.Uses => $"{s.Uses} → {after.Uses} fois par tour",
			UpgradeKind.Range => $"Portée {s.RangeMax} → {after.RangeMax} cases",
			_ => $"{(s.Effect == SpellEffect.Pull ? "Attire" : "Pousse")} de {s.Amount} → {after.Amount}",
		};
	}
}
