using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

sealed partial class Overlay
{
	// ---- The offers between two fights ----

	/// <summary>
	/// The panel between two fights: the free loot after a win, the shop, an open pack, the slot a pick replaces, then
	/// the doors to the next fight; all above the hero's current stats, bar and relics, so a pick is made knowing what
	/// it adds to.
	/// </summary>
	void Reward()
	{
		var open = s.RewardOpen || s.DoorsOpen;
		if (!open)
		{
			if (rewardShown)
				Close();
			reward.Visible = closing;
			return;
		}
		reward.Visible = true;
		if (!rewardShown)
		{
			rewardShown = openNext = true;
			closing = false;
			reward.Modulate = Colors.Transparent;
		}
		var run = s.Run;
		var key = $"{run.Status}{run.FightIndex}{s.Pending}";
		if (key == builtFor)
		{
			Arrive();
			return;
		}
		builtFor = key;
		var screen = $"{key}{run.RerollCost}";
		if (screen != dealtFor)
		{
			dealtFor = screen;
			dealNext = true;
			s.Flow.Leave(Ghosts(offers.GetChildren().OfType<Control>()));
			offers.Modulate = Colors.Transparent;
		}
		Clear(offers);
		buttons.Visible = !s.DoorsOpen;
		// Only a pack and a replacement say what they are, in the right column; the shop's services stand there.
		Shown(run);
		rest.Visible = reroll.Visible = run.Status == RunStatus.Shop && s.Pending is null;
		if (s.DoorsOpen)
			Doors(run);
		else if (s.Pending is { } p)
			Replaced(run, p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index]);
		else if (run.Status == RunStatus.Shop)
			Shop(run);
		else
			Loot(run);
		s.PulseSlot(NewSpellSlot(run));
		if (ForcedTiers is { } tiers)
		{
			foreach (var card in offers.GetChildren().OfType<OfferCard>())
				if (card.Index < tiers.Length)
				{
					// the hand and the plate both: the plate draws the seal and the frame, the hand the light
					card.Hand.Rarity = (Tactile.Tier)tiers[card.Index];
					foreach (var plate in Plates(card.Hand))
						plate.Rarity = card.Hand.Rarity;
				}
		}
		CallDeferred(MethodName.Lay);
	}

	/// <summary>The frame after a build, once laid out: the panel opens, the cards are dealt.</summary>
	void Arrive()
	{
		if (openNext)
		{
			openNext = false;
			s.Flow.PanelIn(reward);
		}
		if (dealNext)
		{
			dealNext = false;
			offers.Modulate = Colors.White;
			s.Flow.Deal(offers.GetChildren().OfType<Control>().ToList());
		}
	}

	/// <summary>The plates under <paramref name="node"/> (the hand holds its plate in a viewport).</summary>
	static IEnumerable<Fx.Plate> Plates(Node node)
	{
		foreach (var child in node.GetChildren())
		{
			if (child is Fx.Plate plate)
				yield return plate;
			foreach (var inner in Plates(child))
				yield return inner;
		}
	}

	/// <summary>The offers close: the cards left leave, the panel goes.</summary>
	void Close()
	{
		rewardShown = openNext = dealNext = false;
		s.PulseSlot(-1);
		builtFor = dealtFor = "";
		offers.Modulate = Colors.White;
		s.Flow.Leave(Ghosts(offers.GetChildren().OfType<Control>()));
		closing = true;
		s.Flow.PanelOut(reward, () =>
		{
			if (!rewardShown)
				closing = false;
		});
	}

	/// <summary>Takes cards out of their container onto the ghost layer, where they stay put, inert, for an exit.</summary>
	List<Control> Ghosts(IEnumerable<Control> cards)
	{
		var list = cards.ToList();
		foreach (var card in list)
		{
			card.Reparent(ghosts);
			card.MouseFilter = MouseFilterEnum.Ignore;
			card.RemoveMeta("tip");
			if (card is BaseButton button)
				button.Disabled = true;
		}
		return list;
	}

	/// <summary>
	/// The card the player takes (its index as on screen: an offer, a shop card, the pack, the pact, a door, a slot to
	/// replace) flies to <paramref name="to"/>; call before the core changes, while the card is still on screen.
	/// </summary>
	public void Take(int index, Vector2? to)
	{
		if (offers.GetChildren().OfType<OfferCard>().FirstOrDefault(c => c.Index == index) is not { } card)
			return;
		var rest = card.Modulate;
		Ghosts([card]);
		card.Modulate = rest;
		s.Flow.Pick(card, to);
	}

	/// <summary>The bar slot a spell on offer would fill, or -1: none on offer, or the bar is full.</summary>
	int NewSpellSlot(Run run)
	{
		if (s.DoorsOpen || s.Pending is not null || run.Bar.Count >= s.Content.Rules.MaxSpells)
			return -1;
		var shown = run.Status == RunStatus.Shop ? run.Cards.Where(c => c is not null).Select(c => c!) : run.Offers;
		return shown.Any(o => o.IsSpell) ? run.Bar.Count : -1;
	}

	void Doors(Run run)
	{
		for (var i = 0; i < run.Doors.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Doors[i], s.Content, run.LegendaryPromised(run.Doors[i]));
			lastCard.Pressed += () => s.ChooseDoor(index);
		}
	}

	void Loot(Run run)
	{
		for (var i = 0; i < run.Offers.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Offers[i], rangeBonus: run.Loadout.RangeBonus);
			lastCard.Pressed += () => s.Choose(index);
		}
	}

	void Shop(Run run)
	{
		for (var i = 0; i < run.Cards.Count; i++)
		{
			if (run.Cards[i] is not { } offer)
				continue;
			var index = i;
			Card(ShopHeight).Setup(i, offer, run.CanBuy(i), run.Loadout.RangeBonus);
			lastCard.Pressed += () => s.Choose(index);
		}
		if (run.Pack is { } pack)
		{
			Card(ShopHeight).Setup(run.Cards.Count, pack, run.CanOpenPack);
			lastCard.Pressed += () => s.Choose(run.Cards.Count);
		}
		if (run.Pact is { } pact)
		{
			// its key follows the cards' or the pack's: no gap where the forge has no pack
			Card(ShopHeight).Setup(run.Cards.Count + (run.Pack is null ? 0 : 1), pact, run.CanTakePact);
			lastCard.Pressed += () => s.Choose(run.Cards.Count + 1);
		}
		var heal = Math.Min(run.MaxHp - run.Hp, run.ShopRules.RestHeal);
		rest.Disabled = !run.CanRest;
		ServicePlate.Dress(rest, ServicePlate.Kind.Rest, heal, run.ShopRules.RestPrice);
		reroll.Disabled = !run.CanReroll;
		ServicePlate.Dress(reroll, ServicePlate.Kind.Reroll, 0, run.RerollCost, "R");
	}

	/// <summary>The right column's plate: the pack opened, or what a full bar is to make room for; none otherwise.</summary>
	void Shown(Run run)
	{
		Clear(shown);
		shown.RemoveMeta("tip");
		var at = new Vector2(MathF.Round((160 - Fx.Plate.PlateSize.X) / 2), 0);
		if (s.DoorsOpen)
		{
			shown.Visible = false;
			return;
		}
		if (s.Pending is { } p)
		{
			var offer = p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index];
			if (offer.Spell is { } spell)
				Plate<SpellPlate>(at).Setup(offer.Upgrade is { } upgrade ? Run.Upgraded(spell, upgrade) : spell, offer.Upgrade is null ? null : spell, run.Loadout.RangeBonus);
			else
				Plate<RelicPlate>(at).Setup(offer.Relic!);
			shown.SetMeta("tip", "placing");
		}
		else if (run.Status == RunStatus.Pack && run.OpenedPack is { } pack)
		{
			Plate<RelicPlate>(at).SetupPack(pack);
			shown.SetMeta("tip", "opened");
		}
		shown.Visible = shown.GetChildCount() > 0;
	}

	T Plate<T>(Vector2 at) where T : Fx.Plate, new()
	{
		var plate = new T { MouseFilter = MouseFilterEnum.Ignore, Position = at, Rules = s.Content.Rules };
		shown.AddChild(plate);
		return plate;
	}

	/// <summary>The bar is full: what the pending pick replaces.</summary>
	void Replaced(Run run, Offer offer)
	{
		if (offer.IsRelic)
		{
			for (var i = 0; i < run.Relics.Count; i++)
			{
				var index = i;
				Card().Setup(i, run.Relics[i]);
				lastCard.Pressed += () => s.Replace(index);
			}
			return;
		}
		for (var i = 0; i < run.Bar.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Bar[i], run.Loadout.RangeBonus);
			lastCard.Pressed += () => s.Replace(index);
		}
	}

	OfferCard lastCard = null!;

	/// <summary>The shop's plates are shorter: its two rows breathe under the lamp and over the bottom bar.</summary>
	const float ShopHeight = 100;

	OfferCard Card(float height = 0)
	{
		var card = lastCard = OfferScene.Instantiate<OfferCard>();
		card.Rules = s.Content.Rules;
		offers.AddChild(card);
		if (height > 0)
			card.Height = height;
		return card;
	}

	/// <summary>Empties a container at once, so its size is measured without the old children.</summary>
	static void Clear(Node container)
	{
		foreach (var child in container.GetChildren())
		{
			container.RemoveChild(child);
			child.QueueFree();
		}
	}

	/// <summary>
	/// The offers on the antechamber's shelves, centred on the screen: one row (doors on their sill), or the shop's
	/// cards over its pack and pact. A shop card bought leaves its place empty. A row holding more than one kind (a spell,
	/// an upgrade, a relic) splits into one shelf per kind, apart, so each choice reads as one kind.
	/// </summary>
	void Lay()
	{
		Clear(shelves);
		var cards = offers.GetChildren().OfType<OfferCard>().ToList();
		var run = s.Run;
		if (s.DoorsOpen)
		{
			Row(cards, cards.Count, 236, 30, c => cards.IndexOf(c));
			return;
		}
		var split = run.Status == RunStatus.Shop && s.Pending is null ? run.Cards.Count : cards.Count > 3 ? 3 : cards.Count;
		var top = cards.Where(c => c.Index < split).ToList();
		var under = cards.Where(c => c.Index >= split).ToList();
		if (under.Count == 0 && run.Status != RunStatus.Shop)
		{
			Row(top, top.Count, 218, 14, c => top.IndexOf(c));
			return;
		}
		var shop = run.Status == RunStatus.Shop && s.Pending is null;
		Row(top, split, shop ? 140 : 150, 14, c => c.Index);
		Row(under, under.Count, shop ? 280 : 290, 14, c => under.IndexOf(c));
	}

	/// <summary>Between two shelves of a row, each of one kind.</summary>
	const float KindGap = 34;

	/// <summary>What a choice is, for its shelf: a new spell, an upgrade, a relic; the rest (pack, pact, door, a held piece) apart.</summary>
	enum Kind { Spell, Upgrade, Relic, Other }

	Kind KindOf(OfferCard card)
	{
		var run = s.Run;
		if (s.DoorsOpen || s.Pending is not null)
			return Kind.Other;
		var offer = run.Status == RunStatus.Shop
			? card.Index < run.Cards.Count ? run.Cards[card.Index] : null
			: card.Index < run.Offers.Count ? run.Offers[card.Index] : null;
		return offer is null ? Kind.Other : offer.IsRelic ? Kind.Relic : offer.Upgrade is not null ? Kind.Upgrade : Kind.Spell;
	}

	/// <summary>
	/// A row of <paramref name="slots"/> places with its top at <paramref name="foot"/>, and the cards in them; a shelf
	/// under each run of one kind. An empty place (a card bought) keeps the kind before it.
	/// </summary>
	void Row(List<OfferCard> cards, int slots, float foot, float gap, Func<OfferCard, int> slot)
	{
		if (slots == 0)
			return;
		var size = Fx.Plate.PlateSize;
		var kinds = new Kind[slots];
		for (var i = 0; i < slots; i++)
			kinds[i] = cards.FirstOrDefault(c => slot(c) == i) is { } card ? KindOf(card) : i > 0 ? kinds[i - 1] : Kind.Other;
		var xs = new float[slots];
		for (var i = 1; i < slots; i++)
			xs[i] = xs[i - 1] + size.X + (kinds[i] == kinds[i - 1] ? gap : KindGap);
		var x0 = MathF.Round((Ui.W - (xs[^1] + size.X)) / 2);
		for (var start = 0; start < slots;)
		{
			var end = start;
			while (end + 1 < slots && kinds[end + 1] == kinds[start])
				end++;
			var left = x0 + xs[start];
			shelves.AddChild(new Shelf { Position = new Vector2(left - 12, foot), Size = new Vector2(xs[end] - xs[start] + size.X + 24, Shelf.Height) });
			start = end + 1;
		}
		foreach (var card in cards)
		{
			card.Size = card.GetCombinedMinimumSize();
			card.Position = new Vector2(x0 + xs[slot(card)], foot - card.Height);
		}
	}
}
