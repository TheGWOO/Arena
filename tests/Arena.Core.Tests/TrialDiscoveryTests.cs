using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Arena.Game.View;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class TrialDiscoveryTests
{
	static readonly DirectorySource Source = DirectorySource.FindRepositoryContent();
	static readonly GameContent Convoy = GameContent.Load(new TrialSource(Source, "convoy"));
	static readonly Cell C3 = new(2, 2), D3 = new(3, 2), D4 = new(3, 3), D5 = new(3, 4), D6 = new(3, 5);

	// A single room with a guaranteed finisher. W has 10 HP, P carries powder, K is a barrel.
	static Run Room(string[] rows, int hp = 60)
	{
		var test = TestFights.Content();
		var spells = new[]
		{
			Feint with { Status = SpellStatus.Prey, RangeMax = 6, Uses = 2 },
			Strike with { RangeMax = 6, Base = 50 },
			Shove with { RangeMax = 3, Amount = 1, Uses = 2 },
			Swap,
		};
		var pack = Relic(Rule(EffectKind.PreyPasses, 1));
		return Run.Start(new GameContent
		{
			Rules = test.Rules, Enemies = test.Enemies, Spells = spells.ToDictionary(s => s.Id),
			Heroes = [new HeroDef("hero", "Hero", hp, 6, 3, spells.Select(s => s.Id).ToArray())],
			Relics = new Dictionary<string, RelicDef> { [pack.Id] = pack },
			Tableaux = [new TableauDef("room", rows)],
			Run = new RunDef([new StageDef(100, 100, [["room"]])]),
		}, 1);
	}

	[Theory]
	[InlineData(false, false)]
	[InlineData(false, true)]
	[InlineData(true, false)]
	public void Marks_count_at_death_on_one_hero_turn(bool nextTurn, bool replace)
	{
		var run = Room([".......", ".......", ".......", ".......", "..W.W..", ".......", "...H..."]);
		var fight = run.Fight;
		var left = new Cell(2, 4);
		var right = new Cell(4, 4);
		fight.Cast(0, left);
		if (replace)
			fight.Cast(0, right);
		fight.Cast(1, left);
		if (nextTurn)
			fight.EndTurn();
		if (!replace)
			fight.Cast(0, right);
		fight.Move(D6);
		fight.Undo();
		fight.Preview(1, right);
		Assert.False(fight.DoubleChasse);
		fight.Cast(1, right);
		Assert.False(run.DoubleChasse);
		run.FinishFight();
		Assert.Equal(!nextTurn && !replace, run.DoubleChasse);
		Assert.Equal(nextTurn, run.DoubleChasseHint);
	}

	[Theory]
	[InlineData(60)]
	[InlineData(8)]
	public void A_swapped_carrier_passes_the_mark_before_its_blast_and_only_a_win_counts(int hp)
	{
		var run = Room([".......", ".......", "...P...", ".......", ".......", "...HW..", "......."], hp);
		Assert.True(run.Grant("r"));
		void Play()
		{
			var fight = run.Fight;
			fight.Cast(3, D3);
			fight.Move(D5);
			fight.Cast(0, D6);
			fight.Preview(1, D6);
			Assert.False(fight.Detournement || fight.DoubleChasse);
			var hits = fight.Cast(1, D6).Hits();
			Assert.Equal(HitKind.Explosion, hits.Last().Kind);
			Assert.False(hits.Last().Prey); // No spell bonus on a blast, but the victim is marked.
			Assert.True(fight.Detournement && fight.DoubleChasse);
		}
		Play();
		run.RetryFight();
		Assert.False(run.Fight.Detournement || run.Fight.DoubleChasse);
		Play();
		run.FinishFight();
		Assert.Equal(hp > 8, run.Victory);
		Assert.Equal(run.Victory, run.DoubleChasse);
		Assert.Equal(run.Victory, run.Detournement);
	}

	[Fact]
	public void A_collision_can_mark_and_kill_the_first_prey_before_the_second_hit()
	{
		var fight = Make([".......", ".......", ".......", ".......", "...W...", "...P...", "...H..."],
			Relic(Rule(EffectKind.ImpactMark, 1), Rule(EffectKind.PreyPasses, 1), Rule(EffectKind.CollisionFigure, 8)));
		var events = fight.Cast(ShoveSlot, D6);
		Assert.Equal(2, events.OfType<UnitDefeated>().Count());
		Assert.True(fight.DoubleChasse);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void The_original_reach_is_kept_through_two_pushes_but_not_across_turns(bool wait)
	{
		var fight = Room([".......", ".......", ".......", "..W....", ".......", "...P...", "...H..."]).Fight;
		fight.Cast(2, D6);
		if (wait)
			fight.EndTurn();
		var copy = fight.Clone();
		copy.Cast(2, D5);
		copy.Cast(1, D4);
		Assert.Equal(FightStatus.Won, copy.Status);
		Assert.Equal(!wait, copy.Detournement);
		Assert.False(fight.Detournement);
	}

	[Theory]
	[InlineData(".......", "..W....", ".......", true)]  // Beyond D6.
	[InlineData(".......", ".......", "..W....", false)] // Still next to D6.
	[InlineData(".W.....", "..K....", ".......", false)] // Only the second barrel reaches B2.
	[InlineData(".......", "..M....", ".......", false)] // Damage without a kill.
	public void Only_the_displaced_barrels_own_lethal_hit_counts(string b, string c, string e, bool earned)
	{
		var fight = Make([".......", b, c, ".......", e, "...K...", "...H..."]);
		fight.Cast(ShoveSlot, D6);
		Assert.Equal(earned, fight.Detournement);
	}

	[Fact]
	public void A_fall_a_collision_kill_and_a_fused_bomb_do_not_count_as_a_barrel_blast()
	{
		foreach (var row in new[] { "..W_...", "...W..." })
		{
			var fight = Make([".......", ".......", ".......", row, ".......", "...K...", "...H..."]);
			fight.Cast(ShoveSlot, D6);
			Assert.False(fight.Detournement);
		}
		var bomb = Make([".......", ".......", "...O...", ".......", ".......", "...HW..", "......."]);
		bomb.Cast(SwapSlot, D3);
		bomb.EndTurn();
		Assert.Equal(FightStatus.Won, bomb.Status);
		Assert.False(bomb.Detournement);
	}

	// Use the real forks, crate and explosion. Extra AP and MP let Estoc finish the room
	// independently of the shop. Only skip the two rooms between the forks.
	static readonly HeroDef Tester = new("test", "Test", 60, 100, 100, ["petard", "estoc"]);

	static void BreakCrate(Run run)
	{
		var f = run.Fight;
		Assert.True(run.IsDepotCrate(C3));
		Assert.True(f.IsCrate(C3));
		var column = run.Stage == 0 ? 2 : 1;
		f.Move(new Cell(column, 6));
		f.Cast(0, new Cell(column, 3));
		Assert.False(f.IsCrate(C3));
	}

	static void FinishWithEstoc(Run run)
	{
		var f = run.Fight;
		while (f.Enemies.FirstOrDefault() is { } enemy)
		{
			if (!enemy.Cell.IsAdjacent(f.Hero))
				f.Move(f.ReachableCells().Keys.First(enemy.Cell.IsAdjacent));
			while (enemy.Hp > 0)
				f.Cast(1, enemy.Cell);
		}
		run.FinishFight();
	}

	[Theory]
	[InlineData(0, 0, 1)]
	[InlineData(0, 0, 2)]
	[InlineData(0, 1, 3)]
	[InlineData(1, 0, 3)]
	public void Only_both_won_forks_together_reveal_the_exit_even_if_the_boss_later_wins(int first, int second, int mask)
	{
		var run = Run.Start(Convoy, 1, startAt: 1, hero: Tester, door: first);
		Assert.True(run.HasDepot);
		BreakCrate(run);
		run.RetryFight();
		Assert.Equal(0, run.CrateMask);
		if ((mask & 1) != 0)
			BreakCrate(run);
		FinishWithEstoc(run);
		Assert.Equal(mask & 1, run.CrateMask);
		run.Skip();
		Assert.False(run.CanChooseDepot);
		run.Leave();
		for (var i = 0; i < 2; i++)
		{
			run.Win();
			run.Skip();
			run.Leave();
		}
		Assert.Null(run.DepotAhead());
		run.ChooseDoor(second);
		if ((mask & 2) != 0)
			BreakCrate(run);
		Assert.False(run.DepotKnown);
		FinishWithEstoc(run);
		Assert.Equal(mask, run.CrateMask);
		Assert.Equal(mask == 3, run.DepotKnown);
		run.Skip();
		Assert.Equal(mask == 3, run.CanChooseDepot);
		Assert.False(run.DepotSelected);
		run.ToggleDepot();
		Assert.Equal(mask == 3, run.DepotSelected);
		run.Leave();
		Assert.False(run.IsDepotCrate(C3));
		while (run.Fight.Status == FightStatus.Playing)
			run.Fight.EndTurn();
		run.FinishFight();
		Assert.Equal(RunStatus.Lost, run.Status);
		Assert.Equal(mask == 3, run.DepotKnown);
	}

	[Theory]
	[InlineData(0, "colonne", "depot", 321, 404)]
	[InlineData(1, "mur", "depot_seul", 275, 345)]
	public void A_known_depot_keeps_the_escort_and_pact_through_toggles_and_retry(int door, string normal,
		string alternate, long expected, long pact)
	{
		Assert.Empty(Convoy.Problems);
		var content = TestRuns.WithShop(Convoy, Convoy.Shop with
		{
			Pacts = [new PactDef("test", "Test", 1, 0, 25, 1, Reward.None)],
		});
		var run = Run.Start(content, 1, startAt: 3, hero: Tester);
		run.DepotKnown = true;
		Assert.Equal((321L, 275L), run.DepotAhead());
		run.Win();
		run.Skip();
		run.ToggleDepot();
		Assert.False(run.DepotSelected);
		run.Leave();
		Assert.Equal((321L, 275L), run.DepotAhead());
		run.ChooseDoor(door);
		Assert.Null(run.DepotAhead());
		run.Win();
		Assert.False(run.CanChooseDepot);
		run.Skip();
		Assert.True(run.CanChooseDepot);
		Assert.Equal(0, run.CrateMask);
		Assert.Equal(normal, run.StageBoss!.Id);
		run.ToggleDepot();
		Assert.Equal(expected, run.ForecastStage().BossHp);
		run.TakePact();
		run.ToggleDepot();
		Assert.Equal(normal, Assert.Single(run.NextDoors).Id);
		Assert.Equal(run.DoorHp(run.StageBoss!), run.ForecastStage().BossHp);
		run.ToggleDepot();
		Assert.Equal(alternate, Assert.Single(run.NextDoors).Id);
		Assert.Equal(expected, run.FinalBossHp);
		var forecast = StageRoute.Read(content, run);
		Assert.Equal("Fourgon", forecast.Boss);
		Assert.Equal(door == 0 ? "et le Poudrier" : "seul", forecast.Company);
		Assert.True(forecast.PactIncluded);
		Assert.Equal(pact, forecast.BossHp);
		Assert.Equal(pact, Assert.Single(forecast.DoorHp));
		run.Leave();
		run.ToggleDepot();
		run.RetryFight();
		Assert.Equal(alternate, run.Fight.Tableau.Id);
		Assert.Equal(pact, run.Fight.StartEnemyHp);
		Assert.Equal(pact, run.ForecastStage().BossHp);
		Assert.Equal(door == 0, run.Fight.At(1, 1)?.Def.Id == "poudrier");
		Assert.Equal("fourgon", run.Fight.At(3, 3).Def.Id);
		Assert.Equal(25, run.Fight.Danger(run.Fight.Hero));
		FinishWithEstoc(run);
		Assert.True(run.Victory);
		Assert.Equal(content.Shop.GoldBoss, run.LastPayout.Win);
	}

	[Fact]
	public void An_unwon_crate_and_the_single_stage_control_do_not_supply_a_half()
	{
		var run = Run.Start(Convoy, 1, startAt: 1, hero: Tester);
		BreakCrate(run);
		run.Win();
		Assert.Equal(0, run.CrateMask);
		var control = Run.Start(GameContent.Load(new TrialSource(Source, "route")), 1, startAt: 1);
		control.DepotKnown = true;
		Assert.False(control.HasDepot);
		Assert.False(control.IsDepotCrate(C3));
		control.Win();
		control.Skip();
		control.ToggleDepot();
		Assert.False(control.DepotSelected);
	}

	[Fact]
	public void The_depot_must_remove_exactly_one_poudrier_after_interception()
	{
		var content = GameContent.Load(new TrialSource(new WrongBoss(), "convoy"));
		Assert.Contains(content.Problems, p => p.Field == "interception");
	}

	sealed class WrongBoss : IContentSource
	{
		public string? Read(string name) => name == "convoy.run.json"
			? Source.Read(name)!.Replace("depot_seul", "mur") : Source.Read(name);
	}
}
