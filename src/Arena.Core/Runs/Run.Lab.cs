using Arena.Core.Content;
using Arena.Core.Fights;

namespace Arena.Core.Runs;

/// <summary>One replayable developer action. Value carries catalogue ids, Index a balance or card slot.</summary>
public sealed record LabEdit(string Kind, string Value = "", int Index = 0);

public sealed partial class Run
{
	public bool Invincible => Fight.Invincible;

	/// <summary>Portable base equipment, without forge upgrades or growth. A replay retains both.</summary>
	public string LabKit => string.Join(',', bar.Select(s => s.Id).Concat(relics.Select(r => r.Id)));

	/// <summary>Preview the initial doors of a fresh run, independent of this run's interceptions and draws.</summary>
	public IReadOnlyList<IReadOnlyList<TableauDef>> LabDoors(ulong seed)
	{
		var preview = new RunRoute(content, seed);
		return Enumerable.Range(0, preview.FightCount).Select(preview.DoorsAt).ToArray();
	}

	/// <summary>Validate before changing anything, including when reading an older favourite or recording.</summary>
	public bool TryEdit(LabEdit edit)
	{
		if (edit?.Value is null || Status is RunStatus.Won or RunStatus.Lost
			|| Status == RunStatus.Fighting && Fight.Status != FightStatus.Playing)
			return false;
		var (kind, id, n) = edit;
		if (kind == "offer")
			return ReplaceOffer(id, n);
		if (kind == "gold" && id == "" && n is >= 0 and <= 9999)
		{
			Gold = n;
			return true;
		}
		if (Status != RunStatus.Fighting)
			return false;
		if (kind is "kit" or "add" or "remove")
			return n == 0 && Equip(kind, id);
		if (id != "")
			return false;
		switch (kind)
		{
			case "retry" when n == 0:
				RetryFight();
				return true;
			case "win" when n == 0:
				Win();
				return true;
			case "ap" or "mp" when n is >= 0 and <= 99:
			case "hp" when n >= 1 && n <= Fight.MaxHp:
			case "invincible" when n is 0 or 1:
				Fight.SetVitals(kind == "hp" ? n : Fight.Hp, kind == "ap" ? n : Fight.ActionPoints,
					kind == "mp" ? n : Fight.MovementPoints, kind == "invincible" ? n == 1 : Invincible);
				return true;
			default:
				return false;
		}
	}

	// Editing one piece preserves the others' upgrades. Like Grant, this re-enters the current room.
	bool Equip(string kind, string value)
	{
		var spells = kind == "kit" ? [] : bar.ToList();
		var held = kind == "kit" ? [] : relics.ToList();
		if (kind == "remove")
		{
			if (spells.RemoveAll(s => s.Id == value) + held.RemoveAll(r => r.Id == value) != 1)
				return false;
		}
		else
		{
			foreach (var id in kind == "kit" ? value.Split(',') : [value])
			{
				if (content.Spells.TryGetValue(id, out var spell) && !content.Relics.ContainsKey(id) && spells.All(s => s.Id != id))
					spells.Add(spell);
				else if (content.Relics.TryGetValue(id, out var relic) && !content.Spells.ContainsKey(id) && !held.Contains(relic))
					held.Add(relic);
				else
					return false;
			}
		}
		if (spells.Count == 0 || spells.Count > content.Rules.MaxSpells || held.Count > content.Rules.MaxRelics)
			return false;

		bar.Clear();
		bar.AddRange(spells);
		relics.Clear();
		relics.AddRange(held);
		if (kind == "kit")
			stacks.Clear();
		else if (kind == "remove")
			stacks.Remove(value);
		if (Reserved is { } reserved && (bar.Any(s => s.Id == reserved.Id) || relics.Any(r => r.Id == reserved.Id)))
			Reserved = null;
		Hp = Math.Min(Hp, MaxHp);
		RetryFight();
		return true;
	}

	bool ReplaceOffer(string id, int slot)
	{
		if (slot < 0 || bar.Any(s => s.Id == id) || relics.Any(r => r.Id == id))
			return false;
		var spell = content.Spells.GetValueOrDefault(id);
		var relic = content.Relics.GetValueOrDefault(id);
		if ((spell is null) == (relic is null))
			return false;
		var item = new Offer(spell, relic);
		if (Status == RunStatus.Reward && slot < loot.Count && loot.All(o => o.Id != id))
		{
			var next = loot.ToArray();
			next[slot] = item;
			loot = next;
			return true;
		}
		if (Status != RunStatus.Shop || slot >= cards.Count || cards[slot] is { } prior && IsReserved(prior)
			|| cards.Any(c => c?.Id == id) || pack?.Contents.Any(o => o.Id == id) == true)
			return false;
		cards[slot] = item with { Price = ShopRules.PriceOf(item.IsSpell, item.Rarity) };
		Remember([item]);
		return true;
	}
}
