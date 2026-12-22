using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class ReadingTests
{
	[Fact]
	public void The_harpoon_landing_is_the_only_aim_and_the_bounce_uses_its_own_origin()
	{
		var fight = SignatureTests.ShippedFight("s1a", "rodeur");
		var from = new Cell(3, 1);
		var to = new Cell(3, 3);
		var brute = new Cell(2, 4);
		fight.Cast(1, from);
		Assert.Null(FightIntent.TryCreate(fight, 2, from));
		var order = FightIntent.TryCreate(fight, 2, to)!;
		var preview = fight.Preview(2, to);
		Assert.Equal(new Ricochet(to, brute, false), preview.Ricochet);
		Assert.Equal(AttackSide.Front, preview.Hits[0].Side);
		Assert.Equal(AttackSide.Back, preview.Hits[1].Side);
		Assert.NotEqual(AttackSide.Back, fight.UnitAt(brute)!.SideFrom(fight.Hero));
		Assert.Equal(1, preview.RemainingAp);
		Assert.Equal(4, fight.ActionPoints);
		Assert.True(order.CanPlay(fight));
		fight.Cast(order.Slot!.Value, order.Target);
		Assert.False(order.CanPlay(fight));
		Assert.Equal(preview.RemainingAp, fight.ActionPoints);
	}

	[Fact]
	public void Crossing_binds_the_exit_and_the_victim_and_keeps_the_takeoff_angle()
	{
		var fight = SignatureTests.ShippedFight("s1a", "bretteur");
		fight.Move(new Cell(2, 5));
		var exit = new Cell(2, 3);
		var brute = new Cell(2, 4);
		var order = FightIntent.TryCreate(fight, 0, exit)!;
		Assert.Equal(brute, order.Crossing);
		Assert.Null(FightIntent.TryCreate(fight, 0, brute)!.Crossing);
		var preview = fight.Preview(0, exit);
		Assert.Equal(AttackSide.Front, Assert.Single(preview.Hits).Side);
		fight.Cast(0, exit);
		Assert.False(order.CanPlay(fight));
		Assert.Equal(AttackSide.Back, Assert.Single(fight.Preview(0, brute).Hits).Side);
	}

	[Fact]
	public void Remaining_points_include_refunds_without_spending_the_order()
	{
		var fight = Make([".......", ".......", "...W...", "...H.M.", ".......", ".......", "......."],
			Relic(On(TriggerEvent.Killed, TriggerAction.GainAp)));
		var target = new Cell(3, 2);
		var before = fight.ActionPoints;
		var preview = fight.Preview(StrikeSlot, target);
		Assert.Equal(before, fight.ActionPoints);
		Assert.True(preview.RemainingAp > before - preview.Spell.Cost);
		fight.Cast(StrikeSlot, target);
		Assert.Equal(preview.RemainingAp, fight.ActionPoints);
	}
}
