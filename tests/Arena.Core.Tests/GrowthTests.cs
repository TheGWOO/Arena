using Arena.Core.Content;
using Arena.Core.Fights;
using static Arena.Core.Tests.TestFights;

namespace Arena.Core.Tests;

/// <summary>Relics that grow while held and keep what they gained (docs/design/pool.md, « Growth »).</summary>
public class GrowthTests
{
	static RelicEffect Growing(EffectKind kind, int amount, Growth grow, params string[] tags) =>
		Number(kind, amount, Per.None, tags) with { Grow = grow };

	static RelicDef Named(string id, params RelicEffect[] effects) => new(id, id, "", [], effects);

	static Fight MakeWith(TableauDef tableau, IReadOnlyDictionary<string, int>? stacks, params RelicDef[] relics)
	{
		var content = TestFights.Content();
		var loadout = new Loadout(content.Heroes[0], All, relics, 60, Stacks: stacks);
		return Fight.Start(content, tableau, loadout);
	}

	[Fact]
	public void An_amount_grows_by_adding_its_step_each_time()
	{
		var plus = Growing(EffectKind.Base, 0, new Growth(GrowOn.Event, TriggerEvent.Killed, 3));
		var times = Growing(EffectKind.Times, 1, new Growth(GrowOn.Boss, TriggerEvent.Killed, 1));

		Assert.Equal((0, 9), (plus.Grown(0), plus.Grown(3)));
		Assert.Equal((1, 4), (times.Grown(0), times.Grown(3)));
		Assert.Equal(int.MaxValue, plus.Grown(int.MaxValue));
	}

	[Fact]
	public void A_kill_grows_the_relic_at_once_for_the_next_hits()
	{
		var bones = Named("bones", Growing(EffectKind.Base, 0, new Growth(GrowOn.Event, TriggerEvent.Killed, 3)));
		var fight = MakeWith(new TableauDef("t", [".......", ".......", "...W...", "...HM..", ".......", ".......", "......."]), null, bones);

		var events = fight.CastAt(StrikeSlot, 3, 2);
		Assert.Equal(new Grew("bones", 1), Assert.Single(events.OfType<Grew>()));

		Assert.Equal(1, fight.Stacks["bones"]);
		var hit = Assert.Single(fight.CastAt(StrikeSlot, 4, 3).Hits());
		Assert.Equal(13L, hit.Base);
	}

	[Fact]
	public void The_stacks_carried_in_set_the_amount()
	{
		var crown = Named("crown", Growing(EffectKind.Times, 1, new Growth(GrowOn.Boss, TriggerEvent.Killed, 1)));
		var fight = MakeWith(new TableauDef("t", [".......", ".......", "...M...", "...H...", ".......", ".......", "......."]),
			new Dictionary<string, int> { ["crown"] = 3 }, crown);

		var hit = Assert.Single(fight.CastAt(StrikeSlot, 3, 2).Hits());

		Assert.Equal(4L, hit.Mult);
	}

	[Theory]
	[InlineData(false, 1, 0)]
	[InlineData(true, 1, 1)]
	public void A_won_fight_grows_the_fight_relics_and_a_boss_the_boss_relics(bool boss, int fights, int bosses)
	{
		var veteran = Named("veteran", Growing(EffectKind.Mult, 0, new Growth(GrowOn.Fight, TriggerEvent.Killed, 1)));
		var crown = Named("crown", Growing(EffectKind.Times, 1, new Growth(GrowOn.Boss, TriggerEvent.Killed, 1)));
		var fight = MakeWith(new TableauDef("t", [".......", ".......", "...W...", "...H...", ".......", ".......", "......."], Boss: boss),
			null, veteran, crown);
		Assert.Empty(fight.Stacks);

		fight.CastAt(StrikeSlot, 3, 2);

		Assert.Equal(FightStatus.Won, fight.Status);
		Assert.Equal(fights, fight.Stacks.GetValueOrDefault("veteran"));
		Assert.Equal(bosses, fight.Stacks.GetValueOrDefault("crown"));
	}

	[Theory]
	[InlineData(0, 1, 2)]
	[InlineData(2, 3, 4)]
	[InlineData(3, 3, 4)]
	[InlineData(6, 6, 7)]
	public void The_hunt_needs_a_close_kill_after_its_threshold_but_still_boosts_far_hits(int initial, int far, int close)
	{
		var shipped = GameContent.Load(DirectorySource.FindRepositoryContent());
		var hunt = shipped.Relics["tableau_de_chasse"];
		var content = TestFights.Content();
		var attack = Throw with { Uses = 0, LineOfSight = false };
		var board = new TableauDef("t", ["...W...", ".......", ".......", "...H.W.", ".......", ".......", "......."]);
		var kit = new Loadout(content.Heroes[0], [shipped.Spells["flair"], attack], [hunt], 60,
			Stacks: new Dictionary<string, int> { [hunt.Id] = initial });
		var f = Fight.Start(content, board, kit);
		f.CastAt(0, 3, 0);
		var hit = Assert.Single(f.CastAt(1, 3, 0).Hits());
		Assert.Equal(1 + content.Rules.PreyMult + initial, hit.Mult);
		Assert.Equal(far, f.Stacks[hunt.Id]);
		var copy = f.Clone();
		copy.CastAt(0, 5, 3);
		copy.CastAt(1, 5, 3);
		Assert.Equal(close, copy.Stacks[hunt.Id]);
		Assert.Equal(far, f.Stacks[hunt.Id]);
	}

	[Theory]
	[InlineData("""{ "kind": "mult", "amount": 0, "grow": { "on": "boss", "close_after": 3, "radius": 2 } }""", "close_after")]
	[InlineData("""{ "kind": "mult", "amount": 0, "grow": { "on": "killed_prey", "close_after": 3 } }""", "radius")]
	[InlineData("""{ "kind": "base", "amount": 0, "grow": { "on": "killed", "by": 1 } }""", null)]
	[InlineData("""{ "kind": "times", "amount": 1, "grow": { "on": "boss", "by": 1 } }""", null)]
	[InlineData("""{ "kind": "base", "amount": 0, "grow": { "on": "sunrise", "by": 1 } }""", "on")]
	[InlineData("""{ "kind": "times", "amount": 0, "grow": { "on": "boss", "by": 1 } }""", "amount")]
	[InlineData("""{ "kind": "stat", "stat": "ap", "amount": 1, "grow": { "on": "fight" } }""", "grow")]
	[InlineData("""{ "kind": "base", "amount": 0 }""", "amount")]
	public void The_growth_words_are_checked(string effect, string? field)
	{
		var shipped = DirectorySource.FindRepositoryContent();
		var files = Directory.GetFiles(shipped.Directory, "*.json").ToDictionary(f => Path.GetFileName(f), f => File.ReadAllText(f));
		files[GameContent.RelicsFile] = files[GameContent.RelicsFile].Replace("\"relics\": [",
			$$"""
			"relics": [ { "id": "x", "name": "X", "text": "t", "zones": ["choc"], "effects": [ {{effect}} ] },
			""");

		var problems = GameContent.Load(new MemorySource(files)).Problems.Where(p => p.Record.StartsWith('x')).ToList();

		if (field is null)
			Assert.Empty(problems);
		else
			Assert.Contains(problems, p => p.Field == field);
	}

	[Fact]
	public void A_relic_grows_on_one_thing()
	{
		var shipped = DirectorySource.FindRepositoryContent();
		var files = Directory.GetFiles(shipped.Directory, "*.json").ToDictionary(f => Path.GetFileName(f), f => File.ReadAllText(f));
		files[GameContent.RelicsFile] = files[GameContent.RelicsFile].Replace("\"relics\": [", """
			"relics": [ { "id": "x", "name": "X", "text": "t", "zones": ["choc"], "effects": [
				{ "kind": "base", "amount": 0, "grow": { "on": "killed", "by": 1 } },
				{ "kind": "mult", "amount": 0, "grow": { "on": "boss", "by": 1 } } ] },
			""");

		Assert.Contains(GameContent.Load(new MemorySource(files)).Problems, p => p.Record == "x" && p.Field == "effects");
	}
}
