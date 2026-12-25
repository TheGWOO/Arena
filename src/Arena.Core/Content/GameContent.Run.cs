namespace Arena.Core.Content;

// The run: its steps, the rewards, the shop, packs, pacts and upgrades.
public sealed partial class GameContent
{
	static readonly Dictionary<string, Reward> Rewards = new()
	{
		["spell"] = Reward.Spell,
		["relic"] = Reward.Relic,
		["upgrade"] = Reward.Upgrade,
		["rare"] = Reward.Rare,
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
		var stages = new List<StageDef>();
		foreach (var stage in f.Objects("stages", required: true))
		{
			var steps = new List<IReadOnlyList<string>>();
			foreach (var step in stage.Objects("steps", required: true))
			{
				var doors = step.StringList("doors");
				if (doors.Count == 0)
					step.Error("doors", "a step needs at least one door");
				step.RejectUnknown();
				steps.Add(doors);
			}
			if (steps.Count == 0)
				stage.Error("steps", "a stage needs at least one step");
			var definition = new StageDef(stage.Int("hp_percent", 10, 100_000), stage.Int("damage_percent", 10, 10_000), steps);
			if (stage.Has("interception"))
			{
				var i = stage.Object("interception");
				var choice = new Interception(i.String("enemy"), i.String("door"), i.String("solo_boss"));
				if (i.Has("depot"))
				{
					var depot = i.Object("depot");
					choice = choice with { Depot = new DepotDef(depot.String("boss"), depot.String("solo_boss")) };
					depot.RejectUnknown();
				}
				definition = definition with { Interception = choice };
				i.RejectUnknown();
			}
			stages.Add(definition);
			stage.RejectUnknown();
		}
		if (stages.Count == 0)
			f.Error("stages", "a run needs at least one stage");
		var endless = f.Object("endless");
		var variations = new List<Variation>();
		foreach (var group in f.Objects("variations", required: false))
		{
			var boards = group.StringList("boards");
			var alternatives = new List<IReadOnlyList<string>>();
			foreach (var option in group.Objects("alternatives", required: true))
			{
				var ids = option.StringList("boards");
				if (ids.Count != boards.Count || ids.Distinct().Count() != ids.Count)
					option.Error("boards", "supply one distinct replacement per board");
				alternatives.Add(ids);
				option.RejectUnknown();
			}
			if (boards.Count == 0 || alternatives.Count == 0)
				group.Error("alternatives", "a variation needs boards and alternatives");
			variations.Add(new Variation(boards, alternatives));
			group.RejectUnknown();
		}
		var run = new RunDef(stages, endless.Int("hp_percent", 100, 10_000), endless.Int("damage_percent", 100, 10_000), f.Int("heart", 0, 1000))
		{
			Variations = variations,
		};
		endless.RejectUnknown();
		f.RejectUnknown();
		return run;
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
			var id = p.String("id");
			Unique(p, id);
			var pack = new PackDef(id, p.String("name"), p.Int("price", 0, 100), kind, zone, p.Int("size", 1, 5), p.Choice("rarity", Rarities, Rarity.Common));
			if (pack.Rarity is Rarity.Uncommon or Rarity.Legendary)
				p.Error("rarity", "a pack is common or rare: legendaries come from bosses only");
			packs.Add(pack);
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
			f.Int("reroll_price", 0, 100),
			f.Int("reroll_step", 0, 100),
			f.Int("rest_price", 0, 100),
			f.Int("rest_heal", 0, 1000),
			f.Int("cards", 0, 5),
			f.Int("loot_size", 0, 5),
			f.Int("pact_max_hp_floor", 1, 1000),
			ReadUpgrades(f.Object("upgrades")),
			ReadRarity(f.Object("rarity")),
			packs,
			pacts,
			f.Int("gold_boss", 0, 100),
			f.Int("upgrade_price", 0, 100, fallback: 0))
		{
			SharedActions = ReadActions(f),
			Engraving = f.Has("engraving") ? ReadEngraving(f.Object("engraving")) : null,
		};
		f.RejectUnknown();
		return shop;
	}

	static EngravingRules ReadEngraving(Fields f)
	{
		var rules = new EngravingRules(f.Int("from_stage", 1, 100), f.Int("price", 1, 100), f.Int("push", 1, 50));
		f.RejectUnknown();
		return rules;
	}

	static Dictionary<string, string> ReadActions(Fields f)
	{
		var actions = new Dictionary<string, string>();
		foreach (var group in f.Objects("same_action", required: false))
		{
			var spells = group.StringList("spells");
			if (spells.Count < 2)
				group.Error("spells", "a shared action needs at least two spells");
			foreach (var id in spells)
			{
				if (!actions.TryAdd(id, spells[0]))
					group.Error("spells", $"spell '{id}' already belongs to an action");
			}
			group.RejectUnknown();
		}
		return actions;
	}

	static RarityRules ReadRarity(Fields f)
	{
		var weights = f.Object("weights");
		var prices = f.Object("prices");
		var rarity = new RarityRules(
			weights.Int("common", 1, 100),
			weights.Int("uncommon", 1, 100),
			weights.Int("rare", 1, 100),
			prices.Int("uncommon", 0, 100),
			prices.Int("rare", 0, 100),
			f.Int("rare_odds", 1, 100),
			f.Int("legendary_odds", 1, 100),
			f.Int("legendary_by", 0, 10));
		weights.RejectUnknown();
		prices.RejectUnknown();
		f.RejectUnknown();
		return rarity;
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
		foreach (var stage in content.Run.Stages)
			if (stage.Interception is { } choice)
				CheckInterception(content, stage, choice, problems);
		foreach (var spell in content.Shop.SharedActions.Keys)
		{
			if (!content.Spells.ContainsKey(spell))
				problems.Add(new ContentError(ShopFile, "shop", "same_action", $"unknown spell '{spell}'"));
		}
		var steps = content.Run.Steps;
		var available = steps.SelectMany(step => step).ToHashSet();
		foreach (var group in content.Run.Variations)
		{
			foreach (var id in group.Boards)
			{
				if (!available.Remove(id))
					problems.Add(new ContentError(RunFile, "run", "variations", $"missing or repeated route board '{id}'"));
			}
			foreach (var option in group.Alternatives)
			foreach (var (id, alternate) in group.Boards.Zip(option))
			{
				if (content.Tableaux.FirstOrDefault(t => t.Id == alternate) is not { } replacement)
					problems.Add(new ContentError(RunFile, "run", "variations", $"unknown board '{alternate}'"));
				else if (content.Tableaux.FirstOrDefault(t => t.Id == id) is { } source &&
					(source.Reward != replacement.Reward || source.Boss != replacement.Boss))
					problems.Add(new ContentError(RunFile, "run", "variations", $"'{alternate}' changes the reward or boss flag of '{id}'"));
			}
		}
		for (var i = 0; i < steps.Count; i++)
		{
			foreach (var id in steps[i])
			{
				if (content.Tableaux.FirstOrDefault(t => t.Id == id) is not { } tableau)
					problems.Add(new ContentError(RunFile, "run", "steps", $"unknown tableau '{id}'"));
				else if (i < steps.Count - 1 && tableau.Reward == Reward.None && !tableau.Boss)
					problems.Add(new ContentError(TableauxFile, id, "reward", "a fight before the last needs a reward (a boss's is rare)"));
			}
		}
	}

	static void CheckInterception(GameContent content, StageDef stage, Interception choice, List<ContentError> problems)
	{
		void Error(string reason) => problems.Add(new ContentError(RunFile, "stage", "interception", reason));

		if (!content.Enemies.TryGetValue(choice.Enemy, out var enemy) || enemy.IsObject || !enemy.Has(Quirk.Explodes))
		{
			Error($"expected an exploding enemy for the escort, got '{choice.Enemy}'");
			return;
		}
		var fork = stage.Steps.TakeLast(2).SelectMany(s => s).ToHashSet();
		if (stage.Steps.Count < 3 || stage.Steps[^2].Count != 2 || !stage.Steps[^2].Contains(choice.Door)
			|| stage.Steps[^1] is not [var boss] || fork.Count != 3 || content.Run.Variations.Any(v => fork.Overlaps(v.Boards)))
		{
			Error("use two fixed doors including the interception, then one fixed boss");
			return;
		}
		var pass = stage.Steps[^2].Single(id => id != choice.Door);
		TableauDef? Board(string id) => content.Tableaux.FirstOrDefault(t => t.Id == id);
		if (Board(pass) is not { Boss: false } earlier || Board(choice.Door) is not { Boss: false } stop
			|| Board(boss) is not { Boss: true } escorted || Board(choice.SoloBoss) is not { Boss: true } alone)
		{
			Error("supply valid fork and boss tableaux");
			return;
		}
		bool AddsEscort(TableauDef withEscort, TableauDef without)
		{
			var cells = string.Concat(withEscort.Layout);
			return cells.Count(c => c == enemy.Glyph) == 1 && cells.Replace(enemy.Glyph, Floor) == string.Concat(without.Layout)
				&& (withEscort with { Id = without.Id, Layout = without.Layout }) == without;
		}
		bool ValidPair(TableauDef pair, TableauDef solo) =>
			AddsEscort(pair, solo) && stop.HpPercent == pair.HpPercent
			&& string.Concat(solo.Layout).Count(c => content.EnemyByGlyph(c) is { IsObject: false }) == 1;
		if (!AddsEscort(stop, earlier) || !ValidPair(escorted, alone))
			Error("move exactly one escort between matching encounters and leave the boss alone");
		if (choice.Depot is not { } depot)
			return;
		var crate = DepotDef.Crate;
		if (content.Run.Stages is not [{ Steps.Count: 3, Interception: not null }, { Steps.Count: 3 } last] || stage != last
			|| content.Run.Stages.SelectMany(s => s.Steps[1]).Any(id =>
				Board(id) is not { Reward: Reward.Upgrade } room || room.Layout.Count <= crate.Y
				|| room.Layout[crate.Y].Length <= crate.X || room.Layout[crate.Y][crate.X] != Crate))
			Error("the depot needs two convoy forks with a crate at C3 and a forge");
		if (Board(depot.Boss) is not { Boss: true } pair || Board(depot.SoloBoss) is not { Boss: true } solo
			|| !ValidPair(pair, solo) || pair.LootKind != escorted.LootKind || pair.Id == escorted.Id)
			Error("supply a different depot boss with and without the same escort, scale and reward");
	}
}
