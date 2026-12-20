using Arena.Core.Content;
using Arena.Core.Runs;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One choice between two fights (scenes/ui/offer_card.tscn), in the board's grammar: a big icon on the colour of its
/// kind (teal a spell, violet a relic, gold an upgrade or a pack, red a pact), the Base in a teal box, the AP as gold
/// pips, one short line. Names and full texts are in the tooltip. Pressed, it is taken.
/// </summary>
sealed partial class OfferCard : Button
{
	TextureRect icon = null!;
	PanelContainer iconBox = null!, baseBox = null!;
	ColorRect stripe = null!;
	Label key = null!, baseValue = null!, text = null!;
	Pips cost = null!;
	HBoxContainer extra = null!;

	/// <summary>Its place among what is on screen, as the screen's choices count it (key 1 is 0).</summary>
	public int Index { get; private set; }

	public override void _Ready()
	{
		icon = GetNode<TextureRect>("%Icon");
		iconBox = GetNode<PanelContainer>("%IconBox");
		baseBox = GetNode<PanelContainer>("%BaseBox");
		stripe = GetNode<ColorRect>("%Stripe");
		key = GetNode<Label>("%Key");
		baseValue = GetNode<Label>("%Base");
		text = GetNode<Label>("%Text");
		cost = GetNode<Pips>("%Cost");
		extra = GetNode<HBoxContainer>("%Extra");
		var teal = Ui.Slab(Ui.Teal);
		teal.ContentMarginTop = teal.ContentMarginBottom = 0;
		baseBox.AddThemeStyleboxOverride("panel", teal);
	}

	/// <summary>An offer: free after a fight or in a pack, or for <see cref="Offer.Price"/> gold in the shop.</summary>
	public void Setup(int index, Offer offer, bool affordable = true)
	{
		SetMeta("tip", $"offer{index}");
		Key(index, offer.Price, affordable);
		var zone = Ui.ZoneColour(offer.Zones.FirstOrDefault() ?? "");
		if (offer.Upgrade is { } upgrade && offer.Spell is { } upgraded)
		{
			Look(Ui.EmblemOf(upgraded.Id), Ui.Gold, zone);
			Spell(upgraded, UpgradeLine(upgraded, upgrade));
			return;
		}
		if (offer.Spell is { } spell)
		{
			Look(Ui.EmblemOf(spell.Id), Ui.Teal, zone);
			Spell(spell, Ui.Reach(spell));
			return;
		}
		Look(Ui.RelicIcon(offer.Relic!), offer.Relic!.Rare ? Ui.Gold : Ui.Violet, zone);
		Line(offer.Text);
	}

	/// <summary>The shop's pack: a few offers of one kind or one archetype, to pick one from.</summary>
	public void Setup(int index, PackDef pack, bool affordable)
	{
		SetMeta("tip", "pack");
		Key(index, pack.Price, affordable);
		Look(pack.Kind == "relic" ? "gem" : "sword", Ui.Gold, pack.Zone != "" ? Ui.ZoneColour(pack.Zone) : Ui.Gold);
		Line($"1 parmi {pack.Size}");
	}

	/// <summary>The shop's pact: a sacrifice for a gain, never forced.</summary>
	public void Setup(int index, PactDef pact, bool possible)
	{
		SetMeta("tip", "pact");
		Key(index, 0, possible);
		Look("drop", Ui.Red, Ui.Red);
		var paid = pact.Hp > 0 ? $"-{pact.Hp} PV" : pact.MaxHp > 0 ? $"-{pact.MaxHp} PV max" : $"+{pact.EnemyHp} % PV ennemis";
		var gain = pact.Gain switch { "relic" => "relique", "upgrade" => "amélioration", _ => $"+{pact.Gold} or" };
		Line($"{paid} → {gain}");
	}

	/// <summary>A spell of the bar, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, SpellDef spell)
	{
		SetMeta("tip", $"spell{index}");
		Key(index, 0, true);
		Look(Ui.EmblemOf(spell.Id), Ui.Red, Ui.Red);
		Spell(spell, Ui.Reach(spell));
	}

	/// <summary>A relic held, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, RelicDef relic)
	{
		SetMeta("tip", $"relic{index}");
		Key(index, 0, true);
		Look(Ui.RelicIcon(relic), Ui.Red, Ui.Red);
		Line(relic.Text);
	}

	/// <summary>A door to the next fight: who waits behind it, what winning gives (its icon), extra enemy HP in red.</summary>
	public void Setup(int index, TableauDef door, GameContent content)
	{
		SetMeta("tip", $"door{index}");
		Key(index, 0, true);
		var (emblem, colour) = door.Reward switch
		{
			"spell" => ("sword", Ui.Teal),
			"relic" => ("gem", Ui.Violet),
			_ => ("up", Ui.Gold),
		};
		Look(emblem, colour, colour);
		Line(door.HpPercent > 100 ? $"+{door.HpPercent - 100} % PV" : "");
		text.Modulate = Ui.Red;
		foreach (var glyph in string.Concat(door.Layout))
		{
			if (content.EnemyByGlyph(glyph) is { IsObject: false } enemy)
				extra.AddChild(new TextureRect { Texture = Ui.Sprite(Ui.SpriteOf(enemy.Id)), MouseFilter = MouseFilterEnum.Ignore });
		}
	}

	void Look(string emblem, Color kind, Color zone) => Look(Ui.Icon(emblem), kind, zone);

	void Look(Texture2D emblem, Color kind, Color zone)
	{
		icon.Texture = emblem;
		icon.Modulate = Ui.Text;
		iconBox.AddThemeStyleboxOverride("panel", Ui.Slab(kind, 0.25f));
		stripe.Color = zone;
		baseBox.Visible = cost.Visible = false;
		text.Modulate = Colors.White;
	}

	void Spell(SpellDef spell, string line)
	{
		baseBox.Visible = spell.Base > 0;
		baseValue.Text = spell.Base.ToString();
		cost.Visible = true;
		cost.Count = cost.Full = spell.Cost;
		Line(line);
	}

	void Line(string line) => text.Text = line;

	void Key(int index, int price, bool enabled)
	{
		Index = index;
		key.Text = price > 0 ? $"{index + 1}   {price} or" : (index + 1).ToString();
		key.Modulate = price > 0 ? (enabled ? Ui.Gold : Ui.Red) : Colors.White;
		Disabled = !enabled;
		Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.5f);
	}

	static string UpgradeLine(SpellDef s, SpellUpgrade u)
	{
		var after = Run.Upgraded(s, u);
		return u.Kind switch
		{
			UpgradeKind.Base => $"Base {s.Base} → {after.Base}",
			UpgradeKind.Cost => $"{s.Cost} PA → {after.Cost} PA",
			UpgradeKind.Uses => $"{s.Uses} → {after.Uses} par tour",
			UpgradeKind.Range => $"Portée {s.RangeMax} → {after.RangeMax}",
			_ => $"{(s.Effect == SpellEffect.Pull ? "Attire" : "Pousse")} {s.Amount} → {after.Amount}",
		};
	}
}
