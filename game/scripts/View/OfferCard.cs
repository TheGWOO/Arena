using Arena.Core.Content;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One choice between fights. A large or compact plate, with its key and its price under it. Full texts
/// are in the tooltip. Pressed, it is taken.
/// </summary>
sealed partial class OfferCard : Button
{
	Label key = null!;
	int price;
	Button? clasp;

	/// <summary>This card stays put while the other cards are rerolled.</summary>
	public bool Reserved { get; private set; }

	/// <summary>The plate in the hand: it lifts, turns toward the pointer, sinks when pressed (Fx/Tactile).</summary>
	public Tactile Hand { get; } = new();

	/// <summary>The content's rules, handed to its plate (<see cref="Plate.Rules"/>). Set it before <c>Setup</c>.</summary>
	public Rules Rules { get; set; } = null!;

	/// <summary>
	/// Set the footprint before setup. Keep the key and price row under the moving picture.
	/// </summary>
	public float Width
	{
		get => width;
		set { width = value; Fit(); }
	}

	public float Height
	{
		get => height;
		set { height = value; Fit(); }
	}

	float width = Plate.PlateSize.X, height = Plate.PlateSize.Y;

	void Fit()
	{
		CustomMinimumSize = new Vector2(width, height + 14);
		Size = CustomMinimumSize;
	}

	/// <summary>Its place among what is on screen, as the screen's choices count it (key 1 is 0).</summary>
	public int Index { get; private set; }

	public override void _Ready()
	{
		key = GetNode<Label>("%Key");
		// The button draws nothing itself: its plate does, above the key row.
		var none = new StyleBoxEmpty();
		foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "hover_pressed", "focus" })
			AddThemeStyleboxOverride(state, none);
		key.AddThemeFontOverride("font", Hud.Detail);
		key.AddThemeColorOverride("font_color", Ui.Text);
		key.HorizontalAlignment = HorizontalAlignment.Center;
		key.VerticalAlignment = VerticalAlignment.Center;
		key.MouseFilter = MouseFilterEnum.Ignore;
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

	/// <summary>A separate hit target, even on a card the player cannot afford. Leave the tier gems above it.</summary>
	public void AddClasp(Action toggle)
	{
		clasp = new Button
		{
			FocusMode = FocusModeEnum.None, Position = new Vector2(18, Height + 3),
			Size = new Vector2(32, 14), MouseFilter = MouseFilterEnum.Stop,
		};
		Hud.Bare(clasp);
		clasp.SetMeta("tip", $"hold{Index}");
		clasp.Draw += DrawClasp;
		clasp.Pressed += toggle;
		AddChild(clasp);
	}

	public void SetClasp(bool reserved, bool available)
	{
		Reserved = reserved;
		if (clasp is null)
			return;
		// Once a returning card is released, a double click here must not buy it.
		clasp.Disabled = !available;
		clasp.MouseDefaultCursorShape = available ? CursorShape.PointingHand : CursorShape.Arrow;
		clasp.QueueRedraw();
	}

	/// <summary>A departing card cannot respond to a click meant for the new shelf.</summary>
	public void Retire()
	{
		if (clasp is not null)
		{
			clasp.MouseFilter = MouseFilterEnum.Ignore;
			clasp.RemoveMeta("tip");
			clasp.Disabled = true;
		}
	}

	void DrawClasp()
	{
		var b = clasp!;
		var y = b.GetDrawMode() == DrawMode.Pressed ? 1 : b.IsHovered() ? -1 : 0;
		var edge = b.Disabled ? Ui.Line : Reserved ? Ui.Teal : b.IsHovered() ? Ui.Gold : Ui.Line2;
		Hud.RoundBox(b, 0, 0, 32, 14, Ui.Ink, 2);
		Hud.RoundBox(b, 0, y, 32, 13, edge, 2);
		if (!Reserved)
			Hud.RoundBox(b, 1, y + 1, 30, 11, Ui.Panel2, 1);
		var glyph = Art.Sign("lock");
		if (Reserved)
			b.DrawTexture(glyph, new Vector2(12, y + 2), Ui.Ink);
		else
		{
			// The same keyhole, with the shackle swung open.
			var tint = b.Disabled ? Ui.Line2 : b.IsHovered() ? Ui.Gold : Ui.Text;
			b.DrawTextureRectRegion(glyph, new Rect2(15, y + 2, 9, 3), new Rect2(0, 0, 9, 3), tint);
			b.DrawTextureRectRegion(glyph, new Rect2(10, y + 5, 9, 6), new Rect2(0, 3, 9, 6), tint);
		}
	}

	/// <summary>The reserved item can turn up among the free choices as well.</summary>
	public void FreeMatch()
	{
		var badge = new Control { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(22, Height + 3) };
		badge.Draw += () =>
		{
			Hud.RoundBox(badge, 0, 0, Width - 24, 15, Ui.Ink);
			Ui.Write(badge, "Réservé · gratuit", (Width - 24) / 2, 7, 10, Ui.Teal, typeface: Hud.Detail);
		};
		AddChild(badge);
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
	/// A door to the next fight: its arch, what winning gives, who waits behind it, total enemy HP. A door whose reward is
	/// rare wears the rare's seal and light; one that promises a legendary (<paramref name="legendary"/>), the legendary's.
	/// </summary>
	public void Setup(int index, TableauDef door, GameContent content, long enemyHp, bool legendary = false)
	{
		SetMeta("tip", $"door{index}");
		Key(index, 0, true);
		var promise = legendary ? Rarity.Legendary : door.LootKind == Reward.Rare ? Rarity.Rare : Rarity.Common;
		var plate = Lay<DoorPlate>("door", promise);
		plate.Rarity = Tactile.TierOf(promise);
		plate.Setup(door, content, enemyHp);
	}

	/// <summary>The card's plate, in the hand at its top; the pointer goes through it to the card.</summary>
	T Lay<T>(string kind, Rarity rarity = Rarity.Common) where T : Plate, new()
	{
		var plate = new T { Width = width, Height = height, Rules = Rules };
		Hand.Kind = kind;
		Hand.Rarity = Tactile.TierOf(rarity);
		return Hand.Hold(plate);
	}

	/// <summary>Marks the specific piece the confirmation would remove, even after the pointer moves away.</summary>
	public void MarkLoss(bool selected)
	{
		key.Text = selected ? $"{Index + 1}  CÉDER" : (Index + 1).ToString();
		key.Size = new Vector2(selected ? 52 : 13, 12);
		key.Modulate = selected ? Ui.Red : Ui.Dim;
		QueueRedraw();
	}

	void Key(int index, int amount, bool enabled)
	{
		Index = index;
		Hand.Slot = index;
		price = amount;
		key.Position = new Vector2(2, height + 2);
		MarkLoss(false);
		Disabled = !enabled;
		// out of reach, the plate stays solid and still makes one want it, only in the shade; its price says why, in red
		Hand.Modulate = enabled ? Colors.White : new Color(0.8f, 0.8f, 0.8f);
	}

	/// <summary>The price stays with its shelf when the plate lifts. Keep the seal clear between the key and coin.</summary>
	public override void _Draw()
	{
		DrawRect(new Rect2(key.Position, key.Size), Ui.Line);
		DrawRect(new Rect2(key.Position, key.Size).Grow(-1), Ui.Ink);
		if (price <= 0)
			return;
		var ink = Disabled ? new Color("ff8470") : Ui.Gold;
		var tag = width - 29;
		Hud.RoundBox(this, tag, height, 28, 15, Ui.Ink, 2);
		Ui.Glyph(this, "coin", tag + 4, height + 5, ink);
		Ui.Write(this, price.ToString(), tag + 19, height + 8, 11, ink);
	}
}
