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
			int cleared = 0, stacks = 0, wins = 0;
			for (ulong seed = 1; seed <= 8; seed++)
			{
				IReadOnlyDictionary<string, int>? carry = null;
				for (int step = 0; step < 9; step++)
				{
					var run = Run.Start(content, seed, step, hero, door: (int)(seed % 2));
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
					turns.Add(result.Turns);
					if (result.Status == FightStatus.Won)
						cleared++;
					if (step == 8 && result.Status == FightStatus.Won)
						wins++;
				}
				stacks += carry!.GetValueOrDefault(relic.Id);
			}
			var rule = relic == hunt ? "trial" : "original";
			output.WriteLine($"hunt {hero.Id} {support} {rule} won {cleared}/72 final {wins}/8 stacks {stacks}/8 turns {turns.Sum()}/72 median {turns.Order().ElementAt(35)}");
		}
	}
}
