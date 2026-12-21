using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One choice between two fights (scenes/ui/offer_card.tscn): the visual's plate of 82×122 (or shorter) for it (a spell's sheet, a
/// relic's medallion, the pact, the pack, a door's arch), with its key and its price under it. Names and full texts
/// are in the tooltip. Pressed, it is taken.
/// </summary>
sealed partial class OfferCard : Button
{
	Label key = null!, priceValue = null!;
	HBoxContainer price = null!;

	/// <summary>
	/// Its plate's height: the visual's 122, or shorter where the screen is full (the shop's two rows). Set it before
	/// <c>Setup</c>; the key row stays under the plate.
	/// </summary>
	public float Height
	{
		get => height;
		set
		{
			height = value;
			CustomMinimumSize = new Vector2(SpellPlate.PlateSize.X, value + 14);
			Size = CustomMinimumSize;
		}
	}

	float height = SpellPlate.PlateSize.Y;

	/// <summary>Its place among what is on screen, as the screen's choices count it (key 1 is 0).</summary>
	public int Index { get; private set; }

	public override void _Ready()
	{
		key = GetNode<Label>("%Key");
		// The button draws nothing itself: its plate does, above the key row.
		var none = new StyleBoxEmpty();
		foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "hover_pressed", "focus" })
			AddThemeStyleboxOverride(state, none);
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
		if (offer.Spell is { } spell)
			Lay<SpellPlate>().Setup(offer.Upgrade is { } upgrade ? Run.Upgraded(spell, upgrade) : spell, offer.Upgrade is null ? null : spell, rangeBonus);
		else
			Lay<RelicPlate>().Setup(offer.Relic!);
	}

	/// <summary>The shop's pack: a few offers of one kind or one archetype, to pick one from.</summary>
	public void Setup(int index, PackDef pack, bool affordable)
	{
		SetMeta("tip", "pack");
		Key(index, pack.Price, affordable);
		Lay<RelicPlate>().SetupPack(pack);
	}

	/// <summary>The shop's pact: a sacrifice for a gain, never forced.</summary>
	public void Setup(int index, PactDef pact, bool possible)
	{
		SetMeta("tip", "pact");
		Key(index, 0, possible);
		Lay<RelicPlate>().SetupPact(pact);
	}

	/// <summary>A spell of the bar, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, SpellDef spell, int rangeBonus = 0)
	{
		SetMeta("tip", $"spell{index}");
		Key(index, 0, true);
		Lay<SpellPlate>().Setup(spell, null, rangeBonus);
	}

	/// <summary>A relic held, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, RelicDef relic)
	{
		SetMeta("tip", $"relic{index}");
		Key(index, 0, true);
		Lay<RelicPlate>().Setup(relic);
	}

	/// <summary>A door to the next fight: its arch, what winning gives, who waits behind it, extra enemy HP.</summary>
	public void Setup(int index, TableauDef door, GameContent content)
	{
		SetMeta("tip", $"door{index}");
		Key(index, 0, true);
		Lay<DoorPlate>().Setup(door, content);
	}

	/// <summary>The card's plate, laid at its top; the pointer goes through it to the card.</summary>
	T Lay<T>() where T : Control, new()
	{
		var plate = new T { MouseFilter = MouseFilterEnum.Ignore };
		if (plate is SpellPlate spell)
			spell.Height = height;
		else if (plate is RelicPlate relic)
			relic.Height = height;
		AddChild(plate);
		MoveChild(plate, 0);
		return plate;
	}

	/// <summary>Its key under the plate, at the left, and its price (a coin and a number) at the right.</summary>
	void Key(int index, int amount, bool enabled)
	{
		Index = index;
		key.Text = (index + 1).ToString();
		price.Visible = amount > 0;
		priceValue.Text = amount.ToString();
		priceValue.Modulate = enabled ? Ui.Gold : Ui.Red;
		price.ResetSize();
		price.Position = new Vector2(SpellPlate.PlateSize.X - price.GetCombinedMinimumSize().X - 2, height + 2);
		key.Position = key.Position with { Y = height + 2 };
		Disabled = !enabled;
		Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.5f);
	}
}
