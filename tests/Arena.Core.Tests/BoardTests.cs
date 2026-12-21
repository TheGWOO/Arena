using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>The board's rules (docs/design/board.md): the stage's scale, cells, quirks and the crumbling edge.</summary>
public class BoardTests
{
	[Fact]
	public void A_stage_scale_grows_the_enemies_hp_and_damage_and_marks_them()
	{
		var fight = Make([".......", "...B...", ".......", ".......", "...H...", ".......", "...K..."], new Scale(300, 150, 2));

		var brute = fight.At(3, 1);
		Assert.Equal(30_000, brute.Hp);
		Assert.Equal(10, brute.Damage);
		Assert.Equal(2, brute.Stage);
		Assert.Equal(1, fight.At(3, 6).Hp);
		fight.EndTurn();
		Assert.Equal(50, fight.Hp);
	}

	[Fact]
	public void A_slowed_enemy_takes_no_step_for_one_phase()
	{
		var fight = Make(["...B...", ".......", ".......", ".......", ".......", ".......", "...H..."]);
		var brute = fight.At(3, 0);
		brute.Slowed = true;

		fight.EndTurn();
		Assert.Equal(new Cell(3, 0), brute.Cell);
		Assert.False(brute.Slowed);

		fight.EndTurn();
		Assert.Equal(new Cell(3, 2), brute.Cell);
	}
}
