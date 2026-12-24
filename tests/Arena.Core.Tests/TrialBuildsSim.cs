using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>Separate the value of the two rules from the luck of finding them in the same run.</summary>
public class TrialBuildsSim(ITestOutputHelper output)
{
	static readonly DirectorySource Files = DirectorySource.FindRepositoryContent();
	static readonly GameContent Trial = GameContent.Load(new TrialSource(Files, "builds"));
	static readonly GameContent Original = GameContent.Load(Files);

	[SimFact]
	public void Replan_without_changing_the_opponents_or_the_bar()
	{
		foreach (var hero in Trial.Heroes)
		{
			// Give each hero the other one's displacement. Keep the signature.
			var extra = hero.Bar.Contains("harpon") ? "bourrade" : "harpon";
			var previous = new Dictionary<string, string>();
			Play("old", Original, "belier", "fauve");
			Play("none", Trial);
			Play("iron", Trial, "belier");
			Play("fire", Trial, "fauve");
			Play("pair", Trial, "belier", "fauve");

			void Play(string name, GameContent content, params string[] pieces)
			{
				var bar = hero.Bar.Append(extra).Select(id => content.Spells[id]).ToList();
				var kit = new Loadout(hero, bar, pieces.Select(id => content.Relics[id]).ToList(), hero.Hp);
				var turns = new List<int>();
				var wins = 0;
				var stops = 0;
				var marks = 0;
				var blasts = 0;
				var changed = 0;
				var hp = 0;
				foreach (var room in content.Tableaux)
				{
					var source = content.Run.Variations.SelectMany(group => group.Alternatives.SelectMany(group.Boards.Zip))
						.FirstOrDefault(b => b.Second == room.Id).First ?? room.Id;
					var stage = content.Run.Stages.Single(s => s.Steps.Any(doors => doors.Contains(source)));
					var fight = Fight.Start(content, room, kit, new Scale(stage.HpPercent, stage.DamagePercent));
					var log = new List<FightEvent>();
					var result = FightBot.Play(fight, log: log);
					var opening = string.Join(" ", log.TakeWhile(e => e is not TurnEnded)
						.Where(e => e is HeroMoved or SpellCast).Select(e => e is HeroMoved m
							? $"walk{m.To}" : $"{((SpellCast)e).Spell.Id}{((SpellCast)e).Target}"));
					if (previous.TryGetValue(room.Id, out var before))
					{
						if (before != opening) changed++;
					}
					else previous.Add(room.Id, opening);
					if (log.OfType<StatusApplied>().Any(m => m.RelicId == "belier")) marks++;
					if (log.OfType<PreyExploded>().Any()) blasts++;
					if (result.Status == FightStatus.Won) wins++;
					hp += result.HpLost;
					if (result.Status == FightStatus.Playing) stops++;
					turns.Add(result.TurnsPlayed);
					output.WriteLine($"{name} {room.Id} {result.Status} {result.TurnsPlayed} turns {result.HpLost} HP · {opening}");
				}
				turns.Sort();
				output.WriteLine($"TOTAL {hero.Id} {name} wins {wins}/{turns.Count}, mark {marks}, blast {blasts}, changed {changed}, HP {hp}, stops {stops}, median {SimDesign.Percentile(turns, 50)}, max {turns[^1]}");
			}
		}
	}

	[SimFact]
	public void Look_for_an_early_offer_after_taking_the_risky_door()
	{
		foreach (var hero in Trial.Heroes)
			CheckDeals(hero);
	}

	void CheckDeals(HeroDef hero)
	{
		var found = 0;
		foreach (var block in Enumerable.Range(1, 100))
		{
			var seed = SimDesign.Seed(block);
			var run = Run.Start(Trial, seed, hero: hero);
			run.Grant("belier");
			run.Win();
			run.Skip();
			run.Leave();
			run.ChooseDoor(1);
			run.Win();
			if (!run.Offers.Any(o => o.Id == "fauve"))
				continue;
			found++;
			output.WriteLine($"free seed {seed}, {run.Fight.Tableau.Id}, {string.Join(" ", run.Offers.Select(o => o.Id))}");
		}
		output.WriteLine($"TOTAL {hero.Id} Fauve offered {found}/100");
	}
}
