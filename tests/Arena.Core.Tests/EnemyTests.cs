using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class EnemyTests
{
	[Fact]
	public void A_brute_steps_next_to_the_hero_and_strikes_them()
	{
		var fight = Make(
			"...B...",
			".......",
			".......",
			"...H...",
			".......",
			".......",
			".......");
		var brute = fight.At(3, 0);

		Assert.Equal([Direction.Down, Direction.Down], brute.Intent!.Steps);
		Assert.Equal(Direction.Down, brute.Facing);

		var events = fight.EndTurn();

		Assert.Equal(new Cell(3, 2), brute.Cell);
		Assert.Equal(50, fight.Hp);
		Assert.Contains(events, e => e is HeroHurt { Amount: 10 });
		Assert.Equal(2, fight.Turn);
	}

	[Fact]
	public void The_hero_dodges_by_leaving_the_struck_cell()
	{
		var fight = Make(
			"...B...",
			".......",
			".......",
			"...H...",
			".......",
			".......",
			".......");

		fight.Move(new Cell(0, 3));
		fight.EndTurn();

		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void A_lancer_strikes_its_whole_line_and_catches_enemies_in_crossfire()
	{
		var fight = Make(
			".......",
			".......",
			".......",
			"L..T..H",
			".......",
			".......",
			".......");

		var events = fight.EndTurn();

		Assert.Equal(52, fight.Hp);
		var crossfire = Assert.Single(events.Hits());
		Assert.Equal((HitKind.Crossfire, 25L), (crossfire.Kind, crossfire.Damage)); // a quarter of 100 HP
	}

	[Fact]
	public void A_pushed_enemy_strikes_with_the_same_shape_from_its_new_cell()
	{
		// The brute will strike right, at the hero; pushed up two cells, it strikes the target instead.
		var fight = Make(
			"...T...",
			".......",
			"..BH...",
			".......",
			".......",
			".......",
			".......");

		fight.Move(new Cell(2, 3));
		fight.CastAt(ShoveSlot, 2, 2);
		var brute = fight.At(2, 0);
		Assert.Equal([new Cell(3, 0)], fight.IntentCells(brute).Strike);

		var events = fight.EndTurn();

		Assert.Equal(75L, fight.At(3, 0).Hp);
		Assert.Equal(60, fight.Hp);
		Assert.Single(events.Hits(), h => h.Kind == HitKind.Crossfire);
	}

	[Fact]
	public void A_mannequin_turns_to_face_the_hero_after_the_enemies_act()
	{
		var fight = Make(
			".......",
			"...F...",
			".......",
			"...H...",
			".......",
			".......",
			".......");

		fight.Move(new Cell(5, 2));
		fight.EndTurn();

		Assert.Equal(Direction.Right, fight.At(3, 1).Facing);
	}

	[Fact]
	public void The_fight_is_lost_when_the_hero_falls()
	{
		var fight = Fight.Start(TestFights.Content(), new TableauDef("t", [
			".......",
			"...B...",
			"...H...",
			".......",
			".......",
			".......",
			"......."]), heroHp: 5);

		var events = fight.EndTurn();

		Assert.Equal(FightStatus.Lost, fight.Status);
		Assert.Equal(new FightEnded(FightStatus.Lost), events[^1]);
	}

	[Fact]
	public void Enemies_act_in_their_shown_order()
	{
		var fight = Make(
			"B.....B",
			".......",
			".......",
			"...H...",
			".......",
			".......",
			".......");

		var struck = fight.EndTurn().OfType<EnemyStruck>().Select(e => e.UnitId).ToList();

		Assert.Equal([1, 2], struck);
		Assert.Equal([1, 2], fight.Units.Select(u => u.Order));
	}

	[Fact]
	public void A_lancer_behind_a_rock_steps_out_of_the_blocked_line()
	{
		var fight = Make(
			"...L...",
			"...#...",
			".......",
			".......",
			".......",
			".......",
			"...H...");

		var lancer = fight.At(3, 0);

		Assert.Single(lancer.Intent!.Steps);
		Assert.NotEqual(3, fight.IntentCells(lancer).Path[^1].X);
	}
}
