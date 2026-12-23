using Arena.Core.Runs;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

sealed partial class Overlay
{
	Control counter = null!;
	Label caution = null!;
	(int Slot, Offer Offer)? warned;

	void PrepareCounter()
	{
		counter = new Control { Position = new Vector2(472, 192), MouseFilter = MouseFilterEnum.Ignore };
		counter.Draw += DrawBudget;
		reward.AddChild(counter);
		caution = Header(reward, 472, 10, 160);
		caution.AddThemeFontOverride("font", Hud.Detail);
		caution.Modulate = Ui.Gold;
		caution.Size = new Vector2(160, 65);
	}

	// Toggle in place so the card under the hand stays lifted, including during a deal.
	public void UpdateReservation()
	{
		var run = s.Run;
		shownRoute = null;
		var canHold = false;
		foreach (var card in offers.GetChildren().OfType<OfferCard>())
		{
			if (card.Index >= run.Cards.Count || run.Cards[card.Index] is not { } offer)
				continue;
			var canToggle = run.CanToggleReservation(card.Index);
			canHold |= canToggle;
			card.SetClasp(run.IsReserved(offer), canToggle);
		}
		counter.Size = new Vector2(160, !canHold ? 20 : run.Reserved is null ? 62 : 76);
		counter.QueueRedraw();
		reward.QueueRedraw();
		reroll.Disabled = !run.CanReroll;
		ServicePlate.Dress(reroll, ServicePlate.Kind.Reroll, run.FreshSlots, run.RerollCost, "R");
	}

	// The receipt uses the same lock as the shelf. It stays in view while comparing prices.
	void DrawBudget()
	{
		var run = s.Run;
		void Print(string text, int y, Color colour) =>
			Ui.Write(counter, text, 80, y, 10, colour, typeface: Hud.Detail);
		Print($"Prochaine victoire  +{run.NextGold} or", 8, Ui.Gold);
		if (counter.Size.Y <= 20)
			return;
		Ui.R(counter, 8, 21, 144, 1, Hud.Line);
		var held = run.Reserved;
		var last = held is not null && run.IsLastChance(held);
		var title = held is null ? "Réserver · Maj + n°" : "Réservé";
		var colour = held is null ? Ui.Text : Ui.Teal;
		var w = Hud.Display.GetStringSize(title, fontSize: 10).X;
		counter.DrawTexture(Art.Sign("lock"), new Vector2(MathF.Round(73 - w / 2), 30), colour);
		Ui.Write(counter, title, 87, 35, 10, colour);
		if (held is null)
		{
			Print("1 place à la prochaine boutique", 50, Ui.Dim);
			return;
		}
		Print($"{held.Name} · {held.Price} or", 50, Ui.Text);
		Print(last ? "Expire au départ" : run.FinalShopAhead ? "Si tu continues après le boss"
			: $"{run.FreshSlots} places libres au retour", 65, Ui.Dim);
	}

	static string ReservationLine(Run run, Offer held) =>
		$"Réservé · {held.Name} à {held.Price} or · {run.FreshSlots} places libres";

	/// <summary>Show the cost of a swap before confirmation. Keep it on the slot selected by key.</summary>
	void ReplacementWarning(Run run)
	{
		if (s.PendingOffer is not { IsSpell: true } offer || s.HoverOffer is not { Replace: >= 0 } swap)
		{
			warned = null;
			caution.Visible = false;
			return;
		}
		var slot = swap.Replace;
		if (warned == (slot, offer))
			return;
		warned = (slot, offer);
		var lines = new List<string>();
		var lost = run.LostSource(offer, slot);
		if (lost == Requirement.Prey)
			lines.Add("Dernier marquage perdu");
		if (lost == Requirement.Bomb)
			lines.Add("Plus de pose de bombe");
		var need = run.MissingRequirement(offer, slot);
		if (need != Requirement.None)
			lines.Add(need == Requirement.Prey ? "Proie requise" : "Bombe requise");
		var hero = run.Hero;
		if (hero.Trait is { } trait && s.HasSignature)
		{
			var after = run.LoadoutWith(offer, slot);
			if (!hero.CanUseSignature(after.Bar, s.Fight.Rules, after.RangeBonus, after.ImpactMarker is not null))
				lines.Add($"{trait.Name} indisponible");
		}
		var vacated = run.VacatedCards(offer, slot);
		if (vacated.Count > 0)
			lines.Add("Offre de forge retirée · " + string.Join(", ", vacated.Select(i => $"n°{i + 1}")));
		if (run.VacatesEngraving(offer, slot))
			lines.Add("Gravure retirée de la vente");
		caution.Text = string.Join("\n", lines);
		caution.Visible = lines.Count > 0;
	}
}
