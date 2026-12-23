using Arena.Core.Fights;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>What a spell's sheet exposes (docs/design/spells.md).</summary>
public class SpellSheetTests
{
	[Fact]
	public void A_strike_forms_dos_a_push_or_pull_a_collision_a_bomb_an_explosion()
	{
		Assert.Equal([Figure.Dos], Strike.Figures);
		Assert.Equal([Figure.Dos, Figure.Collision], Shove.Figures);
		Assert.Equal([Figure.Collision], Hook.Figures);
		Assert.Equal([Figure.Explosion], Bomb.Figures);
		Assert.Empty(Blink.Figures);
	}

	[Fact]
	public void Only_spells_reaching_two_cells_or_more_take_range_bonuses()
	{
		Assert.False(Strike.RangeBoostable);
		Assert.False(Whirl.RangeBoostable);
		Assert.True(Wall.RangeBoostable);
		Assert.True(Throw.RangeBoostable);
	}

}
