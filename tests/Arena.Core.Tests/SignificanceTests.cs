using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>The significance ladder (docs/design/significance.md): what deserves a celebration.</summary>
public class SignificanceTests
{
	static readonly Content.Rules Ladder = Rules();

	[Theory]
	[InlineData(1, Tier.Quiet)]
	[InlineData(2, Tier.Low)]
	[InlineData(3, Tier.Low)]
	[InlineData(4, Tier.High)]
	[InlineData(6, Tier.High)]
	[InlineData(7, Tier.Peak)]
	[InlineData(40, Tier.Peak)]
	public void A_hit_is_ranked_by_the_mult_it_used(long mult, Tier tier) =>
		Assert.Equal(tier, Significance.OfHit(Ladder, mult));

	[Theory]
	[InlineData(0, Tier.Quiet)]
	[InlineData(24, Tier.Quiet)]
	[InlineData(25, Tier.Low)]
	[InlineData(50, Tier.High)]
	[InlineData(99, Tier.High)]
	[InlineData(100, Tier.Peak)]
	[InlineData(300, Tier.Peak)]
	public void A_turn_is_ranked_by_its_share_of_the_fights_enemy_hp(long total, Tier tier) =>
		Assert.Equal(tier, Significance.OfTurn(Ladder, total, fightHp: 100));

	[Theory]
	[InlineData(100, 0, false)]
	[InlineData(140, 100, false)]
	[InlineData(150, 100, true)]
	public void A_record_must_beat_the_best_by_half_again(long total, long best, bool record) =>
		Assert.Equal(record, Significance.IsRecord(Ladder, total, best));

	[Fact]
	public void A_fight_measures_turns_against_its_enemies_hp_at_the_start()
	{
		var fight = Make([".......", "...H...", "...W...", ".......", "...W...", ".......", "......."]);

		Assert.Equal(20, fight.StartEnemyHp);
		Assert.Equal(Tier.Peak, fight.TierOfTurn(20));
		Assert.Equal(Tier.Low, fight.TierOfTurn(5));
	}

	[Fact]
	public void A_plain_hit_is_quiet_and_a_hit_from_behind_is_not()
	{
		var fight = Make([".......", "...H...", "...M...", ".......", ".......", ".......", "......."]);
		fight.At(3, 2).Facing = Direction.Up;
		var plain = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());
		fight.At(3, 2).Facing = Direction.Down;
		var dos = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.Equal(Tier.Quiet, fight.TierOf(plain));
		Assert.Equal(Tier.Low, fight.TierOf(dos));
	}
}
