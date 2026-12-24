using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

public class TrialTacticsTests(ITestOutputHelper output)
{
	static readonly DirectorySource Source = DirectorySource.FindRepositoryContent();
	static readonly GameContent Trial = GameContent.Load(new TrialSource(Source, "tactics"));
	static readonly GameContent Reference = GameContent.Load(Source);
	static readonly Cell D1 = new(3, 0), D2 = new(3, 1), D3 = new(3, 2), D4 = new(3, 3);
	static readonly Cell C5 = new(2, 4), E6 = new(4, 5), D7 = new(3, 6);

	static Fight Starter(GameContent content, string heroId, string room = "s1a", params string[] extra)
	{
		var hero = content.Heroes.Single(h => h.Id == heroId);
		var bar = hero.Bar.Concat(extra).Select(id => content.Spells[id]).ToList();
		var stage = content.Run.Stages[0];
		return Fight.Start(content, content.Tableau(room), new Loadout(hero, bar, [], hero.Hp),
			new Scale(stage.HpPercent, stage.DamagePercent));
	}

	[Theory]
	[InlineData("...@...", ".......")]
	[InlineData("...@@..", ".......")]
	[InlineData("...@...", ".@..@..")]
	public void Reject_a_missing_adjacent_or_extra_passage_end(string near, string far)
	{
		var source = new MemorySource(new Dictionary<string, string>
		{
			[GameContent.TableauxFile] = $$"""
				{ "tableaux": [{ "id":"bad", "layout":["{{far}}","...L...",".......",".......",".XB....","{{near}}","...H..."] }] }
				""",
		});
		Assert.Contains(GameContent.Load(source).Problems, p => p.Record == "bad" && p.Reason.Contains("passage"));
	}

	[Fact]
	public void The_extra_step_only_changes_the_hero_walk()
	{
		Assert.Empty(Trial.Problems);
		Assert.All(Reference.Tableaux, room => Assert.Null(room.Passage));
		var rooms = Trial.Tableaux.Where(r => r.Passage.HasValue).ToList();
		Assert.NotEmpty(rooms);
		foreach (var room in rooms)
		{
			Assert.Equal(Reference.Tableau(room.Id).Layout, room.Layout.Select(r => r.Replace('@', '.')));
			foreach (var hero in Trial.Heroes)
			{
				var trial = Starter(Trial, hero.Id, room.Id);
				var control = Starter(Reference, hero.Id, room.Id);
				Assert.Equal(control.DangerMap(), trial.DangerMap());
				for (int slot = 0; slot < hero.Bar.Count; slot++)
					Assert.Equal(control.CastTargets(slot), trial.CastTargets(slot));
				foreach (var (cell, cost) in trial.ReachableCells())
				{
					Assert.Equal(cost, trial.WalkPath(cell).Count);
					var clone = trial.Clone();
					clone.Move(cell);
					Assert.Equal(hero.MovementPoints - cost, clone.MovementPoints);
					clone.Undo();
					Assert.Equal((trial.Hero, trial.MovementPoints), (clone.Hero, clone.MovementPoints));
				}
			}
		}
	}

	[Fact]
	public void One_click_can_use_the_passage_walk_on_and_undo_both_directions()
	{
		Assert.Empty(Starter(Reference, "rodeur").WalkPath(D1));
		var f = Starter(Trial, "rodeur");
		var destination = new Cell(2, 0);
		var path = f.WalkPath(destination);
		Assert.Equal(4, path.Count);
		Assert.Equal(1, D7.Manhattan(path[0]));
		Assert.Equal(1, path[0].Manhattan(E6));
		Assert.Equal([E6, D1, destination], path.Skip(1));
		var order = FightIntent.TryCreate(f, null, D1);
		Assert.NotNull(order);
		var move = Assert.IsType<HeroMoved>(Assert.Single(f.Move(D1)));
		Assert.False(move.Leap);
		Assert.False(order.CanPlay(f));
		Assert.Equal((D1, 1, 6), (f.Hero, f.MovementPoints, f.ActionPoints));
		Assert.Equal([E6], f.WalkPath(E6));
		f.Move(E6);
		Assert.Empty(f.ReachableCells());
		f.Undo();
		f.Undo();
		Assert.Equal((D7, 4), (f.Hero, f.MovementPoints));
	}

	[Theory]
	[InlineData("rempart")]
	[InlineData("bombe")]
	public void A_placement_closes_the_passage_and_invalidates_the_old_walk(string spell)
	{
		var f = Starter(Trial, "bretteur", "s1a", spell);
		var order = FightIntent.TryCreate(f, null, D1);
		Assert.NotNull(order);
		f.Cast(3, E6);
		Assert.False(f.PassageOpen);
		Assert.False(order.CanPlay(f));
		Assert.Empty(f.WalkPath(D1));
		Assert.Throws<InvalidOperationException>(() => f.Move(D1));
	}

	[Fact]
	public void Le_Masque_can_cross_the_thrower_on_the_killing_blow()
	{
		var f = Starter(Trial, "bretteur");
		f.Move(D1);
		f.Cast(0, D2);
		Assert.Equal(D3, f.Preview(0, D3).HeroTo);
		f.Cast(0, D3);
		Assert.Null(f.UnitAt(D2));
		Assert.Equal(D3, f.Hero);
		Assert.False(f.CanUndo);
	}

	[Fact]
	public void Le_Masque_can_save_one_MP_to_escape_after_all_three_back_hits()
	{
		var f = Starter(Trial, "bretteur", "s1h");
		var entrance = new Cell(2, 6);
		var exit = new Cell(1, 3);
		var brute = new Cell(1, 4);
		f.Move(exit);
		for (int i = 0; i < 3; i++)
			f.Cast(0, brute);
		Assert.Null(f.UnitAt(brute));
		Assert.Equal((0, 1), (f.ActionPoints, f.MovementPoints));
		Assert.True(f.Danger(exit) > 0);
		f.Move(entrance);
		Assert.Equal(0, f.Danger(entrance));
		f.EndTurn();
		Assert.Equal(f.MaxHp, f.Hp);
	}

	[Fact]
	public void Silence_can_reverse_the_pull_and_rebound_onto_the_thrower()
	{
		var f = Starter(Trial, "rodeur");
		f.Move(new Cell(2, 0));
		f.Cast(1, C5);
		var pulled = new Cell(2, 2);
		Assert.Equal(D2, f.Preview(2, pulled).Ricochet?.To);
		f.Cast(2, pulled);
		Assert.Equal(FightStatus.Won, f.Status);
	}

	[Theory]
	[InlineData(false, 4, AttackSide.Front)]
	[InlineData(true, 1, AttackSide.Back)]
	public void Silence_can_change_the_origin_between_a_pull_and_a_shot(bool walk, int mp, AttackSide side)
	{
		var f = Starter(Trial, "rodeur");
		f.Cast(1, D2);
		if (walk)
			f.Move(D1);
		var preview = f.Preview(2, D4);
		Assert.Equal(C5, preview.Ricochet?.To);
		Assert.Equal(side, preview.Hits[0].Side);
		var events = f.Cast(2, D4);
		Assert.Equal(preview.Ricochet, Assert.Single(events.OfType<Ricochet>()));
		Assert.Equal((mp, 1), (f.MovementPoints, f.ActionPoints));
	}

	[SimFact]
	public void Compare_the_passage_to_the_same_board_without_it()
	{
		foreach (var room in Trial.Tableaux.Where(r => r.Passage.HasValue))
		foreach (var hero in Trial.Heroes)
		foreach (var content in new[] { Reference, Trial })
		{
			var f = Starter(content, hero.Id, room.Id);
			var cells = f.ReachableCells().Count;
			var script = new List<string>();
			var result = FightBot.Play(f, script: script);
			output.WriteLine($"{room.Id} {hero.Id} {(content == Trial ? "passage" : "control")} " +
				$"{cells} cells, {result.Status} in {result.TurnsPlayed} turns, loss {result.HpLost} HP, {string.Join(";", script)}");
		}
	}
}
