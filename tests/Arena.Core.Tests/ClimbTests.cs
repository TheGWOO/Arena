using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>The climb (docs/design/climb.md): stages that grow the enemies, hearts, the final boss, the endless climb.</summary>
public class ClimbTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	/// <summary>
	/// Two stages on weak copies of the first fight: an easy fight, then a hard door (rare) beside a normal one, then a
	/// boss. Stage 2 has ×3 HP and ×2 damage; the endless climb ×4 and ×1.5 a stage.
	/// </summary>
	static readonly GameContent Climb = MakeClimb();

	static GameContent MakeClimb()
	{
		var first = Shipped.Tableau("s1a");
		TableauDef[] tableaux =
		[
			first with { Id = "easy", HpPercent = 10 },
			first with { Id = "hard", HpPercent = 10, Reward = Reward.Rare },
			first with { Id = "lord", HpPercent = 10, Boss = true, Reward = Reward.None },
		];
		IReadOnlyList<IReadOnlyList<string>> steps = [["easy"], ["hard", "easy"], ["lord"]];
		return new GameContent
		{
			Rules = Shipped.Rules, Spells = Shipped.Spells, Enemies = Shipped.Enemies, Heroes = Shipped.Heroes,
			Relics = Shipped.Relics, Shop = Shipped.Shop, Archetypes = Shipped.Archetypes, Tableaux = tableaux,
			Run = new RunDef([new StageDef(100, 100, steps), new StageDef(300, 200, steps)], 400, 150, 30),
		};
	}

	static Run Won(Run run)
	{
		FightBot.Play(run.Fight);
		Assert.Equal(FightStatus.Won, run.Fight.Status);
		run.FinishFight();
		return run;
	}

	[Fact]
	public void A_stage_grows_its_enemies_and_marks_them()
	{
		var run = Run.Start(Climb, 1, startAt: 3);

		Assert.Equal((1, 0, 3), (run.Stage, run.Step, run.StepCount));
		Assert.All(run.Fight.Enemies, u =>
		{
			Assert.Equal(Math.Max(1, u.Def.Hp * 10 / 100 * 300 / 100), u.Hp);
			Assert.Equal(u.Def.Damage * 2, u.Damage);
			Assert.Equal(1, u.Stage);
		});
	}

	[Fact]
	public void A_beaten_boss_gives_a_heart_heals_in_full_and_pays_more()
	{
		var run = Won(Run.Start(Climb, 1, startAt: 2));

		Assert.Equal(1, run.Hearts);
		Assert.Equal(Shipped.Heroes[0].Hp + 30, run.MaxHp);
		Assert.Equal(run.MaxHp, run.Hp);
		Assert.True(run.LastClean);
		Assert.Equal(Shipped.Shop.GoldBoss + Shipped.Shop.GoldClean, run.LastGold);
		Assert.Equal(Reward.Rare, run.RewardKind);
	}

	[Fact]
	public void A_hard_door_offers_one_rare_relic_and_the_rest_below()
	{
		var run = Won(Run.Start(Climb, 1, startAt: 1));

		Assert.Equal(RunStatus.Reward, run.Status);
		Assert.Equal(Shipped.Shop.LootSize, run.Offers.Count);
		Assert.All(run.Offers, o => Assert.True(o.IsRelic));
		Assert.Single(run.Offers, o => o.Rarity == Rarity.Rare);
		Assert.Equal(run.Offers.Count - 1, run.Offers.Count(o => o.Rarity <= Rarity.Uncommon));
	}

	[Fact]
	public void Starting_at_a_later_stage_gives_the_hearts_of_the_bosses_before()
	{
		var run = Run.Start(Climb, 1, startAt: 3);

		Assert.Equal(1, run.Hearts);
		Assert.Equal(run.MaxHp, run.Hp);
		Assert.False(run.Victory);
	}

	[Fact]
	public void The_last_stage_s_boss_wins_the_run_then_the_endless_climb_replays_the_stages_grown()
	{
		var run = Won(Run.Start(Climb, 1, startAt: 5));

		Assert.Equal(RunStatus.Won, run.Status);
		Assert.True(run.Victory);

		Assert.Empty(run.Offers);
		run.Continue();
		Assert.Equal(RunStatus.Reward, run.Status);
		Assert.Equal(Reward.Rare, run.RewardKind);
		Assert.NotEmpty(run.Offers);
		run.Skip();
		run.Leave();

		Assert.Equal((2, 0, true), (run.Stage, run.Step, run.Endless));
		Assert.Equal("easy", run.Fight.Tableau.Id);
		Assert.Equal(new Scale(1200, 300, 2), run.Fight.Scale);
	}

	[Fact]
	public void Each_endless_stage_grows_on_the_last()
	{
		var run = Run.Start(Climb, 1, startAt: Run.StageStart(Climb, 3));

		Assert.Equal(new Scale(4800, 450, 3), run.Scale);
		Assert.True(run.Victory);
	}

	[Fact]
	public void An_endless_stage_s_boss_is_the_final_boss_grown_whatever_its_tableaux_notch()
	{
		var first = Shipped.Tableau("s1a");
		TableauDef[] tableaux =
		[
			first with { Id = "big", HpPercent = 30 },
			first with { Id = "big_lord", HpPercent = 30, Boss = true, Reward = Reward.None },
			first with { Id = "small", HpPercent = 10 },
			first with { Id = "small_lord", HpPercent = 10, Boss = true, Reward = Reward.None },
		];
		var content = new GameContent
		{
			Rules = Climb.Rules, Spells = Climb.Spells, Enemies = Climb.Enemies, Heroes = Climb.Heroes,
			Relics = Climb.Relics, Shop = Climb.Shop, Archetypes = Climb.Archetypes, Tableaux = tableaux,
			Run = new RunDef(
				[new StageDef(100, 100, [["big"], ["big_lord"]]), new StageDef(300, 200, [["small"], ["small_lord"]])],
				400, 150, 30),
		};

		var run = Run.Start(content, 1, startAt: Run.StageStart(content, 2));

		Assert.Equal("big", run.Fight.Tableau.Id);
		Assert.InRange(run.StageBossHp, run.FinalBossHp * 4 - 4, run.FinalBossHp * 4 + 4);
		Assert.Equal(300, run.Scale.DamagePercent);
	}

	[Fact]
	public void An_endless_boss_gives_no_heart()
	{
		var run = Run.Start(Climb, 1, startAt: Run.StageStart(Climb, 2) + 2);
		var hearts = run.Hearts;
		Assert.True(run.Fight.Tableau.Boss);

		FightBot.Play(run.Fight);
		Assert.Equal(FightStatus.Won, run.Fight.Status);
		run.FinishFight();

		Assert.Equal(2, hearts);
		Assert.Equal(hearts, run.Hearts);
	}

	[Fact]
	public void The_final_boss_s_HP_is_known_from_the_first_fight()
	{
		var run = Run.Start(Climb, 1);
		var boss = Fight.Start(Climb, Climb.Tableau("lord"), scale: new Scale(300, 200, 1));

		Assert.Equal(boss.StartEnemyHp, run.FinalBossHp);
		Assert.Equal(Fight.Start(Climb, Climb.Tableau("lord")).StartEnemyHp, run.StageBossHp);
	}

	[Fact]
	public void A_run_starts_with_the_hero_chosen_its_bar_and_its_body()
	{
		var hero = Shipped.Heroes[^1];

		var run = Run.Start(Shipped, 1, hero: hero);

		Assert.Equal(hero, run.Hero);
		Assert.Equal(hero.Bar, run.Bar.Select(s => s.Id));
		Assert.Equal((hero.Hp, hero.Hp), (run.MaxHp, run.Fight.Hp));
		Assert.Equal(hero.MovementPoints, run.Loadout.MovementPoints);
	}

	[Fact]
	public void A_growing_relic_keeps_its_growth_from_fight_to_fight_and_loses_it_when_given_up()
	{
		var effect = Shipped.Relics.Values.SelectMany(r => r.Effects).First(e => e.Kind == EffectKind.Mult)
			with { Amount = 0, Grow = new Growth(GrowOn.Fight, TriggerEvent.Killed, 1) };
		var veteran = new RelicDef("veteran", "Vétéran", "t", [], [effect]);
		var content = new GameContent
		{
			Rules = Climb.Rules, Spells = Climb.Spells, Enemies = Climb.Enemies, Heroes = Climb.Heroes,
			Relics = new Dictionary<string, RelicDef>(Climb.Relics) { [veteran.Id] = veteran }, Shop = Climb.Shop,
			Archetypes = Climb.Archetypes, Tableaux = Climb.Tableaux, Run = Climb.Run,
		};
		var run = Run.Start(content, 1);
		run.Grant(veteran.Id);
		Won(run);
		Assert.Equal(1, run.StacksOf(veteran));
		if (run.Status == RunStatus.Reward)
			run.Skip();
		run.Leave();
		run.ChooseDoor(0);
		Assert.Equal(1, run.Fight.Loadout.StacksOf(veteran));
		Won(run);
		Assert.Equal(2, run.StacksOf(veteran));

		foreach (var other in content.Relics.Values.Where(r => !r.Rare).Take(content.Rules.MaxRelics - 1))
			run.Grant(other.Id);
		Assert.True(run.NeedsReplace(run.Offers[0]));
		run.Choose(0, replace: run.Relics.ToList().IndexOf(veteran));
		Assert.Equal(0, run.StacksOf(veteran));
	}

	[Fact]
	public void Dying_in_the_endless_climb_ends_a_run_still_won()
	{
		var run = Run.Start(Climb, 1, startAt: Run.StageStart(Climb, 4));
		while (run.Fight.Status == FightStatus.Playing && run.Fight.Turn < 100)
			run.Fight.EndTurn();

		run.FinishFight();

		Assert.Equal(RunStatus.Lost, run.Status);
		Assert.True(run.Victory);
	}
}
