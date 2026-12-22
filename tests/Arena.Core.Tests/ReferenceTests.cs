using System.Collections;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Arena.Core.Content;
using Arena.Core.Fights;

namespace Arena.Core.Tests;

/// <summary>
/// Behaviour guard for refactors: whole runs played by <see cref="RunBot"/> on fixed seeds, every fight event and
/// choice reduced to one fingerprint. A change in the rules, the content or the randomness changes it. When the change
/// is meant, set <see cref="Expected"/> to the new value. The text is hashed lower-cased (a string turned into an enum
/// keeps its fingerprint). <c>ARENA_REFERENCE_DUMP</c> names a folder to write each run's readable log into, to diff
/// two versions.
/// </summary>
public class ReferenceTests
{
	static readonly GameContent Shipped = GameContent.Load(DirectorySource.FindRepositoryContent());

	static readonly (ulong Seed, string Focus)[] Runs = [(1, "choc"), (2, "artificier")];

	const string Expected = "A94DED6602A2F481";

	[Fact]
	public void Bot_runs_match_the_reference()
	{
		var all = new StringBuilder();
		var dump = Environment.GetEnvironmentVariable("ARENA_REFERENCE_DUMP");
		foreach (var (seed, focus) in Runs)
		{
			var text = Log(seed, focus);
			all.Append(text);
			if (!string.IsNullOrEmpty(dump))
			{
				Directory.CreateDirectory(dump);
				File.WriteAllText(Path.Combine(dump, $"run-{seed}-{focus}.txt"), text);
			}
		}
		var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(all.ToString().ToLowerInvariant())))[..16];
		Assert.True(hash == Expected,
			$"Bot runs changed: fingerprint {hash}, reference {Expected}. Dump both versions with ARENA_REFERENCE_DUMP to see where.");
	}

	static string Log(ulong seed, string focus)
	{
		var log = new List<FightEvent>();
		var report = RunBot.Play(Shipped, seed, focus, log);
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
