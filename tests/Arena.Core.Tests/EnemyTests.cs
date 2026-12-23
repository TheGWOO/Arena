using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>Enemies strike where the hero ends the turn (docs/design/mechanics.md, « Enemies: threat »).</summary>
public class EnemyTests
{
	[Fact]
	public void A_melee_enemy_walks_next_to_the_hero_and_strikes()
	{
		var fight = Make([".......", "...B...", ".......", ".......", "...H...", ".......", "......."]);

		var events = fight.EndTurn();

		Assert.Equal(new Cell(3, 3), fight.Units[0].Cell);
		Assert.Single(events.OfType<HeroHurt>());
		Assert.Equal(53, fight.Hp);
	}

	[Fact]
	public void A_melee_enemy_out_of_reach_only_closes_in()
	{
		var fight = Make(["...B...", ".......", ".......", ".......", ".......", ".......", "...H..."]);

		fight.EndTurn();

		Assert.Equal(new Cell(3, 2), fight.Units[0].Cell);
		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void A_slinger_strikes_from_range_with_line_of_sight()
	{
		var fight = Make([".......", "...L...", ".......", ".......", "...H...", ".......", "......."]);

		fight.EndTurn();

		Assert.Equal(55, fight.Hp);
	}

	[Fact]
	public void A_rock_in_the_line_shields_the_hero_from_a_slinger_that_cannot_step_around()
	{
		var fight = Make(["#L#....", "###....", ".......", ".......", ".H.....", ".......", "......."]);

		fight.EndTurn();

		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void Objects_do_not_block_the_line_of_sight()
	{
		var fight = Make([".......", "...L...", "...K...", ".......", "...H...", ".......", "......."]);

		fight.EndTurn();

		Assert.Equal(55, fight.Hp);
	}

	[Fact]
	public void An_enemy_walks_around_a_wall_rather_than_wait_behind_it()
	{
		var fight = Make([".......", "...B...", "######.", ".......", ".......", ".......", "...H..."]);

		fight.EndTurn();

		Assert.Equal(new Cell(5, 1), fight.Units[0].Cell);
	}

	[Fact]
	public void A_bomb_left_alone_explodes_at_the_end_of_the_heros_turn_before_the_enemies_move()
	{
		var fight = Make([".......", ".......", ".M.....", ".......", "...H...", ".......", "......."]);
		fight.CastAt(BombSlot, 1, 3);

		var events = fight.EndTurn();

		var boom = events.ToList().FindIndex(e => e is Exploded);
		Assert.True(boom >= 0 && boom < events.ToList().FindIndex(e => e is EnemyPhaseStarted));
		Assert.Contains(events.Hits(), h => h.Kind == HitKind.Explosion && h.Cell == new Cell(1, 2) && h.HeroTurn);
		Assert.DoesNotContain(fight.Units, u => u.IsObject);
	}

	[Fact]
	public void A_bombs_fuse_explodes_in_the_turns_mult()
	{
		var fight = Make([".......", "...H...", "...M...", ".......", ".......", ".......", "......."]);
		fight.At(3, 2).Facing = Direction.Down;
		fight.CastAt(StrikeSlot, 3, 2);
		fight.CastAt(BombSlot, 2, 3);

		var blast = fight.EndTurn().Hits().First(h => h.Kind == HitKind.Explosion);

		Assert.Equal(3L, blast.Mult);
	}

	[Fact]
	public void Standing_next_to_a_slinger_is_inside_its_minimum_range()
	{
		var fight = Make(["#######", "#L#....", "#H#....", ".......", ".......", ".......", "......."]);

		fight.EndTurn();

		Assert.Equal(60, fight.Hp);
	}

	[Fact]
	public void An_enemy_turns_to_face_the_hero_after_acting()
	{
		var fight = Make([".......", "...B...", ".......", ".......", "...H...", ".......", "......."]);
		fight.Units[0].Facing = Direction.Up;

		fight.EndTurn();

		Assert.Equal(Direction.Down, fight.Units[0].Facing);
	}

	[Fact]
	public void The_danger_of_a_cell_is_what_ending_the_turn_there_costs()
	{
		var fight = Make([".......", "...B...", ".......", ".......", "...H...", ".......", "......."]);

		var here = fight.Danger(fight.Hero);
		var away = fight.Danger(new Cell(0, 6));
		fight.EndTurn();

		Assert.Equal((7, 0), (here, away));
		Assert.Equal(60 - here, fight.Hp);
	}

	[Fact]
	public void An_enemy_walking_onto_a_rune_takes_its_hit()
	{
		var fight = Make([".......", ".......", ".......", "..BH...", ".......", ".......", "......."],
			Relic(Rule(Arena.Core.Content.EffectKind.Runes, 15)));
		fight.CastAt(WhirlSlot, 3, 3);
		fight.Move(new Cell(5, 3));

		var events = fight.EndTurn();

		Assert.Contains(events.Hits(), h => h.Kind == HitKind.Rune && h.Base == 15);
	}

	[Fact]
	public void Past_the_par_enemies_walk_further_and_hit_harder_each_turn()
	{
		var fight = Make([".......", ".......", ".......", "..BH...", ".......", ".......", "......."]);
		var par = Rules().Par;
		for (var turn = 1; turn < par; turn++)
			fight.EndTurn();

		var brute = Assert.Single(fight.Enemies);
		foreach (var (fury, steps, damage) in new[] { (0, 2, 7), (1, 3, 10), (2, 4, 14) })
		{
			Assert.Equal((par + fury, fury, steps), (fight.Turn, fight.Fury, fight.StepsOf(brute)));
			var hp = fight.Hp;
			fight.EndTurn();
			Assert.Equal(hp - damage, fight.Hp);
		}
	}
}
