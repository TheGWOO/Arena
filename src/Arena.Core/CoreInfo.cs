using System.Reflection;

namespace Arena.Core;

/// <summary>
/// Identity of the core library. The game prints it at boot to show which build it loaded.
/// </summary>
public static class CoreInfo
{
	public const string Name = "Arena.Core";

	public static string Version { get; } =
		typeof(CoreInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
		?? "0.0.0";
}
