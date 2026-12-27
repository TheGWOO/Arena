using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Arena.Game.Lab;
using Arena.Synergy;

namespace Arena.Core.Tests;

public class SynergyTests
{
	static readonly IContentSource Source = DirectorySource.FindRepositoryContent();

	static Run FromMenu(string name)
	{
		var source = DirectorySource.FindRepositoryContent();
		var pin = Situation.Read(Path.Combine(source.Directory, "..", "..", "tools", "situations", $"V6 - {name}.json"));
		var start = pin.Trail.Start;
		var sample = GameContent.ReadTrials(source, []).Single(s => s.Id == start.Sample);
		var point = pin.Replay(source, name);
		Assert.Equal(sample.Catalogue, start.Catalogue);
		Assert.Equal(sample.StartAt, start.RoomIndex);
		Assert.Equal(sample.Extras(point.Run.Hero), start.Kit);
		if (start.Catalogue != "draft") Assert.Equal(sample.SeedFor(point.Run.Hero), start.Seed);
		Assert.False(start.DepotKnown);
		Assert.Empty(start.Prefix);
		Assert.DoesNotContain(pin.Trail.Moves, m => m.Command.Verb is Verb.Win or Verb.Edit);
		return point.Run;
	}

	[Fact]
	public void Equal_kills_and_damage_can_leave_different_routes_open()
	{
		var f = FromMenu("Guet").Fight;
		var direct = Tactics.Measure(f, ["petard C5", "move B5", "entaille B4"]);
		var detour = Tactics.Measure(f, ["move C7", "petard C4", "move C4", "entaille B4"]);
		Assert.Equal(("Won", direct.Removed, direct.Hp, direct.Kills, direct.Damage),
			(detour.Status, detour.Removed, detour.Hp, detour.Kills, detour.Damage));
		Assert.DoesNotContain("Caisse brisée en C3", direct.Events);
		Assert.Contains("Caisse brisée en C3", detour.Events);
		Assert.True(f.IsCrate(new Cell(2, 2)));

		var earned = FromMenu("Filet");
		Assert.False(earned.DepotKnown);
		var line = Tactics.Measure(earned.Fight, ["move E7", "petard E5", "eclat E3", "move F6", "entaille F5"]);
		Assert.Equal("Won", line.Status);
		var view = new CombatInspection(earned.Fight);
		foreach (var command in line.Commands)
		{
			var before = new CombatInspection.Before(earned.Fight);
			var events = command.Apply(earned);
			if (events.OfType<CellChanged>().Any()) view.Remember(before, events, false);
		}
		Assert.Contains(view.Read(CombatInspection.Page.Cast, false), r => r.Label == "Caisse brisée" && r.Value == "C3");
		earned.FinishFight();
		Assert.True(earned.DepotKnown);
	}

	[Fact]
	public void Buying_more_displacement_changes_the_safe_opening()
	{
		foreach (var buy in new[] { false, true })
		{
			var run = FromMenu("Avant de prendre Élan");
			Assert.Equal("elan", run.Cards[0]?.Id);
			Assert.True(run.CanBuy(0));
			if (buy) run.Buy(0);
			run.Leave();
			var pull = Tactics.Measure(run.Fight, ["etau D4", "bourrade D6"]);
			var push = Tactics.Measure(run.Fight, ["bourrade D6", "javelot D3", "move E7", "etau E3"]);
			Assert.Equal("Won", pull.Status);
			Assert.Equal(buy ? 52 : 60, pull.Hp);
			Assert.Equal(buy ? "Won" : "Playing", push.Status);
			Assert.Equal(60, push.Hp);
		}
	}

	[Fact]
	public void Existing_charges_and_turn_history_survive_the_candidate_examples()
	{
		foreach (var name in new[] { "Quatre reliques", "Cinquième relique" })
		{
			var r = FromMenu(name);
			Assert.True(r.StacksOf(r.Relics.Single(x => x.Id == "veteran")) > 0);
			var line = Tactics.Measure(r.Fight, ["harpon D2", "hallali D4"]);
			Assert.Equal(r.Relics.Count == 5 ? "Won" : "Playing", line.Status);
		}
		var setup = FromMenu("Étau et Runes").Fight;
		var refund = Tactics.Measure(FromMenu("Trophée").Fight,
			["move D5", "harpon B5", "move E4", "hallali C5", "bourrade D4", "javelot F5"]);
		Assert.True(refund is { Status: "Won", Turns: 1 });
		var step = FromMenu("Un pas avant la fin").Fight;
		Assert.Equal(setup.Tableau.Id, step.Tableau.Id);
		Assert.Equal(1, step.MovementPoints);
		Assert.Equal("Playing", Tactics.Measure(step, ["end"]).Status);
		Assert.Equal("Won", Tactics.Measure(step, ["move D5", "end"]).Status);
	}

	[Fact]
	public void Links_follow_the_mechanic_even_when_the_same_id_changes_meaning()
	{
		var classic = Map.Of("reference", Study.Load(Source, "reference"));
		var content = Study.Load(Source, "draft");
		var draft = Map.Of("draft", content);
		var boost = new Link("piste", "fauve", "Mult sur la proie", "amplification", 1);
		Assert.Contains(boost, classic.Links);
		Assert.DoesNotContain(boost, draft.Links);
		Assert.Contains(draft.Links, l => l is { From: "fauve", To: "detonateur" });
		Assert.Contains(draft.Links, l => l is { From: "elan", To: "etau", Sign: -1 });
		Assert.Contains(classic.Links, l => l is { From: "vampire", To: "saignee", Kind: "ressource" });
		Assert.Contains(classic.Paths("harpon", "fauve"), p => p is [{ To: "piste" }, _]);
		var partners = classic.Expand(new("scan", "harpon", "*", Kit: ["meute"])).Select(x => x.B).ToArray();
		Assert.Equal(partners.Distinct().Order(StringComparer.Ordinal), partners);
		Assert.Contains("piste", partners);
		Assert.Contains("elan", partners);
		Assert.DoesNotContain("meute", partners);

		var renamed = new GameContent
		{
			Spells = content.Spells.Values.Reverse().Select(x => x with { Id = "x_" + x.Id, Name = "?", Zones = [] }).ToDictionary(x => x.Id),
			Relics = content.Relics.Values.Reverse().Select(x => x with { Id = "x_" + x.Id, Name = "?", Zones = [] }).ToDictionary(x => x.Id),
			Heroes = content.Heroes, Rules = content.Rules, Enemies = content.Enemies, Tableaux = content.Tableaux
		};
		Assert.Equal(draft.Links.Select(l => l with { From = "x_" + l.From, To = "x_" + l.To }), Mechanisms.Build(renamed));
	}

	[Fact]
	public void The_same_raw_damage_can_finish_the_room_or_disappear_into_overkill()
	{
		var pins = new Dictionary<string, Situation>();
		var hunt = new Probe("ricochet", "piste", "meute", Setup: ["harpon D2"], Actions: ["javelot @1"]);
		var report = Study.RunPanel(Source, new([hunt, hunt with { B = "fauve" }], 1, 1), pins.Add);
		var (pass, boost) = (report.Cases[0], report.Cases[1]);
		Assert.Equal(8, pins.Count);
		Assert.Equal(new long[] { 48, 84, 48, 132 }, pass.Arms.Select(x => x.Fixed!.Damage));
		Assert.Equal(new long[] { 48, 84, 60, 132 }, boost.Arms.Select(x => x.Fixed!.Damage));
		Assert.Equal(75, pass.Arms[3].Fixed!.Removed);
		Assert.Equal(53, boost.Arms[3].Fixed!.Removed);
		Assert.True(pass.Fixed is { Delta: { Damage: 48, Removed: 22, Wins: 1 }, Efficiency.Score: 3 });
		Assert.True(boost.Fixed is { Delta: { Damage: 36, Removed: -5 }, Power.Score: 2, Efficiency.Score: 0 });
		Assert.Null(boost.Fixed!.Tactics.Score); // One PA, no affordable shot.
		foreach (var arm in report.Cases.SelectMany(c => c.Arms))
		{
			var run = pins[arm.Start].Replay(Source, arm.Label).Run;
			Assert.Equal(new Cell(3, 3), run.Fight.UnitById(1)!.Cell);
			Assert.Equal(arm.Free.Damage, Tactics.Measure(run.Fight, arm.Free.Actions).Damage);
			Assert.Equal(arm.Fixed!.Damage, Tactics.Measure(run.Fight, hunt.Actions!).Damage);
			Assert.NotNull(Tactics.Measure(run.Fight, ["javelot @999"]).Blocked);
		}
	}

	[Fact]
	public void The_extra_cell_opens_melee_and_closes_the_shot_on_the_same_enemy()
	{
		var pull = new Probe("distance", "harpon", "elan", Setup: ["move D6"], Actions: ["harpon D2"]);
		var report = Study.RunPanel(Source, new([
			pull, pull with { Actions = ["harpon D2", "javelot @1"] },
			pull with { Actions = ["harpon D2", "entaille @1"] }
		], 1, 1), (_, _) => { });
		var trials = report.Cases;
		Assert.True(trials[0].Fixed!.Tactics.Mixed);
		Assert.Null(trials[0].Fixed!.Tactics.Score);
		Assert.Equal(-2, trials[1].Fixed!.Access.Score);
		Assert.False(trials[1].Arms[0].Fixed!.HasSpells);
		Assert.True(trials[1].Arms[3].Fixed!.HasSpells);
		Assert.Equal(2, trials[2].Fixed!.Access.Score);
		Assert.Null(trials[1].Fixed!.Delta);
		Assert.Null(trials[1].Fixed!.Power.Score);
		var direct = trials[0].Arms[1].Fixed!.Damage;
		Assert.Equal(4, direct);
		Assert.Equal(48, trials[1].Arms[1].Fixed!.Damage - direct);
		Assert.Equal(16, trials[2].Arms[3].Fixed!.Damage - trials[0].Arms[3].Fixed!.Damage);
		var summary = Assert.Single(report.Summary);
		Assert.Equal(new Counts(1, 1, 1, 0, 0), summary.Fixed!.Access);
		var totals = summary.Free.Power;
		Assert.Equal(1, totals.Positive + totals.Negative + totals.Neutral + totals.Mixed + totals.Unknown);
	}

	[Theory]
	[InlineData("entaille", "longue_vue", "petard")]
	[InlineData("petard", "eclat", "runes")]
	[InlineData("meute", "fauve", "flair")]
	public void Swapping_the_control_labels_preserves_slots_and_plans(string a, string b, string common)
	{
		// Entaille already has its slot. Its tied winning plans differ in overkill.
		// A pair of new spells or relics must also keep its slot order.
		var probe = new Probe("départage", a, b, Kit: [common]);
		var pins = new Dictionary<string, Situation>();
		var cases = Study.RunPanel(Source, new([probe, probe with { A = probe.B, B = probe.A }], 2, 2), pins.Add).Cases;
		foreach (var (i, j) in new[] { (0, 0), (1, 2), (2, 1), (3, 3) })
		{
			var left = cases[0].Arms[i];
			var right = cases[1].Arms[j];
			Assert.Equal(pins[left.Start].Trail.Opening, pins[right.Start].Trail.Opening);
			Assert.Equal(left.Free.Actions, right.Free.Actions);
		}
		Assert.Equal(cases[0].Free.Delta, cases[1].Free.Delta);
		Assert.Equal(cases[0].Free.Power.Score, cases[1].Free.Power.Score);
	}

	[Fact]
	public void A_third_piece_creates_another_start_and_does_not_replace_a_control()
	{
		var probe = new Probe("marque", "piste", "meute", With: "fauve", Catalogue: "draft",
			Setup: ["harpon D2"], Actions: ["javelot @1", "end"]);
		var cases = Study.RunPanel(Source, new([probe], 1, 1), (_, _) => { }).Cases;
		Assert.Empty(cases[0].Kit);
		Assert.Equal("fauve", Assert.Single(cases[1].Kit));
		Assert.NotEqual(cases[0].Position, cases[1].Position);
		Assert.Equal(cases[0].Id, cases[1].Counterpart);
		Assert.Equal(cases[1].Id, cases[0].Counterpart);
		Assert.Null(cases[0].Fixed!.Access.Score); // A victory before 'end' cannot establish access.
		Assert.Equal(4, cases[1].Arms.Length);
	}

	[Fact]
	public void An_unplayed_spell_does_not_prove_neutrality()
	{
		var skip = new Probe("essai", "rempart", "eclat", Hero: "bretteur", Actions: ["end"]);
		var trial = Assert.Single(Study.RunPanel(Source, new([skip], 1, 1), (_, _) => { }).Cases);
		Assert.Null(trial.Fixed!.Efficiency.Score);
		Assert.Null(trial.Fixed.Power.Score);
		Assert.Null(trial.Fixed.Access.Score);
		Assert.False(trial.Fixed.Efficiency.Mixed);
	}

	[Fact]
	public void Replaying_preserves_a_crossing_click_excludes_objects_and_counts_delayed_victories()
	{
		var game = Study.Load(Source, "reference");
		var mask = game.Heroes.Single(h => h.Id == "bretteur");
		var run = Run.Start(game, 1, 0, mask);
		var crossing = Tactics.Measure(run.Fight, ["move C6", "entaille C4"]);
		Assert.Equal(new Cell(2, 3), crossing.Commands[1].Target);
		foreach (var command in crossing.Commands) command.Apply(run);
		Assert.Equal(new Cell(2, 3), run.Fight.Hero);
		var hunt = Run.Start(game, 1, 0, game.Heroes.Single(h => h.Id == "rodeur"));
		Assert.True(hunt.Grant("bombe"));
		var blast = Tactics.Measure(hunt.Fight, ["bombe D5", "javelot @3"]);
		Assert.True(blast is { Damage: 40, Removed: 40, Kills: 0, Blocked: null });

		var duel = new TableauDef("tiny", [".......", ".......", ".......", "H.....B", ".......", ".......", "......."]);
		var delayed = Fight.Start(game, duel, new Loadout(mask with { MovementPoints = 0 },
			[game.Spells["glas"] with { Base = 10000 }], [], mask.Hp));
		var line = Tactics.Measure(delayed, Tactics.Plan(delayed, 1, 1));
		Assert.True(line is { Damage: 10000, Removed: 42, Kills: 1, Turns: 2, Status: "Won" });
		Assert.Equal(FightStatus.Playing, delayed.Status);
	}

	[Fact]
	public void Reject_ambiguous_studies_and_impossible_shared_setups()
	{
		var p = new Probe("study", "piste", "meute");
		void Reject(params Probe[] cases) =>
			Assert.Throws<InvalidDataException>(() => Study.RunPanel(Source, new(cases, 1, 1), (_, _) => { }));
		Reject(p, p with { Title = "same" });
		Reject(p with { Kit = ["piste"] });
		Reject(p with { With = "meute" });
		Reject(p with { Rooms = [0] });
		Reject(p with { Actions = ["javelot H2"] });
		Reject(p with { Setup = ["javelot @999"] });
		Reject(p with { Seeds = [1, 1] });
	}
}
