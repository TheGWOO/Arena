using Arena.Core.Content;
using Arena.Core.Runs;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One choice between two fights (scenes/ui/offer_card.tscn): an offer, a pack or a pact in the shop, a slot of the bar
/// to replace, or a door to the next fight. Its second line always says what it is: Sort, Relique, Amélioration,
/// Paquet, Pacte. Pressed, it is taken.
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

	/// <summary>An offer: free after a fight or in a pack, or for <see cref="Offer.Price"/> gold in the shop.</summary>
	public void Setup(int index, Offer offer, bool affordable = true)
	{
		SetMeta("tip", $"offer{index}");
		Key(index, offer.Price, affordable);
		var spell = offer.Spell;
		var zone = offer.Zones.FirstOrDefault() ?? "";
		icon.Texture = Ui.Icon(spell is not null ? Ui.EmblemOf(spell.Id) : "gem");
		icon.Modulate = Ui.ZoneColour(zone);
		cost.Text = spell is not null ? $"{spell.Cost} PA" : "";
		if (offer.Upgrade is { } upgrade && spell is not null)
		{
			title.Text = $"{spell.Name} +";
			Kind("Amélioration", Ui.Gold);
			text.Text = UpgradeLine(spell, upgrade);
			return;
		}
		title.Text = offer.Name;
		var zoneNames = string.Join(" · ", offer.Zones.Select(Ui.ZoneName));
		if (spell is not null)
		{
			Kind($"Sort · {zoneNames}", Ui.ZoneColour(zone));
			text.Text = SpellText(spell);
			return;
		}
		Kind($"Relique{(offer.Relic!.Rare ? " rare" : "")} · {zoneNames}", Ui.ZoneColour(zone));
		text.Text = offer.Text;
	}

	/// <summary>The shop's pack: a few offers of one kind or one archetype, to pick one from.</summary>
	public void Setup(int index, PackDef pack, bool affordable)
	{
		SetMeta("tip", "pack");
		Key(index, pack.Price, affordable);
		icon.Texture = Ui.Icon(pack.Kind == "relic" ? "gem" : "sword");
		icon.Modulate = pack.Zone != "" ? Ui.ZoneColour(pack.Zone) : Ui.Gold;
		cost.Text = "";
		title.Text = pack.Name;
		Kind("Paquet", Ui.Gold);
		var what = pack.Kind switch { "spell" => "sorts", "relic" => pack.Rare ? "reliques rares" : "reliques", _ => "offres" };
		text.Text = $"Choisis 1 parmi {pack.Size} {what}.";
	}

	/// <summary>The shop's pact: a sacrifice for a gain, never forced.</summary>
	public void Setup(int index, PactDef pact, bool possible)
	{
		SetMeta("tip", "pact");
		Key(index, 0, possible);
		icon.Texture = Ui.Icon("drop");
		icon.Modulate = Ui.Red;
		cost.Text = "";
		title.Text = pact.Name;
		Kind("Pacte", Ui.Red);
		var paid = new List<string>();
		if (pact.Hp > 0)
			paid.Add($"-{pact.Hp} PV");
		if (pact.MaxHp > 0)
			paid.Add($"-{pact.MaxHp} PV max");
		if (pact.EnemyHp > 0)
			paid.Add($"ennemis +{pact.EnemyHp} % PV au prochain combat");
		var gain = pact.Gain switch
		{
			"relic" => "une relique",
			"upgrade" => "une amélioration",
			_ => $"+{pact.Gold} or",
		};
		if (pact.Gain is "relic" or "upgrade" && pact.Gold > 0)
			gain += $", +{pact.Gold} or";
		text.Text = $"{string.Join(", ", paid)}\n→ {gain}";
	}

	/// <summary>A spell of the bar, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, SpellDef spell)
	{
		SetMeta("tip", $"spell{index}");
		Key(index, 0, true);
		icon.Texture = Ui.Icon(Ui.EmblemOf(spell.Id));
		icon.Modulate = Ui.ZoneColour(spell.Zones.FirstOrDefault() ?? "");
		cost.Text = $"{spell.Cost} PA";
		title.Text = spell.Name;
		Kind("Remplacer", Ui.Red);
		text.Text = SpellText(spell);
	}

	/// <summary>A relic held, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, RelicDef relic)
	{
		SetMeta("tip", $"relic{index}");
		Key(index, 0, true);
		icon.Texture = Ui.Icon("gem");
		icon.Modulate = Ui.ZoneColour(relic.Zones.FirstOrDefault() ?? "");
		cost.Text = "";
		title.Text = relic.Name;
		Kind("Remplacer", Ui.Red);
		text.Text = relic.Text;
	}

	/// <summary>A door to the next fight: what winning it gives, and who waits behind it.</summary>
	public void Setup(int index, TableauDef door, GameContent content)
	{
		Key(index, 0, true);
		cost.Text = "";
		(icon.Texture, title.Text) = door.Reward switch
		{
			"spell" => (Ui.Icon("sword"), "Sort"),
			"relic" => (Ui.Icon("gem"), "Relique"),
			_ => (Ui.Icon("up"), "Amélioration"),
		};
		icon.Modulate = Ui.Gold;
		Kind(door.HpPercent > 100 ? $"PV ennemis ×{door.HpPercent / 100.0:0.#}" : "", Ui.Red);
		text.Text = "";
		foreach (var glyph in string.Concat(door.Layout))
		{
			if (content.EnemyByGlyph(glyph) is { IsObject: false } enemy)
				extra.AddChild(new TextureRect { Texture = Ui.Sprite(Ui.SpriteOf(enemy.Id)), MouseFilter = MouseFilterEnum.Ignore });
		}
	}

	void Key(int index, int price, bool enabled)
	{
		key.Text = price > 0 ? $"{price} or  {index + 1}" : (index + 1).ToString();
		key.Modulate = price > 0 ? (enabled ? Ui.Gold : Ui.Red) : Colors.White;
		Disabled = !enabled;
		Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.5f);
	}

	void Kind(string label, Color colour)
	{
		zones.Text = label;
		zones.Modulate = colour;
	}

	/// <summary>A spell in a few words: its Base, where it reaches, then its own text.</summary>
	static string SpellText(SpellDef s) => (s.Base > 0 ? $"Base {s.Base} · " : "") + $"{Ui.Reach(s)}\n{s.Text}";

	static string UpgradeLine(SpellDef s, SpellUpgrade u)
	{
		var after = Run.Upgraded(s, u);
		return u.Kind switch
		{
			UpgradeKind.Base => $"Base {s.Base} → {after.Base}",
			UpgradeKind.Cost => $"Coût {s.Cost} PA → {after.Cost} PA",
			UpgradeKind.Uses => $"{s.Uses} → {after.Uses} fois par tour",
			UpgradeKind.Range => $"Portée {s.RangeMax} → {after.RangeMax}",
			_ => $"{(s.Effect == SpellEffect.Pull ? "Attire" : "Pousse")} de {s.Amount} → {after.Amount}",
		};
	}
}
