using Arena.Core.Content;
using Arena.Core.Fights;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>Isolated board entries. No purchases, relics or prior HP loss.</summary>
public class SilenceSim(ITestOutputHelper output)
{
	internal static bool HitSecondEnemy(IReadOnlyList<FightEvent> opening, IReadOnlySet<int> enemies)
	{
		// A rebound into a barrel can be followed by an explosion or a different cast.
		if (opening.OfType<Ricochet>().SingleOrDefault() is not { Missed: false } bounce)
			return false;
		var next = opening.SkipWhile(e => e != bounce).TakeWhile(e => e is not (SpellCast or TurnEnded))
			.OfType<Hit>().FirstOrDefault();
		return next is { HeroTurn: true, Kind: HitKind.Spell, Damage: > 0 }
			&& next.Cell == bounce.To && enemies.Contains(next.UnitId);
	}

	[SimFact]
	public void Compare_starter_bars_on_the_first_turn()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());
		var hero = content.Heroes.Single(h => h.Id == "rodeur");
		foreach (var bar in new IReadOnlyList<string>[] { hero.Bar, ["entaille", "flair", "javelot"], ["flair", "harpon", "javelot"] })
		{
			var kit = new Loadout(hero, bar.Select(id => content.Spells[id]).ToList(), [], hero.Hp);
			var pulled = 0;
			var free = 0;
			var doubleThrow = 0;
			var possible = 0;
			var turns = 0;
			var wins = 0;
			var stops = 0;
			foreach (var room in content.Tableaux)
			{
				var source = content.Run.Variations.SelectMany(group => group.Alternatives.SelectMany(group.Boards.Zip))
					.FirstOrDefault(b => b.Second == room.Id).First ?? room.Id;
				var stage = content.Run.Stages.Single(s => s.Steps.Any(doors => doors.Contains(source)));
				var f = Fight.Start(content, room, kit, new Scale(stage.HpPercent, stage.DamagePercent));
				var enemies = f.Enemies.Select(u => u.Id).ToHashSet();
				if (BotMoves.Casts(f).Any(c => c.Slot == 2 && !c.After.TraitReady))
					possible++;
				var log = new List<FightEvent>();
				var first = FightBot.Play(f, maxTurns: 1, log: log);
				var opening = log.TakeWhile(e => e is not TurnEnded).ToList();
				var spells = opening.OfType<SpellCast>().Select(s => s.Spell.Id).ToList();
				var hitsSecond = HitSecondEnemy(opening, enemies);
				var pull = opening.TakeWhile(e => e is not Ricochet).OfType<SpellCast>().Any(s => s.Spell.Id == "harpon");
				if (hitsSecond && pull) pulled++;
				if (hitsSecond && !pull) free++;
				if (spells.Take(2).SequenceEqual(["javelot", "javelot"])) doubleThrow++;
				var result = first.Status == FightStatus.Playing ? FightBot.Play(f) : first;
				turns += result.TurnsPlayed;
				if (result.Status == FightStatus.Playing) stops++;
				if (result.Status == FightStatus.Won) wins++;
				output.WriteLine($"board {room.Id} {string.Join(" ", spells)} second {hitsSecond} win {result.Status}");
			}
			output.WriteLine($"bar {string.Join(" ", bar)}: {possible} possible, {free} free, {pulled} with Harpon, {doubleThrow} doubles, {wins} wins, {stops} stops, {turns} turns");
		}
	}
}
