using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Arena.Core.Content;

namespace Arena.Core.Tests;

/// <summary>Reusable exploratory panel. Reserve confirmation seeds separately in tools/simulation.</summary>
static class SimDesign
{
	public static ulong Seed(int block) => BinaryPrimitives.ReadUInt64LittleEndian(
		SHA256.HashData(Encoding.ASCII.GetBytes(FormattableString.Invariant($"arena-screen-v2-{block}"))));

	// Keep the focus offset unchanged when studying an unlock or a single family.
	public static int Route(GameContent content, int block, string focus)
	{
		var index = focus == RunBot.Kit ? 0 : content.Archetypes.Keys.Order(StringComparer.Ordinal).ToList().IndexOf(focus);
		return index < 0 ? throw new ArgumentException($"Unknown focus {focus}") : (block - 1 + index) & 7;
	}

	public static int[] Doors(int route, int endless = 0) =>
		Enumerable.Range(0, checked(3 + endless)).Select(stage => (route >> (2 - stage % 3)) & 1).ToArray();

	public static HeroDef Hero(GameContent content) =>
		Environment.GetEnvironmentVariable("ARENA_SIM_HERO") is { Length: > 0 } id
			? content.Heroes.SingleOrDefault(h => h.Id == id) ?? throw new ArgumentException($"Unknown hero {id}")
			: content.Heroes[0];

	public static int? Number(string name) => Parse(name, Environment.GetEnvironmentVariable("ARENA_SIM_" + name));

	internal static int? Parse(string name, string? value) => string.IsNullOrEmpty(value) ? null
		: int.TryParse(value, out var n) && n >= 0 ? n
		: throw new ArgumentException($"ARENA_SIM_{name} must be a nonnegative integer.");

	// Input is sorted. Use the midpoint for the median and nearest rank for other quantiles.
	public static double Percentile<T>(IReadOnlyList<T> values, int percent) where T : IConvertible
	{
		if (values.Count == 0 || percent is < 1 or > 100)
			throw new ArgumentException("Expected sorted values and a percentile in [1,100].");
		var n = values.Count;
		return percent == 50
			? (Convert.ToDouble(values[(n - 1) / 2]) + Convert.ToDouble(values[n / 2])) / 2
			: Convert.ToDouble(values[(int)((n * (long)percent - 1) / 100)]);
	}
}
