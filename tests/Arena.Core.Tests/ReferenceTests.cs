using System.Collections;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Runs;

namespace Arena.Core.Tests;

/// <summary>
/// Replaying a seed must repeat every choice and event within this build. For a refactor, set
/// <c>ARENA_REFERENCE_DUMP</c> to also compare against the historical fingerprint and save both traces.
/// Inspect the differences before accepting a new fingerprint after an intentional gameplay change.
/// </summary>
public class ReferenceTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	static readonly (ulong Seed, string Focus)[] Runs = [(1, "choc"), (2, "artificier")];

	// Choc, seed 1: a kill by falling leaves the hole open even with Éboulis.
	const string Expected = "13FFA126BB68ECFC";

	[Fact]
	public void Repeating_a_seed_and_policy_replays_the_same_run()
	{
		var dump = Environment.GetEnvironmentVariable("ARENA_REFERENCE_DUMP");
		var all = new StringBuilder();
		foreach (var (seed, focus) in Runs)
		{
			var text = Log(seed, focus);
			Assert.Equal(text, Log(seed, focus));
			if (!string.IsNullOrEmpty(dump))
			{
				all.Append(text);
				Directory.CreateDirectory(dump);
				File.WriteAllText(Path.Combine(dump, $"run-{seed}-{focus}.txt"), text);
			}
		}
		if (string.IsNullOrEmpty(dump))
			return;
		var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(all.ToString().ToLowerInvariant())))[..16];
		Assert.True(hash == Expected,
			$"Bot runs changed: fingerprint {hash}, reference {Expected}. Dump both versions with ARENA_REFERENCE_DUMP to see where.");
	}

	static string Log(ulong seed, string focus)
	{
		var log = new List<FightEvent>();
		var report = RunBot.Play(Shipped, seed, focus, log,
			combat: (fight, events) => FightBot.Play(fight, maxTurns: 30, log: events, legacy: true));
		Assert.True(report.Status is RunStatus.Won or RunStatus.Lost, $"{focus} #{seed} stopped on {report.Fights[^1]}.");
		Assert.Equal(FightStatus.Won, report.Fights[0].Result.Status);
		var text = new StringBuilder();
		text.AppendLine($"{report.Status} reached {report.Reached} best {report.BestTurn}");
		text.AppendLine(string.Join(" ", report.Fights));
		text.AppendLine(string.Join(" ", report.Picks));
		foreach (var e in log)
			text.AppendLine(Format(e));
		return text.ToString();
	}

	/// <summary>An event as its type and values; content definitions by their id, so the text stays short.</summary>
	static string Format(object? value) => value switch
	{
		null => "-",
		string s => s,
		IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
		IEnumerable list => "[" + string.Join(",", list.Cast<object?>().Select(Format)) + "]",
		_ when value.GetType().GetProperty("Id") is { PropertyType: var t } id && t == typeof(string) && value is not FightEvent
			=> (string)id.GetValue(value)!,
		_ when value.GetType().IsValueType => value.ToString()!,
		_ => value.GetType().Name + "(" + string.Join(" ", value.GetType()
			.GetProperties(BindingFlags.Public | BindingFlags.Instance)
			.Where(p => p.GetIndexParameters().Length == 0 && p.Name != "EqualityContract")
			.Select(p => Format(p.GetValue(value)))) + ")",
	};
}
