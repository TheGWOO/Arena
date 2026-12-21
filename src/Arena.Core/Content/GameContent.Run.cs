namespace Arena.Core.Content;

// The run: its steps, the rewards, the shop, packs, pacts and upgrades.
public sealed partial class GameContent
{
	static readonly Dictionary<string, Reward> Rewards = new()
	{
		["spell"] = Reward.Spell,
		["relic"] = Reward.Relic,
		["upgrade"] = Reward.Upgrade,
	};

	static readonly Dictionary<string, Reward> PactGains = new()
	{
		["relic"] = Reward.Relic,
		["upgrade"] = Reward.Upgrade,
	};

	static readonly Dictionary<string, PackKind> PackKinds = new()
	{
		["any"] = PackKind.Any,
		["spell"] = PackKind.Spell,
		["relic"] = PackKind.Relic,
	};

	static RunDef ReadRun(Fields f)
	{
		var steps = new List<IReadOnlyList<string>>();
		foreach (var step in f.Objects("steps", required: true))
		{
			var doors = step.StringList("doors");
			if (doors.Count == 0)
				step.Error("doors", "a step needs at least one door");
			step.RejectUnknown();
			steps.Add(doors);
		}
		if (steps.Count == 0)
			f.Error("steps", "a run needs at least one step");
		f.RejectUnknown();
		return new RunDef(steps);
	}

	static ShopDef ReadShop(Fields f)
	{
		var ids = new HashSet<string>();
		void Unique(Fields p, string id)
		{
			if (!ids.Add(id))
				p.Error("id", "duplicate id");
		}

		var packs = new List<PackDef>();
		foreach (var p in f.Objects("packs", required: true))
		{
			var kind = p.Choice("kind", PackKinds, PackKind.Any);
			var zone = p.String("zone", required: false);
			if (zone != "" && !Zones.Contains(zone))
				p.Error("zone", $"unknown zone '{zone}'");
			var id = p.String("id");
			Unique(p, id);
			packs.Add(new PackDef(id, p.String("name"), p.Int("price", 0, 100), kind, zone, p.Int("size", 1, 5), p.Bool("rare", fallback: false)));
			p.RejectUnknown();
		}
		var pacts = new List<PactDef>();
		foreach (var p in f.Objects("pacts", required: true))
		{
			var gain = p.Choice("gain", PactGains, Reward.None);
			var pactId = p.String("id");
			Unique(p, pactId);
			var pact = new PactDef(pactId, p.String("name"), p.Int("hp", 0, 100, fallback: 0), p.Int("max_hp", 0, 100, fallback: 0),
				p.Int("enemy_hp", 0, 500, fallback: 0), p.Int("gold", 0, 100, fallback: 0), gain);
			if (pact.Hp + pact.MaxHp + pact.EnemyHp == 0)
				p.Error("hp", "a pact costs something: hp, max_hp or enemy_hp");
			if (pact.Gold == 0 && gain == Reward.None)
				p.Error("gold", "a pact gives something: gold or a gain");
			pacts.Add(pact);
			p.RejectUnknown();
		}
		var shop = new ShopDef(
			f.Int("gold_start", 0, 100),
			f.Int("gold_per_fight", 0, 100),
			f.Int("gold_clean", 0, 100),
			f.Int("spell_price", 0, 100),
			f.Int("relic_price", 0, 100),
			f.Int("rare_price", 0, 100),
			f.Int("reroll_price", 0, 100),
			f.Int("reroll_step", 0, 100),
			f.Int("rest_price", 0, 100),
			f.Int("rest_heal", 0, 1000),
			f.Int("cards", 0, 5),
			f.Int("loot_size", 0, 5),
			f.Int("rare_odds", 1, 100),
			f.Int("pact_max_hp_floor", 1, 1000),
			ReadUpgrades(f.Object("upgrades")),
			packs,
			pacts);
		f.RejectUnknown();
		return shop;
	}

	static UpgradeRules ReadUpgrades(Fields f)
	{
		var upgrades = new UpgradeRules(
			f.Int("offers", 0, 5),
			f.Int("base_min", 0, 1000),
			f.Int("base_percent", 0, 1000),
			f.Int("max_uses", 1, 5),
			f.Int("max_range", 1, 15));
		f.RejectUnknown();
		return upgrades;
	}

	static void CheckRun(GameContent content, List<ContentError> problems)
	{
		var steps = content.Run.Steps;
		for (var i = 0; i < steps.Count; i++)
		{
			foreach (var id in steps[i])
			{
				if (content.Tableaux.FirstOrDefault(t => t.Id == id) is not { } tableau)
					problems.Add(new ContentError(RunFile, "run", "steps", $"unknown tableau '{id}'"));
				else if (i < steps.Count - 1 && tableau.Reward == Reward.None)
					problems.Add(new ContentError(TableauxFile, id, "reward", "a fight before the last needs a reward"));
			}
		}
	}
}
