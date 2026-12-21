using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One choice between two fights (scenes/ui/offer_card.tscn): the visual's plate of 82×122 (or shorter) for it (a spell's sheet, a
/// relic's medallion, the pact, the pack, a door's arch), with its key and its price under it. Full texts
/// are in the tooltip. Pressed, it is taken.
/// </summary>
sealed partial class OfferCard : Button
{
	Label key = null!, priceValue = null!;
	HBoxContainer price = null!;

	/// <summary>The plate in the hand: it lifts, turns toward the pointer, sinks when pressed (Fx/Tactile).</summary>
	public Tactile Hand { get; } = new();

	/// <summary>The content's rules, handed to its plate (<see cref="Plate.Rules"/>). Set it before <c>Setup</c>.</summary>
	public Rules Rules { get; set; } = null!;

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
			CustomMinimumSize = new Vector2(Plate.PlateSize.X, value + 14);
			Size = CustomMinimumSize;
		}
	}

	float height = Plate.PlateSize.Y;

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
		AddChild(Hand);
		MoveChild(Hand, 0);
		MouseEntered += () => Hand.Hovered = true;
		MouseExited += () => Hand.Hovered = false;
		ButtonDown += () => Hand.Pressed = true;
		ButtonUp += () => Hand.Pressed = false;
	}

	/// <summary>
	/// The card has landed (the deal's end): a rare plate catches the light once, and says so (<see cref="Tactile.Touched"/>).
	/// </summary>
	public void Reveal()
	{
		if (Hand.Rarity != Tactile.Tier.Common)
			Hand.Reveal();
	}

	/// <summary>An offer: free after a fight or in a pack, or for <see cref="Offer.Price"/> gold in the shop.</summary>
	public void Setup(int index, Offer offer, bool affordable = true, int rangeBonus = 0, int pushBonus = 0)
	{
		SetMeta("tip", $"offer{index}");
		Key(index, offer.Price, affordable);
		if (offer.Spell is { } spell)
		{
			Lay<SpellPlate>(offer.Upgrade is null ? "spell" : "upgrade", offer.Rarity).Setup(offer.Upgrade is { } upgrade ? Run.Upgraded(spell, upgrade) : spell, offer.Upgrade is null ? null : spell, rangeBonus, pushBonus);
			return;
		}
		Lay<RelicPlate>("relic", offer.Relic!.Rarity).Setup(offer.Relic!);
	}

	/// <summary>The shop's pack: a few offers of one kind or one archetype, to pick one from.</summary>
	public void Setup(int index, PackDef pack, bool affordable)
	{
		SetMeta("tip", "pack");
		Key(index, pack.Price, affordable);
		Lay<RelicPlate>("pack", pack.Rarity).SetupPack(pack);
	}

	/// <summary>The shop's pact: a sacrifice for a gain, never forced.</summary>
	public void Setup(int index, PactDef pact, bool possible)
	{
		SetMeta("tip", "pact");
		Key(index, 0, possible);
		Lay<RelicPlate>("pact").SetupPact(pact);
	}

	/// <summary>A spell of the bar, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, SpellDef spell, int rangeBonus = 0, int pushBonus = 0)
	{
		SetMeta("tip", $"spell{index}");
		Key(index, 0, true);
		Lay<SpellPlate>("spell", spell.Rarity).Setup(spell, null, rangeBonus, pushBonus);
	}

	/// <summary>A relic held, offered to be replaced by the pending pick.</summary>
	public void Setup(int index, RelicDef relic, int stacks = 0)
	{
		SetMeta("tip", $"relic{index}");
		Key(index, 0, true);
		Lay<RelicPlate>("relic", relic.Rarity).Setup(relic, stacks);
	}

	/// <summary>
	/// A door to the next fight: its arch, what winning gives, who waits behind it, extra enemy HP. A door whose reward is
	/// rare wears the rare's seal and light; one that promises a legendary (<paramref name="legendary"/>), the legendary's.
	/// </summary>
	public void Setup(int index, TableauDef door, GameContent content, bool legendary = false)
	{
		SetMeta("tip", $"door{index}");
		Key(index, 0, true);
		var promise = legendary ? Rarity.Legendary : door.Reward == Reward.Rare ? Rarity.Rare : Rarity.Common;
		var plate = Lay<DoorPlate>("door", promise);
		plate.Rarity = Tactile.TierOf(promise);
		plate.Setup(door, content);
	}

	/// <summary>The card's plate, in the hand at its top; the pointer goes through it to the card.</summary>
	T Lay<T>(string kind, Rarity rarity = Rarity.Common) where T : Plate, new()
	{
		var plate = new T { Height = height, Rules = Rules };
		Hand.Kind = kind;
		Hand.Rarity = Tactile.TierOf(rarity);
		return Hand.Hold(plate);
	}

	/// <summary>Its key under the plate, at the left, and its price (a coin and a number) at the right.</summary>
	/// <summary>Marks the specific piece the confirmation would remove, even after the pointer moves away.</summary>
	public void MarkLoss(bool selected)
	{
		key.Text = selected ? $"{Index + 1}  CÉDER" : (Index + 1).ToString();
		key.Modulate = selected ? Ui.Red : Colors.White;
	}

	void Key(int index, int amount, bool enabled)
	{
		Index = index;
		Hand.Slot = index;
		key.Text = (index + 1).ToString();
		price.Visible = amount > 0;
		priceValue.Text = amount.ToString();
		priceValue.Modulate = enabled ? Ui.Gold : Ui.Red;
		price.ResetSize();
		price.Position = new Vector2(Plate.PlateSize.X - price.GetCombinedMinimumSize().X - 2, height + 2);
		key.Position = key.Position with { Y = height + 2 };
		Disabled = !enabled;
		// out of reach, the plate stays solid and still makes one want it, only in the shade; its price says why, in red
		Hand.Modulate = enabled ? Colors.White : new Color(0.8f, 0.8f, 0.8f);
	}
}
