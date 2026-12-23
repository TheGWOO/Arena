using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Game.View;

namespace Arena.Game;

public sealed partial class FightScreen
{
	Fight? peakFight;
	bool ricochet;

	string RelicName(string id) => content.Relics.TryGetValue(id, out var relic) ? relic.Name : id;

	void Explain(string line)
	{
		// Keep the tooltip short even with an oversized test kit and a long chain.
		if (hud.LastAction.Count < 7)
			hud.LastAction.Add(line);
		else if (hud.LastAction.Count == 7)
			hud.LastAction.Add("…");
	}

	void LightSources(FightEvent e)
	{
		switch (e)
		{
			case HeroMoved { Crossing: true }:
				hud.LightTrait();
				break;
			case UnitMoved moved:
				foreach (var id in moved.PushSources)
					hud.LightRelic(id);
				break;
			case Impact impact:
				foreach (var id in impact.PushSources)
					hud.LightRelic(id);
				break;
			case UnitTurned turned:
				hud.LightRelic(turned.RelicId, "Pivot");
				break;
			case Placed placed:
				hud.LightRelic(placed.RelicId);
				break;
			case RuneTriggered rune:
				hud.LightRelic(rune.RelicId, "Rune", Ui.Teal);
				break;
			case RockBurst burst:
				hud.LightRelic(burst.RelicId);
				break;
			case StatusApplied { RelicId: { } marker, PassedFrom: null }:
				hud.LightRelic(marker, "Proie");
				Explain($"{RelicName(marker)} · Proie");
				break;
			case PreyExploded powder:
				hud.LightRelic(powder.RelicId, "Boum");
				Explain($"{RelicName(powder.RelicId)} · Explosion");
				break;
			case BlastBlocked block:
				hud.LightRelic(block.RelicId, "PV", Ui.Teal);
				Explain($"{RelicName(block.RelicId)} · {block.Amount} PV sauvés");
				break;
			case Grew grew:
				Explain($"{RelicName(grew.RelicId)} · +1 charge");
				break;
			case Ricochet shot:
				if (Fight.Loadout.Hero.Signature == EffectKind.Ricochet)
					hud.LightTrait();
				ricochet = !shot.Missed;
				if (shot.Missed)
					Explain("Ricochet manqué");
				break;
		}
	}

	// Only borrow flight time if contact is next. Never step over a movement, growth or earlier victim.
	Hit? NextStrike(IReadOnlyList<FightEvent> events, int index)
	{
		index++;
		while (index < events.Count && events[index] is MultRaised)
			index++;
		return index < events.Count && events[index] is Hit { Kind: HitKind.Spell } hit && !units[hit.UnitId].Inert
			? hit : null;
	}

	static string Operand(Contribution step) =>
		(step.Bonus == HitBonus.Times ? "×" : "+") + Ui.Badge(step.Amount);

	string Cause(Contribution step) =>
		$"{(step.RelicId is { } id ? RelicName(id) : "Proie")} {Operand(step)}{(step.Bonus == HitBonus.Base ? " Base" : "")}";

	void WindUp(Hit? hit)
	{
		if (hit is null || skipping)
			return;
		var additions = hit.Contributions.Where(step => step.Bonus is HitBonus.Base or HitBonus.Mult).ToList();
		if (additions.Count == 0)
			return;
		foreach (var step in additions)
			hud.LightRelic(step.RelicId, Operand(step), step.Bonus == HitBonus.Base ? Ui.Teal : Ui.Gold);
		var last = additions[^1];
		var isBase = last.Bonus == HitBonus.Base;
		hud.HitStep(isBase ? "BASE" : "MULT DU COUP", (isBase ? "" : "×") + Ui.Number(last.Result),
			additions.Count == 1 ? Cause(last) : $"{additions.Count} bonus", isBase ? Ui.Teal : Ui.Gold);
		audio.Play("bonus");
	}

	void Multiply(Hit? hit)
	{
		if (hit is null || skipping)
			return;
		foreach (var step in hit.Contributions)
		{
			if (step.Bonus != HitBonus.Times)
				continue;
			hud.LightRelic(step.RelicId, Operand(step));
			hud.HitStep("MULT DU COUP", $"×{Ui.Number(step.Result)}", Cause(step), Ui.Gold);
		}
	}

	void Contact(Hit hit, UnitView victim)
	{
		if (hit.Contributions.Count == 0 && !hit.OpenedShell && !ricochet)
			return;
		var formula = $"{Ui.Badge(hit.Base)} × {Ui.Badge(hit.Mult)}";
		var name = hit.OpenedShell ? "Carapace ouverte" : ricochet ? "Ricochet" : victim.Name;
		Explain($"{{gold:{name} · {formula}}}");
		if (hit.Contributions.Count == 0)
			return;
		foreach (var step in hit.Contributions)
			hud.LightRelic(step.RelicId, Operand(step), step.Bonus == HitBonus.Base ? Ui.Teal : Ui.Gold);
		Explain(string.Join(" · ", hit.Contributions.Select(Cause)));
		hud.HitStep("BASE × MULT", formula, Cause(hit.Contributions[^1]), Ui.Gold);
	}
}
