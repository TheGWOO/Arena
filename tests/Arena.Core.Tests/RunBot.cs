using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>
/// Plays whole runs with <see cref="FightBot"/>, picking rewards toward one zone (or resting when low), to see
/// whether each direction can reach and beat the boss, and at what cost.
/// </summary>
static class RunBot
{
	public sealed record Report(string Focus, ulong Seed, RunStatus Status, int Reached, IReadOnlyList<string> Fights, IReadOnlyList<string> Picks);

	public static Report Play(GameContent content, ulong seed, string focus)
	{
		var run = Run.Start(content, seed);
		var fights = new List<string>();
		var picks = new List<string>();
		while (run.Status is RunStatus.Fighting or RunStatus.Reward or RunStatus.Path)
		{
			if (run.Status == RunStatus.Path)
			{
				// Doors: alternate by seed and step, so the bot plays every tableau across seeds.
				var doors = run.Doors;
				var door = (int)((seed + (ulong)run.FightIndex) % (ulong)doors.Count);
				picks.Add($"door:{doors[door].Id}");
				run.ChooseDoor(door);
				continue;
			}
			if (run.Status == RunStatus.Fighting)
			{
				var result = FightBot.Play(run.Fight);
				fights.Add($"{run.Fight.Tableau.Id}:{result.Turns}t/-{result.HpLost}");
				if (run.Fight.Status == FightStatus.Playing)
				{
					// The bot stalled: count it as a loss.
					fights[^1] += "(stall)";
					return new Report(focus, seed, RunStatus.Lost, run.FightIndex, fights, picks);
				}
				run.FinishFight();
				continue;
			}
			var index = Pick(run, focus);
			if (index < 0)
			{
				picks.Add("rest");
				run.Rest();
			}
			else
			{
				picks.Add(run.Offers[index].Id);
				run.Choose(index);
			}
		}
		return new Report(focus, seed, run.Status, run.FightIndex, fights, picks);
	}

	static int Pick(Run run, string focus)
	{
		if (run.Hp < run.MaxHp * 35 / 100)
			return -1;
		for (var i = 0; i < run.Offers.Count; i++)
		{
			if (run.Offers[i].Upgrade is null && run.Offers[i].Zones.Contains(focus))
				return i;
		}
		return 0;
	}
}
