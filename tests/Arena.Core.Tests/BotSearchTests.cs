using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class BotSearchTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	// Probe each square through the single-target rule, independently of CastTargets and the event list.
	static IEnumerable<(int Slot, Cell Target)> Legal(Fight f)
	{
		for (var slot = 0; slot < f.Bar.Count; slot++)
		for (var y = 0; y < f.Size; y++)
		for (var x = 0; x < f.Size; x++)
			if (f.CanCastAt(slot, new(x, y)))
				yield return (slot, new(x, y));
	}

	[Fact]
	public void Generator_covers_each_legal_walk_and_cast_once_including_empty_targets()
	{
		var kit = Loadout.Fresh(Shipped);
		kit = kit with { Bar = [.. kit.Bar, Shipped.Spells["rage"], Shipped.Spells["glas"], Shipped.Spells["rempart"]] };
		var f = Fight.Start(Shipped, Shipped.Tableau("s1a"), kit);
		var expected = new HashSet<(Cell? Move, int Slot, Cell Target)>();
		foreach (var cell in f.ReachableCells().Keys.Prepend(f.Hero))
		{
			var from = f.Clone();
			if (cell != f.Hero)
				from.Move(cell);
			foreach (var (slot, target) in Legal(from))
				expected.Add((cell == f.Hero ? null : cell, slot, target));
		}
		var generated = BotMoves.Casts(f).ToList();
		Assert.Equal(expected.Count, generated.Count);
		Assert.All(generated, c => Assert.True(expected.Remove((c.Move, c.Slot, c.Target))));
		Assert.Empty(expected);
		var spawn = generated.Where(c => c.Move is null).ToList();
		Assert.Single(spawn, c => c.Slot == 3);
		Assert.Contains(spawn, c => c.Slot == 4 && f.IsFree(c.Target));
		Assert.DoesNotContain(BotMoves.Casts(f, legacy: true), c => c.Slot is 3 or 4);
		foreach (var slot in new[] { 4, 5 })
		{
			var keys = spawn.Where(c => c.Slot == slot).Select(c => BotMoves.Key(c.After));
			Assert.Equal(f.CastTargets(slot).Count, keys.Distinct().Count());
		}
	}

	[Fact]
	public void Breaking_the_same_barrel_can_leave_different_casts_available()
	{
		var kit = Loadout.Fresh(Shipped);
		var a = Fight.Start(Shipped, Shipped.Tableau("boss1"), kit with { Bar = [.. kit.Bar, Shipped.Spells["entrave"]] });
		a.Move(new(4, 5));
		var b = a.Clone();
		a.CastAt(0, 4, 4);
		b.CastAt(3, 4, 4);
		Assert.True(a.CanCastAt(3, new(3, 2)));
		Assert.False(b.CanCastAt(3, new(3, 2)));
		Assert.Equal(BotMoves.Key(a, legacy: true), BotMoves.Key(b, legacy: true));
		Assert.NotEqual(BotMoves.Key(a), BotMoves.Key(b));
		Assert.Equal(BotMoves.Key(a), BotMoves.Key(a.Clone()));
	}

	static Fight Tiny(string row, SpellDef[] bar, params RelicDef[] relics)
	{
		var content = TestFights.Content();
		var hero = content.Heroes[0] with { MovementPoints = 0 };
		var board = new TableauDef("tiny", [".......", ".......", ".......", row, ".......", ".......", "......."]);
		return Fight.Start(content, board, new Loadout(hero, bar, relics, hero.Hp));
	}

	[Fact]
	public void Slowing_a_different_enemy_changes_the_next_enemy_phase()
	{
		var a = Tiny("B..H..B", [Throw with { Base = 0, Status = SpellStatus.Slowed }]);
		var b = a.Clone();
		a.CastAt(0, 0, 3);
		b.CastAt(0, 6, 3);
		Assert.NotEqual(BotMoves.Key(a), BotMoves.Key(b));
		a.EndTurn();
		b.EndTurn();
		Assert.NotNull(a.UnitAt(new(0, 3)));
		Assert.Null(b.UnitAt(new(0, 3)));
	}

	[Fact]
	public void Order_matters_when_the_first_delayed_landing_spends_a_guard()
	{
		var a = Tiny("HG.....", [Strike with { Delay = true }, Strike with { Delay = true, Base = 20 }]);
		var b = a.Clone();
		a.CastAt(0, 1, 3);
		a.CastAt(1, 1, 3);
		b.CastAt(1, 1, 3);
		b.CastAt(0, 1, 3);
		Assert.NotEqual(BotMoves.Key(a), BotMoves.Key(b));
		a.EndTurn();
		b.EndTurn();
		Assert.Equal(25, a.TurnTotal);
		Assert.Equal(20, b.TurnTotal);
	}

	[Fact]
	public void The_same_kills_in_a_different_order_can_leave_different_growth()
	{
		var relic = Relic(Number(EffectKind.Base, 0, tags: HitTag.Melee) with
		{
			Grow = new Growth(GrowOn.Event, TriggerEvent.Killed, 1, CloseAfter: 1, Radius: 1),
		});
		var a = Tiny(".WHM.W.", [Strike with { RangeMax = 4 }, Strike], relic);
		var b = a.Clone();
		a.CastAt(0, 1, 3);
		a.CastAt(0, 5, 3);
		b.CastAt(0, 5, 3);
		b.CastAt(0, 1, 3);
		Assert.Equal(a.TurnTotal, b.TurnTotal);
		Assert.NotEqual(BotMoves.Key(a), BotMoves.Key(b));
		Assert.Equal(11, Assert.Single(a.CastAt(1, 3, 3).Hits()).Base);
		Assert.Equal(12, Assert.Single(b.CastAt(1, 3, 3).Hits()).Base);
	}

	// One turn, zero MP, no merges or pruning. EndTurn includes enemy movement and delayed landings.
	static IEnumerable<Fight> Exhaust(Fight f, int depth)
	{
		if (f.Status != FightStatus.Playing)
		{
			yield return f;
			yield break;
		}
		Assert.Equal(0, f.MovementPoints);
		var end = f.Clone();
		end.EndTurn();
		yield return end;
		if (depth == 0)
			yield break;
		foreach (var (slot, target) in Legal(f))
		{
			var next = f.Clone();
			next.Cast(slot, target);
			foreach (var outcome in Exhaust(next, depth - 1))
				yield return outcome;
		}
	}

	static readonly SpellDef JabOnce = Strike with { Uses = 1, Base = 4 };

	[Fact]
	public void The_only_win_pays_before_striking_even_in_a_one_branch_beam()
	{
		var f = Tiny("HW.....", [JabOnce, Shipped.Spells["rage"]]);
		var win = Assert.Single(Exhaust(f, 2), e => e.Status == FightStatus.Won);
		Assert.Equal(FightStatus.Playing, FightBot.Play(f.Clone(), maxTurns: 1, legacy: true).Status);
		var log = new List<FightEvent>();
		var result = FightBot.Play(f, maxTurns: 1, width: 1, depth: 2, log: log);
		Assert.Equal(new[] { 1, 0 }, log.OfType<SpellCast>().Select(c => c.Slot));
		Assert.Equal(BotMoves.Key(win), BotMoves.Key(f));
		Assert.Equal(Shipped.Spells["rage"].Amount, result.HpLost);
	}

	[Fact]
	public void Losing_HP_still_counts_when_comparing_finished_turns()
	{
		var f = Tiny("HM.....", [JabOnce, Shipped.Spells["rage"]]);
		var cautious = FightBot.Play(f.Clone(), maxTurns: 1, depth: 2);
		var bold = FightBot.Play(f, maxTurns: 1, depth: 2, hpWeight: 0);
		Assert.Equal(0, cautious.HpLost);
		Assert.True(bold.HpLost > 0 && bold.BestTurn > cautious.BestTurn);
	}

	[Fact]
	public void A_delayed_win_needs_an_empty_area_where_the_enemy_will_walk()
	{
		var f = Tiny("H.....B", [Shipped.Spells["glas"] with { Base = 10_000 }]);
		var wins = Exhaust(f, 1).Where(e => e.Status == FightStatus.Won).ToList();
		Assert.NotEmpty(wins);
		var log = new List<FightEvent>();
		var copy = f.Clone();
		var result = FightBot.Play(copy, maxTurns: 1, width: 1, depth: 1, log: log);
		Assert.Equal(FightStatus.Won, result.Status);
		Assert.Equal(2, result.TurnsPlayed); // The landing opens the next turn inside EndTurn, even at the cap.
		Assert.Contains(wins, win => BotMoves.Key(win) == BotMoves.Key(copy));
		var target = Assert.Single(log.OfType<SpellCast>()).Target;
		Assert.All(f.AreaOf(0, target), c => Assert.True(f.IsFree(c)));
		Assert.Single(log.OfType<DelayedLanded>());
		var clean = CleanBot.Solve(f, maxTurns: 1, width: 1, depth: 1);
		Assert.True(clean.Clean);
		Assert.Equal(result.TurnsPlayed, clean.Turns);
	}

	[Fact]
	public void Reversing_a_beam_tie_changes_which_equally_good_target_is_hit()
	{
		var f = Tiny("MHM....", [JabOnce]);
		var reversed = f.Clone();
		FightBot.Play(f, maxTurns: 1, width: 1, depth: 1);
		FightBot.Play(reversed, maxTurns: 1, width: 1, depth: 1, reverseTies: true);
		Assert.Equal(f.BestTurn, reversed.BestTurn);
		Assert.NotEqual(f.At(0, 3).Hp, reversed.At(0, 3).Hp);
	}
}
