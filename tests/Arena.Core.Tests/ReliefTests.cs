using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

public class ReliefTests(ITestOutputHelper output)
{
	static readonly GameContent Content = GameContent.Load(DirectorySource.FindRepositoryContent());

	[Fact]
	public void The_boss_pair_is_known_at_the_start_and_replayed_in_the_climb()
	{
		var steps = Content.Run.Steps;
		HashSet<(string, string)> Options(string a, string b)
		{
			var group = Content.Run.Variations.Single(v => v.Boards.SequenceEqual([a, b]));
			return group.Alternatives.Prepend(group.Boards).Select(pair => (pair[0], pair[1])).ToHashSet();
		}
		var expected = Options(steps[2][0], steps[5][0]);
		var finishes = Options(steps[7][1], steps[8][0]);
		var pairs = new HashSet<(string, string)>();
		for (ulong seed = 1; seed <= 32; seed++)
		{
			var first = Run.Start(Content, seed);
			var last = Run.Start(Content, seed, 2);
			var next = Run.Start(Content, seed, 5);
			Assert.Same(first.StageBoss, last.Fight.Tableau);
			Assert.Equal(first.StageBossHp, last.Fight.StartEnemyHp);
			Assert.Same(first.StageBoss, Run.Start(Content, seed, 11).Fight.Tableau);
			Assert.Same(next.StageBoss, Run.Start(Content, seed, 14).Fight.Tableau);
			var final = Run.Start(Content, seed, 7, door: 1);
			var boss = Run.Start(Content, seed, 8);
			Assert.True(boss.Fight.Tableau.Crumble);
			Assert.Contains((final.Fight.Tableau.Id, boss.Fight.Tableau.Id), finishes);
			Assert.Equal(final.StageBossHp, boss.Fight.StartEnemyHp);
			pairs.Add((last.Fight.Tableau.Id, next.Fight.Tableau.Id));
		}
		Assert.True(expected.SetEquals(pairs));
	}

	[Fact]
	public void Every_challenge_has_an_opening_with_each_starting_bar()
	{
		var missing = new List<string>();
		foreach (var hero in Content.Heroes)
		foreach (var room in Content.Tableaux.Where(d => d.Challenge != Challenge.None))
		{
			var source = Content.Run.Variations.SelectMany(group => group.Alternatives.SelectMany(group.Boards.Zip))
				.FirstOrDefault(b => b.Second == room.Id).First ?? room.Id;
			var index = Content.Run.Steps.ToList().FindIndex(step => step.Contains(source));
			var run = Run.Start(Content, 1, index, hero);
			var f = Fight.Start(Content, room, run.Loadout, run.Fight.Scale);
			var path = Witness(f, 2);
			if (path is null)
				missing.Add($"{hero.Id}/{room.Id}");
			else
				output.WriteLine($"{hero.Id}/{room.Id} {string.Join(";", path.SelectMany(BotMoves.Script))}");
			Assert.False(f.ChallengeMet);
		}
		Assert.Empty(missing);
	}

	static List<BotMoves.Cast>? Witness(Fight f, int depth)
	{
		var starts = BotMoves.Casts(f).ToList();
		if (starts.FirstOrDefault(c => c.After.ChallengeMet) is { } hit)
			return [hit];
		if (depth > 1)
			foreach (var cast in starts)
				if (Witness(cast.After, depth - 1) is { } rest)
					return [cast, .. rest];
		return null;
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void A_free_refresh_expires_on_leaving_and_never_raises_the_paid_price(bool use)
	{
		var run = Enumerable.Range(1, 32).Select(seed => Run.Start(Content, (ulong)seed, 4, door: 1))
			.First(r => r.Fight.Tableau.Challenge != Challenge.None);
		void Meet()
		{
			foreach (var cast in Witness(run.Fight, 2)!)
			{
				if (cast.Move is { } move)
					run.Fight.Move(move);
				run.Fight.Cast(cast.Slot, cast.Target);
			}
			Assert.True(run.Fight.ChallengeMet);
			Assert.True(run.Fight.Clone().ChallengeMet);
		}
		Meet();
		run.RetryFight();
		Assert.False(run.Fight.ChallengeMet);
		Meet();
		run.Win();
		run.Skip();
		Assert.True(run.CanReroll);
		Assert.True(run.FreeReroll);
		Assert.Equal(0, run.RerollCost);
		var engraving = Assert.IsType<Offer>(run.Engraving);
		if (use)
		{
			var gold = run.Gold;
			run.Reroll();
			Assert.Equal(gold, run.Gold);
			Assert.Equal(engraving, run.Engraving);
			Assert.False(run.FreeReroll);
			Assert.Equal(Content.Shop.RerollPrice, run.RerollCost);
		}
		run.Leave();
		Assert.False(run.FreeReroll);
		Assert.Null(run.Engraving);
	}

	static Fight Pair(string row) => Make(new TableauDef("pair",
		[".......", ".......", ".......", row, ".......", ".......", "......."]) { Challenge = Challenge.Pair }, Scale.One);

	[Fact]
	public void A_pair_needs_two_foes_in_one_cast()
	{
		var fight = Pair("..MHM..");
		fight.CastAt(StrikeSlot, 2, 3);
		fight.CastAt(StrikeSlot, 4, 3);
		Assert.False(fight.ChallengeMet);

		fight.Preview(WhirlSlot, fight.Hero);
		Assert.False(fight.ChallengeMet);
		Assert.Equal(2, fight.Cast(WhirlSlot, fight.Hero).Hits().Select(h => h.UnitId).Distinct().Count());
		Assert.True(fight.ChallengeMet);
	}

	[Fact]
	public void Two_hits_on_one_foe_do_not_make_a_pair()
	{
		var fight = Pair(".HM#...");
		var hits = fight.CastAt(ShoveSlot, 2, 3).Hits();
		Assert.Equal(2, hits.Count);
		Assert.Single(hits.Select(h => h.UnitId).Distinct());
		Assert.False(fight.ChallengeMet);
	}

	[Fact]
	public void Hitting_a_barrel_and_one_foe_is_not_a_pair()
	{
		var f = Pair(".HKM...");
		Assert.True(f.CastAt(StrikeSlot, 2, 3).Hits().Count >= 2);
		Assert.False(f.ChallengeMet);
	}
}
