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
		Headings(run, key != builtFor);
		ReplacementWarning(run);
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
			s.Flow.Leave(Ghosts(MovingCards()));
			offers.Modulate = keepClasp ? Colors.White : Colors.Transparent;
		}
		Clear(offers);
		buttons.Visible = !s.DoorsOpen;
		// Only a pack and a replacement say what they are, in the right column; the shop's services stand there.
		Shown(run);
		rest.Visible = reroll.Visible = run.Status == RunStatus.Shop && s.Pending is null;
		if (s.DoorsOpen)
			Doors(run);
		else if (s.PendingOffer is { } pending)
			Replaced(run, pending);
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
			s.Flow.Deal(MovingCards().ToList());
			keepClasp = false;
		}
	}

	bool keepClasp;

	IEnumerable<Control> MovingCards() => offers.GetChildren().OfType<Control>()
		.Where(c => !keepClasp || c is not OfferCard { Reserved: true });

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
			if (card is OfferCard offer)
				offer.Retire();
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

	/// <summary>Only the incoming plate flies into the build. Outgoing pieces leave with the other choices.</summary>
	public void Accept(Vector2 to)
	{
		if (shown.GetChildren().OfType<Fx.Plate>().FirstOrDefault() is { } incoming)
		{
			Ghosts([incoming]);
			s.Flow.Pick(incoming, to);
		}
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
			var door = Card();
			if (run.Doors.Count <= 3)
			{
				door.Width = 118;
				door.Height = 160;
			}
			door.Setup(i, run.Doors[i], s.Content, s.Route.DoorHp[i], run.LegendaryPromised(run.Doors[i]));
			lastCard.Pressed += () => s.ChooseDoor(index);
		}
	}

	void Loot(Run run)
	{
		for (var i = 0; i < run.Offers.Count; i++)
		{
			var index = i;
			var card = Card();
			if (run.Offers.Count <= 3)
			{
				bool pack = run.Status == RunStatus.Pack;
				card.Width = pack ? 110 : 136;
				card.Height = pack ? 158 : 184;
			}
			card.Setup(i, run.Offers[i], rangeBonus: run.Loadout.RangeBonus, pushBonus: run.Loadout.PushBonus);
			if (run.IsReserved(run.Offers[i]))
				card.FreeMatch();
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
			Card(ShopHeight).Setup(i, offer, run.CanBuy(i), run.Loadout.RangeBonus, run.Loadout.PushBonus);
			lastCard.Pressed += () => s.Choose(index);
			if (offer.Upgrade is null)
				lastCard.AddClasp(() => s.Reserve(index));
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
		if (run.Engraving is { } engraving)
		{
			var index = s.EngravingIndex;
			Card(ShopHeight).Setup(index, engraving, run.CanEngrave, run.Loadout.RangeBonus, run.Loadout.PushBonus);
			lastCard.Pressed += () => s.Choose(index);
		}
		var heal = Math.Min(run.MaxHp - run.Hp, run.ShopRules.RestHeal);
		rest.Disabled = !run.CanRest;
		ServicePlate.Dress(rest, ServicePlate.Kind.Rest, heal, run.ShopRules.RestPrice);
		UpdateReservation();
	}

	/// <summary>The right column's plate: the pack opened, or what a full bar is to make room for; none otherwise.</summary>
	void Shown(Run run)
	{
		Clear(shown);
		shown.RemoveMeta("tip");
		bool opened = run.Status == RunStatus.Pack && s.Pending is null;
		float width = opened ? 94 : 160;
		shown.CustomMinimumSize = new Vector2(width, Fx.Plate.PlateSize.Y);
		buttons.Position = new Vector2(632 - width, 120);
		buttons.Size = new Vector2(width, 180);
		var at = new Vector2(MathF.Round((width - Fx.Plate.PlateSize.X) / 2), 0);
		if (s.DoorsOpen)
		{
			shown.Visible = false;
			return;
		}
		if (s.PendingOffer is { } offer)
		{
			if (offer.Spell is { } spell)
				Plate<SpellPlate>(at).Setup(offer.Upgrade is { } upgrade ? Run.Upgraded(spell, upgrade) : spell, offer.Upgrade is null ? null : spell, run.Loadout.RangeBonus, run.Loadout.PushBonus);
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
				Card().Setup(i, run.Relics[i], s.Hud.GrownStacks(run.Relics[i].Id));
				lastCard.Pressed += () => s.Replace(index);
			}
			return;
		}
		for (var i = 0; i < run.Bar.Count; i++)
		{
			var index = i;
			Card().Setup(i, run.Bar[i], run.Loadout.RangeBonus, run.Loadout.PushBonus);
			lastCard.Pressed += () => s.Replace(index);
		}
	}

	OfferCard lastCard = null!;

	/// <summary>The shop's plates are shorter: its two rows breathe under the lamp and over the bottom bar.</summary>
	const float ShopHeight = 106;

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
		dealMargin = 0;
		var cards = offers.GetChildren().OfType<OfferCard>().ToList();
		var run = s.Run;
		if (s.DoorsOpen)
		{
			Row(cards, cards.Count, 248, 20, c => cards.IndexOf(c));
			if (s.Route.Fork is { } fork)
				foreach (var card in cards)
				{
					var here = run.Doors[card.Index].Id == fork.Door;
					var label = Header(shelves, card.Position.X, 65, card.Width);
					label.AddThemeFontOverride("font", Hud.Detail);
					label.AddThemeFontSizeOverride("font_size", 11);
					label.Modulate = here ? Ui.Teal : Ui.Gold;
					label.Text = here ? "Ici · boss seul" : "Avec le boss";
				}
			return;
		}
		var shop = run.Status == RunStatus.Shop && s.Pending is null;
		var split = shop ? run.Cards.Count : cards.Count > 6 ? cards.Count / 2 : Math.Min(3, cards.Count);
		var top = cards.Where(c => c.Index < split).ToList();
		var under = cards.Where(c => c.Index >= split).ToList();
		if (under.Count == 0 && run.Status != RunStatus.Shop)
		{
			var pack = run.Status == RunStatus.Pack && s.Pending is null;
			Row(top, top.Count, pack ? 240 : 257, pack ? 9 : 12, c => top.IndexOf(c));
			return;
		}
		// Four plates need a wider shelf. Keep the last hit area clear of the confirm button at x=472.
		var centre = s.Pending is not null && cards.Count > 6 ? 272 : ChoiceCentre;
		Row(top, split, shop ? 140 : 150, 14, c => c.Index, centre);
		Row(under, under.Count, shop ? 280 : 290, 14, c => under.IndexOf(c), centre);
		// A short counter can put the return above the pack legend. The receipt always identifies it.
		if (shop && top.FirstOrDefault(c => c.Index == split - 1 && run.IsLastChance(run.Cards[c.Index]!)) is { Position.X: > ChoiceCentre + 30 } last)
		{
			var label = Header(shelves, last.Position.X, 159, last.Width);
			label.AddThemeFontOverride("font", Hud.Detail);
			label.AddThemeColorOverride("font_color", Ui.Teal);
			label.Text = "Dernière chance";
		}
		if (shop)
			foreach (var card in under)
			{
				var tip = card.GetMeta("tip").AsString();
				// The legend folds behind the print, like the tag at its foot.
				var x = card.Position.X + (card.Width - 52) / 2;
				var tab = new Control { Position = new Vector2(x, 158), MouseFilter = MouseFilterEnum.Ignore };
				tab.Draw += () => Hud.RoundBox(tab, 0, 0, 52, 26, Ui.Ink);
				shelves.AddChild(tab);
				var caption = Header(tab, 0, 1, 52);
				caption.Text = tip switch { "pack" => "Paquet", "pact" => "Pacte", _ => "Gravure" };
				caption.AddThemeColorOverride("font_color", tip == "pack" ? Ui.Text : Ui.Gold);
			}
	}

	// The shelf owns the centre. Its margins determine where a tooltip can go.
	const int ChoiceCentre = Ui.W / 2;
	int dealMargin;

	Label heading = null!, detail = null!, sideTitle = null!, sideNote = null!;
	Button confirm = null!, destination = null!;
	int? lastReplacement;
	bool lastSkip;

	static Label Header(Control parent, float x, float y, float width)
	{
		var label = new Label
		{
			Position = new Vector2(x, y),
			Size = new Vector2(width, 14),
			ThemeTypeVariation = "Pixel",
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		parent.AddChild(label);
		label.AddThemeFontOverride("font", Ui.Display);
		return label;
	}

	void PrepareHeadings()
	{
		heading = Header(reward, ChoiceCentre - 150, 6, 300);
		detail = Header(reward, ChoiceCentre - 150, 40, 300);
		sideTitle = Header(reward, 472, 82, 160);
		sideNote = Header(reward, 472, 98, 160);
		foreach (var label in new[] { detail, sideNote })
			label.AddThemeFontOverride("font", Hud.Detail);
		reward.Draw += DrawCounter;
		PrepareCounter();
		destination = new Button
		{
			Position = new Vector2(472, 57), Size = new Vector2(160, 26),
			FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand, Visible = false,
		};
		destination.AddThemeFontOverride("font", Hud.Detail);
		destination.AddThemeFontSizeOverride("font_size", 11);
		destination.Pressed += () => s.ToggleDepot();
		reward.AddChild(destination);
		confirm = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 30) };
		confirm.Pressed += () =>
		{
			if (s.Replacement is { } slot)
				s.Replace(slot);
		};
		buttons.AddChild(confirm);
	}

	// Change only the way out. The goods, including a card under the pointer, stay in place.
	public void UpdateExit()
	{
		destination.Visible = s.Pending is null && s.Run.CanChooseDepot;
		if (destination.Visible)
			destination.Text = s.Run.DepotSelected ? "D · Revenir au Colosse" : "D · Choisir le Dépôt";
		reward.QueueRedraw();
	}

	// Anchor services to the hand, leaving the offer and tooltip planes untouched.
	void DrawCounter()
	{
		var run = s.Run;
		if (s.Pending is null && run.Status == RunStatus.Reward && !s.ConfirmSkip)
			s.RoomDiscoveries.Draw(reward, ChoiceCentre, 45);
		if (s.DoorsOpen && s.Route.Depot is { } depot && s.Route.Fork is { } choice)
			Hud.Caption(reward, $"Dépôt · Fourgon seul ({Ui.Number(depot.SoloHp)} PV) ou avec le {choice.Escort} ({Ui.Number(depot.EscortedHp)} PV)",
				ChoiceCentre, 268, 11, Ui.Teal);
		if (!rest.Visible)
			return;
		Hud.RoundBox(reward, 468, 90, 168, 102 + counter.Size.Y, Hud.Ink, 4);
		if (s.Route.Fork is { } fork)
		{
			var known = s.Route.Depot is not null;
			Hud.RoundBox(reward, 468, known ? 9 : 28, 168, known ? 75 : 56, Hud.Ink, 4);
			if (known)
				Hud.Caption(reward, "Dépôt ouvert après la forge", 552, 21, 11, Ui.Teal);
			Hud.Caption(reward, fork.Escort.ToUpperInvariant(), 552, 39, 9, Ui.Gold);
			Hud.Caption(reward, "L’intercepter à la forge", 552, 55, 10, Ui.Text);
			Hud.Caption(reward, "ou le laisser au boss ?", 552, 70, 10, Ui.Text);
			return;
		}
		if (s.Route.Company is { } company && run.NextDoors is [{ Boss: true }])
		{
			if (destination.Visible)
			{
				Hud.RoundBox(reward, 468, 5, 168, 81, Hud.Ink, 4);
				Discoveries.Seal(reward, 482, 16, 3);
				Hud.Caption(reward, run.DepotSelected ? "SORTIE · LE DÉPÔT" : "SORTIE · COLOSSE", 552, 16, 10, Ui.Gold);
				Hud.Caption(reward, $"{s.Route.Boss} {company}", 552, 31, 11, Ui.Text);
				var pact = s.Route.PactIncluded ? " · Pacte inclus" : "";
				Hud.Caption(reward, $"{Ui.Number(s.Route.BossHp)} PV{pact}", 552, 46, 10, Ui.Teal);
				return;
			}
			Hud.RoundBox(reward, 468, 28, 168, 56, Hud.Ink, 4);
			Hud.Caption(reward, "BOSS", 552, 39, 9, Ui.Gold);
			Hud.Caption(reward, $"{s.Route.Boss} {company}", 552, 55, 10, Ui.Text);
			Hud.Caption(reward, $"{Ui.Number(s.Route.BossHp)} PV", 552, 70, 10, Ui.Teal);
			return;
		}
		if (run.NextDoors.Select(run.EngravingFor).FirstOrDefault(o => o is not null) is not { } service)
			return;
		Hud.RoundBox(reward, 468, 28, 168, 56, Hud.Ink, 4);
		Hud.Caption(reward, "PORTE RELIQUE", 552, 39, 9, Ui.Gold);
		Hud.Caption(reward, $"Gravure · {service.Name} · {service.Price} or", 552, 55, 10, Ui.Text);
		Hud.Caption(reward, CardText.EngravingEffect(service), 552, 70, 10, Ui.Teal);
	}

	void Headings(Run run, bool rebuild)
	{
		if (!rebuild && lastReplacement == s.Replacement && lastSkip == s.ConfirmSkip)
			return;
		lastReplacement = s.Replacement;
		lastSkip = s.ConfirmSkip;
		UpdateExit();
		bool wide = (run.Status is RunStatus.Reward or RunStatus.Pack) && s.Pending is null;
		bool services = run.Status == RunStatus.Shop && s.Pending is null;
		bool opened = run.Status == RunStatus.Pack && s.Pending is null;
		counter.Visible = services;
		sideTitle.Position = opened ? new Vector2(538, 86) : new Vector2(472, services ? 99 : 82);
		sideTitle.Size = new Vector2(opened ? 94 : 160, 14);
		sideTitle.AddThemeFontSizeOverride("font_size", services ? 12 : 10);
		sideNote.Position = opened ? new Vector2(538, 100) : new Vector2(472, 98);
		sideNote.Size = new Vector2(opened ? 94 : 160, 14);
		heading.AddThemeFontSizeOverride("font_size", s.Pending is not null ? 11 : wide ? 22 : 16);
		heading.Modulate = Ui.Text;
		sideTitle.Modulate = services ? Ui.Text : Ui.Gold;
		detail.Modulate = wide ? Ui.Gold : Ui.Text;
		detail.Text = sideTitle.Text = sideNote.Text = "";
		confirm.Visible = false;
		if (s.DoorsOpen)
		{
			heading.Text = s.Route.Fork is { } fork ? $"Où affronter le {fork.Escort} ?" : "Choisis ton combat";
			if (run.Doors.Select(run.EngravingFor).FirstOrDefault(o => o is not null) is { } service)
			{
				detail.Text = $"Porte Relique · Gravure · {CardText.Engraving(service)}";
				if (run.Reserved is { } saved)
					detail.Text += "\n" + ReservationLine(run, saved);
				detail.Modulate = Ui.Gold;
			}
			else if (run.Reserved is { } held)
			{
				detail.Text = ReservationLine(run, held);
				detail.Modulate = Ui.Teal;
			}
			else if (s.Route.Fork is not null)
				detail.Text = "Il explose à sa mort.";
			return;
		}
		if (s.Pending is { } p && s.PendingOffer is { } offer)
		{
			heading.Text = offer.IsRelic ? "QUELLE RELIQUE CÉDER ?" : "QUEL SORT CÉDER ?";
			sideTitle.Text = p.Shop ? $"ACHAT · {offer.Price} OR" : "TU REÇOIS";
			sideNote.Text = offer.Name;
			foreach (var card in offers.GetChildren().OfType<OfferCard>())
				card.MarkLoss(card.Index == s.Replacement);
			if (s.Replacement is { } slot)
			{
				var name = offer.IsRelic ? run.Relics[slot].Name : run.Bar[slot].Name;
				heading.Text = $"CÉDER {name} POUR {offer.Name} ?";
				if (heading.GetMinimumSize().X > 300)
					heading.Text = $"CÉDER {name} ?";
				heading.Modulate = Ui.Ember;
				confirm.Text = $"CÉDER · TOUCHE {slot + 1}";
				confirm.Visible = true;
			}
			return;
		}
		if (run.Status == RunStatus.Shop)
		{
			heading.Text = run.Phase switch
			{
				Phase.Spells => "Boutique · Sorts",
				Phase.Forge => "Forge · Améliorations",
				_ => "Boutique · Reliques",
			};
			sideTitle.Text = "Services";
			if (run.Engraving is null && run.Cards.All(c => c is null))
				detail.Text = run.CanReroll ? "ÉTAL VIDE · R POUR RELANCER" : "ÉTAL VIDE";
			return;
		}
		if (run.Status == RunStatus.Pack)
		{
			detail.Text = $"{run.OpenedPack?.Name}  ·  Garde une carte";
			sideTitle.Text = "Déjà payé";
			sideNote.Text = "Non remboursable";
		}
		else if (s.RoomDiscoveries == default)
			detail.Text = "Récompense";
		heading.Text = run.Offers.All(o => o.IsRelic) ? "Choisis une relique"
			: run.Offers.All(o => o.Upgrade is not null) ? "Améliore un sort"
			: run.Offers.All(o => o.IsSpell) ? "Choisis un sort"
			: "Choisis une carte";
		if (s.ConfirmSkip)
		{
			detail.Modulate = Ui.Ember;
			detail.Text = run.Status == RunStatus.Pack ? "RENONCER SANS REMBOURSEMENT ?" : "RENONCER AU GAIN ?";
		}
	}

	/// <summary>What a choice is, for its shelf: a new spell, an upgrade, a relic; the rest (pack, pact, door, a held piece) apart.</summary>
	enum Kind { Spell, Upgrade, Relic, Return, Other }

	Kind KindOf(OfferCard card)
	{
		var run = s.Run;
		if (s.DoorsOpen || s.Pending is not null)
			return Kind.Other;
		var offer = run.Status == RunStatus.Shop
			? card.Index < run.Cards.Count ? run.Cards[card.Index] : null
			: card.Index < run.Offers.Count ? run.Offers[card.Index] : null;
		return offer is null ? Kind.Other : run.IsLastChance(offer) ? Kind.Return
			: offer.IsRelic ? Kind.Relic : offer.Upgrade is not null ? Kind.Upgrade : Kind.Spell;
	}

	/// <summary>
	/// A row of <paramref name="slots"/> places with its top at <paramref name="foot"/>, and the cards in them; a shelf
	/// under each run of one kind. A purchased card leaves the other hit targets exactly where they were.
	/// </summary>
	void Row(List<OfferCard> cards, int slots, float foot, float gap, Func<OfferCard, int> slot, int centre = ChoiceCentre)
	{
		if (slots == 0)
			return;
		var width = cards.FirstOrDefault()?.Width ?? Fx.Plate.PlateSize.X;
		var kinds = new Kind[slots];
		for (var i = 0; i < slots; i++)
			kinds[i] = cards.FirstOrDefault(c => slot(c) == i) is { } card ? KindOf(card) : i > 0 ? kinds[i - 1] : Kind.Other;
		var pitch = width + gap;
		var x0 = MathF.Round(centre - ((slots - 1) * pitch + width) / 2);
		if (width >= 110)
			dealMargin = (int)x0;
		for (var start = 0; width <= 82 && start < slots;)
		{
			var end = start;
			while (end + 1 < slots && kinds[end + 1] == kinds[start])
				end++;
			var left = start == 0 ? 12 : 3;
			var right = end == slots - 1 ? 12 : 3;
			shelves.AddChild(new Shelf { Position = new Vector2(x0 + start * pitch - left, foot),
				Size = new Vector2((end - start) * pitch + width + left + right, Shelf.Height) });
			start = end + 1;
		}
		foreach (var card in cards)
		{
			card.Size = card.GetCombinedMinimumSize();
			card.Position = new Vector2(x0 + slot(card) * pitch, foot - card.Height);
		}
	}
}
