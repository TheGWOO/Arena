using System.Globalization;
using Arena.Core;
using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.Lab;

namespace Arena.Synergy;

internal static class Study
{
	internal static GameContent Load(IContentSource source, string catalogue)
	{
		var errors = new List<ContentError>();
		var content = GameContent.LoadTrial(source, catalogue, errors);
		if (errors.Count != 0)
			throw new InvalidDataException(string.Join(Environment.NewLine, errors));
		return content;
	}

	public static Report RunPanel(IContentSource source, Panel plan, Action<string, Situation> save)
	{
		if (plan.Turns is < 1 or > 30 || plan.Width is < 1 or > 64 ||
			plan.Cases.Length == 0 || plan.Cases.Any(p => p == null))
			throw new InvalidDataException("Expected cases, turns 1–30 and width 1–64.");

		var maps = new List<Map>();
		var results = new List<Trial>();
		var seen = new HashSet<string>();
		foreach (var set in plan.Cases.GroupBy(p => p.Catalogue))
		{
			var content = Load(source, set.Key);
			var map = Map.Of(set.Key, content);
			maps.Add(map);
			var version = RunTape.Version(content);
			foreach (var p in set.SelectMany(map.Expand))
			{
				var hero = content.Heroes.SingleOrDefault(h => h.Id == p.Hero)
					?? throw new InvalidDataException($"Unknown hero {p.Hero}.");
				foreach (var seed in p.Seeds!)
				foreach (var room in p.Rooms!)
				foreach (var third in p.With is null ? new[] { false } : new[] { false, true })
				{
					var kit = p.Kit!.Concat(third ? [p.With!] : Array.Empty<string>()).ToArray();
					var setup = p.Setup ?? [];
					var actions = p.Actions ?? [];
					var signature = RunTape.Digest(new { set.Key, p.Hero, seed, room, p.Door, p.A, p.B, kit, setup, actions });
					if (!seen.Add(signature))
						throw new InvalidDataException($"Duplicate case in {p.Title}.");
					var id = $"{results.Count + 1:D3}-{p.A}-{p.B}";
					var title = p.Title;
					if (p.With != null)
						title += (third ? " · avec " : " · sans ") + map.Items.Single(i => i.Id == p.With).Name;
					results.Add(Compare(source, content, version, plan, p, id, title, hero, seed, room, kit, setup, actions, save));
					if (third)
					{
						results[^2] = results[^2] with { Counterpart = id };
						results[^1] = results[^1] with { Counterpart = results[^2].Id };
					}
				}
			}
		}
		var trials = results.ToArray();
		return new(1, CoreInfo.Version, plan.Width, plan.Turns, [.. maps], trials, Summary.Group(trials));
	}

	// Remove tested starter spells in the corresponding controls. Preserve the order of every common slot.
	static Trial Compare(IContentSource source, GameContent content, string version, Panel plan, Probe p,
		string id, string title, HeroDef hero, ulong seed, int room, string[] kit, string[] setup, string[] actions,
		Action<string, Situation> save)
	{
		// Slot order affects the search. Only the two additions are independent of the supplied kit.
		var order = hero.Bar.Concat(kit).Concat(new[] { p.A, p.B }.Order(StringComparer.Ordinal)).Distinct().ToArray();
		var allowed = order.Where(content.Spells.ContainsKey).ToHashSet();
		if (room < 1 || room > content.Run.Steps.Count || p.Door > content.Run.Steps[room-1].Count ||
			hero.Bar.Intersect(kit).Any() || p.With != null && hero.Bar.Contains(p.With) ||
			allowed.Count > content.Rules.MaxSpells || order.Length - allowed.Count > content.Rules.MaxRelics ||
			setup.Concat(actions).Any(a => a != "end" && !a.StartsWith("move ", StringComparison.Ordinal) && !allowed.Contains(a.Split(' ')[0])))
			throw new InvalidDataException($"Invalid room, kit or action in {id}.");
		var starts = new Fight[4];
		var labels = new[] { "Ø", "A", "B", "AB" };
		var files = new string[4];
		var landings = new string[4];
		for (var mask = 0; mask < 4; mask++)
		{
			var equipment = order.Where(i => (i != p.A || (mask & 1) != 0) && (i != p.B || (mask & 2) != 0));
			var pin = Opening(source, content, version, hero, seed, room, p, equipment, setup);
			files[mask] = $"situations/{id}-{(mask == 0 ? "base" : labels[mask])}.json";
			save(files[mask], pin);
			landings[mask] = pin.Landing;
			// Measure the same position the player will resume, including spent uses, AP and undo history.
			starts[mask] = pin.Replay(source, id).Run.Fight;
		}

		var common = actions.Length == 0 ? null : starts.Select(f => Tactics.Measure(f, actions)).ToArray();
		var scripts = starts.Select(f => Tactics.Plan(f, plan.Turns, plan.Width)).ToArray();
		// Transfer *all* four plans. An illegal transfer never counts as a loss or a zero-damage fight.
		var transfers = scripts.Select(s => starts.Select(f => Tactics.Measure(f, s)).ToArray()).ToArray();
		var arms = new Arm[4];
		for (var i = 0; i < starts.Length; i++)
		{
			if (transfers[i][i].Blocked != null)
				throw new InvalidDataException($"Bot failed its own replay in {id}: {transfers[i][i].Blocked}");
			// A plan ending in victory elsewhere may leave an unfinished turn here.
			var winner = transfers.Select((row, origin) => new { Line = row[i], Origin = labels[origin] })
				.Where(x => x.Line.Blocked == null && (x.Line.Status != "Playing" ||
					x.Line.Actions.Count(a => a == "end") == plan.Turns))
				.OrderByDescending(x => Rank(x.Line))
				// Exchanging A and B must not select a different plan on the same board.
				.ThenBy(x => x.Line.Actions.Length)
				.ThenBy(x => string.Join(';', x.Line.Actions), StringComparer.Ordinal)
				.FirstOrDefault() ?? throw new InvalidDataException($"No complete plan for {id} {labels[i]}.");
			arms[i] = new(labels[i], files[i], common?[i], winner.Line, winner.Origin);
		}

		return new(id, title, p.Catalogue, hero.Name, seed.ToString(CultureInfo.InvariantCulture), room, p.Door,
			RunTape.Digest(landings), starts[0].Tableau.Id, p.A, p.B, kit, setup, actions, arms,
			common == null ? null : Effect.Assess(starts, common, [actions], [common], true),
			Effect.Assess(starts, arms.Select(a => a.Free).ToArray(), scripts, transfers, false));
	}

	// This ranks lines within one arm only. Raw damage beyond the kill never breaks ties.
	static (int, int, int, long, int) Rank(Line l) => (
		l.Status switch { "Won" => 2, "Playing" => 1, _ => 0 },
		l.Status == "Won" ? -l.Turns : l.Turns, l.Kills, l.Removed, l.Hp);

	static Situation Opening(IContentSource source, GameContent content, string version, HeroDef hero, ulong seed,
		int room, Probe p, IEnumerable<string> equipment, string[] setup)
	{
		var bosses = Unlocks.All(content);
		var run = Run.Start(content, seed, room - 1, hero, Unlocks.Archetypes(content, bosses), p.Door - 1);
		var kit = new RunCommand(Verb.Edit, Edit: new("kit", string.Join(',', equipment)));
		kit.Apply(run);
		var start = new RunStart(p.Catalogue, null, hero.Id, seed, room - 1, p.Door - 1, [], bosses, run.DepotKnown, [kit]);
		var prelude = Tactics.Measure(run.Fight, setup);
		if (prelude.Blocked != null || prelude.Status != "Playing")
			throw new InvalidDataException($"Invalid shared setup for {p.Title}: {prelude.Blocked ?? prelude.Status}.");

		// Feed the existing pin writer, including every setup checkpoint, without recording a player session.
		Observation View(int step, string action) => new("bot", step, 0, action, room, run.Fight.Tableau.Id, run.Fight.Turn,
			"Fighting", run.Fight.Hp, run.Fight.ActionPoints, run.Gold, run.Bar.Select(s => s.Name).ToArray(),
			run.Relics.Select(r => r.Name).ToArray(), [], Version: version, Assisted: true, Mp: run.Fight.MovementPoints);
		var frames = new List<RunFrame> { new(View(0, "start"), RunTape.Check(run), Start: start, StartCheck: RunTape.Digest(start)) };
		foreach (var command in prelude.Commands)
		{
			command.Apply(run);
			frames.Add(new(View(frames.Count, command.Verb.ToString()), RunTape.Check(run), command));
		}
		return Situation.Pin(source, frames, setup.Length);
	}
}
