namespace Arena.Core.Tests;

/// <summary>Opt-in simulations and tuning reports run only with <c>ARENA_SIM=1</c>.</summary>
public sealed class SimFactAttribute : FactAttribute
{
	public SimFactAttribute()
	{
		if (Environment.GetEnvironmentVariable("ARENA_SIM") != "1")
			Skip = "A tuning report: set ARENA_SIM=1 to run it.";
	}
}
