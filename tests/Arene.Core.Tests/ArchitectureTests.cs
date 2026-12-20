namespace Arene.Core.Tests;

/// <summary>
/// Guards the dependency rule: Arene.Core stays engine-free so it can be built, tested and simulated headlessly.
/// </summary>
public class ArchitectureTests
{
	[Fact]
	public void Core_references_only_the_base_class_library()
	{
		var references = typeof(CoreInfo).Assembly.GetReferencedAssemblies().Select(r => r.Name ?? "");

		// Anything outside the BCL must be allowed here on purpose, with a decision record in docs/decisions.
		var foreign = references.Where(name => !IsBaseClassLibrary(name)).ToList();

		Assert.Empty(foreign);
	}

	[Fact]
	public void Core_reports_a_version()
	{
		Assert.False(string.IsNullOrWhiteSpace(CoreInfo.Version));
	}

	static bool IsBaseClassLibrary(string name) =>
		name is "System" or "netstandard" or "mscorlib" || name.StartsWith("System.", StringComparison.Ordinal);
}
