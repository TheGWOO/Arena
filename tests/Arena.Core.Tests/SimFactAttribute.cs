namespace Arena.Core.Tests;

/// <summary>Opt-in simulations and tuning reports run only with <c>ARENA_SIM=1</c>.</summary>
public sealed class SimFactAttribute : FactAttribute
{
	// Keep a negative count out of unsigned seed loops, and never report an empty sample as a success.
	internal static int Seeds(int fallback)
	{
		var value = Environment.GetEnvironmentVariable("ARENA_SIM_SEEDS");
		if (string.IsNullOrEmpty(value))
			return fallback;
		return int.TryParse(value, out var count) && count > 0
			? count : throw new ArgumentException("ARENA_SIM_SEEDS must be a positive integer.");
	}

	public SimFactAttribute()
	{
		if (Environment.GetEnvironmentVariable("ARENA_SIM") != "1")
			Skip = "A tuning report: set ARENA_SIM=1 to run it.";
	}
}
