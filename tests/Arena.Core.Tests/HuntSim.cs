using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

/// <summary>A constructed loadout. Compare growth on the same nine fights without any offer draws.</summary>
public class HuntSim(ITestOutputHelper output)
{
	[SimFact]
	public void Compare_marked_kills_with_and_without_a_distance_condition()
	{
		var content = GameContent.Load(DirectorySource.FindRepositoryContent());
		var hunt = content.Relics["tableau_de_chasse"];
		var effect = hunt.Effects.Single();
		var original = hunt with { Effects = [effect with { Grow = effect.Grow! with { CloseAfter = 0, Radius = 0 } }] };
		foreach (var hero in content.Heroes)
		foreach (var support in new[] { false, true })
		foreach (var relic in new[] { original, hunt })
		{
			var turns = new List<int>();
			int cleared = 0, stacks = 0, wins = 0, stops = 0;
			foreach (var block in Enumerable.Range(1, 8))
			{
				var seed = SimDesign.Seed(block);
				var doors = SimDesign.Doors(block - 1);
				IReadOnlyDictionary<string, int>? carry = null;
				for (int step = 0; step < 9; step++)
				{
					var run = Run.Start(content, seed, step, hero, door: doors[step / 3]);
					var javelot = content.Spells["javelot"] with { Base = new[] { 12, 18, 27 }[run.Stage] };
					var kit = run.Loadout with
					{
						Bar = [content.Spells["flair"], content.Spells["feinte"], javelot],
						Relics = support ? [relic, content.Relics["meute"], content.Relics["trophee"]] : [relic],
						Stacks = carry,
					};
					var fight = Fight.Start(content, run.Fight.Tableau, kit, run.Fight.Scale);
					var result = FightBot.Play(fight);
					carry = fight.Stacks;
					turns.Add(result.TurnsPlayed);
					if (result.Status == FightStatus.Playing)
						stops++;
					if (result.Status == FightStatus.Won)
						cleared++;
					if (step == 8 && result.Status == FightStatus.Won)
						wins++;
				}
				stacks += carry!.GetValueOrDefault(relic.Id);
			}
			var rule = relic == hunt ? "trial" : "original";
			output.WriteLine($"hunt screen v2 {hero.Id} {support} {rule} won {cleared}/72 final {wins}/8 stacks {stacks}/8 turns {turns.Sum()}/72 stops {stops}, median {SimDesign.Percentile(turns.Order().ToArray(), 50)}");
		}
	}
}
