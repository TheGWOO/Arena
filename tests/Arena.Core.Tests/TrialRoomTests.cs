using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;
using Xunit.Abstractions;

namespace Arena.Core.Tests;

public class TrialRoomTests(ITestOutputHelper output)
{
	static Run Deal(string sample, string heroId, bool relic)
	{
		var source = DirectorySource.FindRepositoryContent();
		var errors = new List<ContentError>();
		var trial = GameContent.ReadControls(source, errors).Single(t => t.Id == sample);
		var content = GameContent.LoadTrial(source, trial.Catalogue, errors);
		Assert.Empty(errors);
		var hero = content.Heroes.Single(h => h.Id == heroId);
		var run = Run.Start(content, trial.SeedFor(hero), hero: hero);
		foreach (var item in trial.Extras(hero))
			Assert.True(run.Grant(item));
		run.Win();
		if (relic)
		{
			run.Skip();
			run.Leave();
			run.ChooseDoor(1);
			run.Win();
		}
		return run;
	}

	[Theory]
	[InlineData("bretteur", false)]
	[InlineData("rodeur", false)]
	[InlineData("bretteur", true)]
	[InlineData("rodeur", true)]
	public void The_same_free_choice_needs_a_sacrifice_only_in_the_full_kit(string hero, bool relic)
	{
		var full = Deal("full", hero, relic);
		var room = Deal("room", hero, relic);
		Assert.Equal(full.Fight.Rules with { MaxSpells = 7, MaxRelics = 6 }, room.Fight.Rules);
		Assert.Equal(full.Seed, room.Seed);
		Assert.Equal(full.Bar.Select(s => s.Id), room.Bar.Select(s => s.Id));
		Assert.Equal(full.Relics.Select(r => r.Id), room.Relics.Select(r => r.Id));
		Assert.Equal(full.Offers.Select(o => o.Id), room.Offers.Select(o => o.Id));
		var choice = relic ? "elan" : "grappin";
		var index = room.Offers.ToList().FindIndex(o => o.Id == choice);
		Assert.True(index >= 0);
		Assert.True(full.NeedsReplace(full.Offers[index]));
		Assert.Throws<InvalidOperationException>(() => full.Choose(index));
		Assert.False(room.NeedsReplace(room.Offers[index]));
		var preview = room.LoadoutWith(room.Offers[index]);
		room.Choose(index);
		Assert.Equal(preview.Bar, room.Bar);
		Assert.Equal(preview.Relics, room.Relics);
		Assert.Equal(full.Bar.Count + (relic ? 0 : 1), room.Bar.Count);
		Assert.Equal(full.Relics.Count + (relic ? 1 : 0), room.Relics.Count);
		// Taking one more fills the new slot. The next card must still ask for a swap.
		Assert.Contains(room.Cards, c => c is not null && c.IsRelic == relic && room.NeedsReplace(c));
		full.Choose(index, 0);
		Assert.Equal(choice, relic ? full.Relics[0].Id : full.Bar[0].Id);
	}

	[SimFact]
	public void Carry_one_extra_piece_into_the_second_stage()
	{
		var source = DirectorySource.FindRepositoryContent();
		var errors = new List<ContentError>();
		var trial = GameContent.ReadControls(source, errors).Single(t => t.Id == "room");
		var content = GameContent.LoadTrial(source, trial.Catalogue, errors);
		Assert.Empty(errors);
		foreach (var hero in content.Heroes)
		{
			var choices = Deal("room", hero.Id, false).Offers.Concat(Deal("room", hero.Id, true).Offers);
			foreach (var item in choices.Select(o => o.Id).Prepend(""))
			{
				var run = Run.Start(content, trial.SeedFor(hero), Run.StageStart(content, 1), hero);
				foreach (var id in trial.Extras(hero))
					Assert.True(run.Grant(id));
				if (item.Length > 0) Assert.True(run.Grant(item));
				// Reset HP and positions between rooms to isolate the value of the same extra piece.
				foreach (var board in content.Run.Stages[1].Steps.SelectMany(doors => doors))
				{
					var log = new List<FightEvent>();
					var fight = Fight.Start(content, content.Tableau(board), run.Loadout, run.Scale);
					var result = FightBot.Play(fight, log: log);
					var casts = log.OfType<SpellCast>();
					output.WriteLine($"later {hero.Id} {board} {(item.Length == 0 ? "decline" : item)} {result.Status} "
						+ $"{result.TurnsPlayed} {result.HpLost} {casts.Count(c => c.Spell.Id == item)} "
						+ string.Join(" ", casts.Select(c => $"{c.Spell.Id}{c.Target}")));
				}
			}
		}
	}

	[SimFact]
	public void Try_the_same_pick_in_place_of_each_piece_and_in_the_extra_slot()
	{
		foreach (var hero in new[] { "bretteur", "rodeur" })
		foreach (var relic in new[] { false, true })
		{
			var baseline = Deal("full", hero, relic);
			var slots = relic ? baseline.Relics.Count : baseline.Bar.Count;
			var offers = baseline.Offers.ToArray();
			// Earlier wins are forced. Vary only the free pick and how we make space for it.
			baseline.Skip();
			Play("decline", baseline);
			foreach (var offer in offers)
			{
				for (var i = -1; i < slots; i++)
				{
					var run = Deal(i < 0 ? "room" : "full", hero, relic);
					var give = i < 0 ? "add" : relic ? run.Relics[i].Id : run.Bar[i].Id;
					run.Choose(run.Offers.ToList().FindIndex(o => o.Id == offer.Id), i);
					Play($"{offer.Id} {give}", run);
				}
			}

			void Play(string choice, Run run)
			{
				run.Leave();
				if (!relic) run.ChooseDoor(0);
				var log = new List<FightEvent>();
				var result = FightBot.Play(run.Fight, log: log);
				var moves = log.OfType<SpellCast>().Select(c => $"{c.Spell.Id}{c.Target}");
				output.WriteLine($"{hero} {choice} {run.Fight.Tableau.Id} {result.Status} "
					+ $"{result.TurnsPlayed}t -{result.HpLost}HP {string.Join(" ", moves)}");
			}
		}
	}
}
