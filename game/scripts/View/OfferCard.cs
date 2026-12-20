using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One choice between two fights (scenes/ui/offer_card.tscn), a plate of 82×122 with its key and its price under it.
/// A spell (or an upgrade, or a spell of the bar to replace) is its sheet (<see cref="SpellPlate"/>); the rest, a big
/// icon on the colour of its kind (violet a relic, gold a pack, red a pact) and one short line. Names and full texts
/// are in the tooltip. Pressed, it is taken.
/// </summary>
sealed partial class OfferCard : Button
{
	TextureRect icon = null!;
	PanelContainer iconBox = null!, baseBox = null!;
	ColorRect stripe = null!;
	Label key = null!, baseValue = null!, text = null!;
	Pips cost = null!;
	HBoxContainer extra = null!, price = null!;
	Label priceValue = null!;
	Panel back = null!;
	SpellPlate plate = null!;
	StyleBox rest = null!, lit = null!;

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
		// The button draws nothing itself: its plate does, above the key row.
		rest = GetThemeStylebox("normal");
		lit = GetThemeStylebox("hover");
		var none = new StyleBoxEmpty();
		foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "hover_pressed", "focus" })
			AddThemeStyleboxOverride(state, none);
		back = new Panel { MouseFilter = MouseFilterEnum.Ignore, Size = SpellPlate.PlateSize };
		back.AddThemeStyleboxOverride("panel", rest);
		AddChild(back);
		MoveChild(back, 0);
		plate = new SpellPlate { Visible = false };
		AddChild(plate);
		MouseEntered += () => back.AddThemeStyleboxOverride("panel", Disabled ? rest : lit);
		MouseExited += () => back.AddThemeStyleboxOverride("panel", rest);
		price = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
		price.AddThemeConstantOverride("separation", 2);
		price.AddChild(new Bit { Glyph = "coin", Colour = Ui.Gold, CustomMinimumSize = new Vector2(7, 12), MouseFilter = MouseFilterEnum.Ignore });
		priceValue = new Label { ThemeTypeVariation = "Pixel", MouseFilter = MouseFilterEnum.Ignore };
		price.AddChild(priceValue);
		AddChild(price);
	}

	/// <summary>An offer: free after a fight or in a pack, or for <see cref="Offer.Price"/> gold in the shop.</summary>
	public void Setup(int index, Offer offer, bool affordable = true, int rangeBonus = 0)
	{
		SetMeta("tip", $"offer{index}");
		Key(index, offer.Price, affordable);
		var zone = Ui.ZoneColour(offer.Zones.FirstOrDefault() ?? "");
		if (offer.Spell is { } spell)
		{
			Plate(offer.Upgrade is { } upgrade ? Run.Upgraded(spell, upgrade) : spell, offer.Upgrade is null ? null : spell, rangeBonus);
			return;
		}
		// A relic's sentence is in its tooltip only.
		Look(Ui.RelicIcon(offer.Relic!), offer.Relic!.Rare ? Ui.Gold : Ui.Violet, zone);
		Line("");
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
	public void Setup(int index, SpellDef spell, int rangeBonus = 0)
	{
		SetMeta("tip", $"spell{index}");
		Key(index, 0, true);
		Plate(spell, null, rangeBonus);
	}

	/// <summary>The card is a spell's sheet.</summary>
	void Plate(SpellDef spell, SpellDef? was, int rangeBonus)
	{
		foreach (var part in new Control[] { back, stripe, iconBox, baseBox, cost, extra, text })
			part.Visible = false;
		plate.Visible = true;
		plate.Setup(spell, was, rangeBonus);
	}

	/// <summary>A relic held, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, RelicDef relic)
	{
		SetMeta("tip", $"relic{index}");
		Key(index, 0, true);
		Look(Ui.RelicIcon(relic), Ui.Red, Ui.Red);
		Line("");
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
		plate.Visible = false;
		icon.Texture = emblem;
		icon.Modulate = Ui.Text;
		iconBox.AddThemeStyleboxOverride("panel", Ui.Slab(kind, 0.25f));
		stripe.Color = zone;
		baseBox.Visible = cost.Visible = false;
		text.Modulate = Colors.White;
	}

	void Line(string line) => text.Text = line;

	/// <summary>Its key under the plate, at the left, and its price (a coin and a number) at the right.</summary>
	void Key(int index, int amount, bool enabled)
	{
		Index = index;
		key.Text = (index + 1).ToString();
		price.Visible = amount > 0;
		priceValue.Text = amount.ToString();
		priceValue.Modulate = enabled ? Ui.Gold : Ui.Red;
		price.ResetSize();
		price.Position = new Vector2(SpellPlate.PlateSize.X - price.GetCombinedMinimumSize().X - 2, 124);
		Disabled = !enabled;
		Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.5f);
	}
}
