namespace Arene.Core.Content;

/// <summary>Supplies content files by name. The game reads them through Godot; tests read a directory or memory.</summary>
public interface IContentSource
{
	/// <summary>The file's text, or null if it does not exist.</summary>
	string? Read(string name);
}

public sealed class DirectorySource(string directory) : IContentSource
{
	public string Directory { get; } = directory;

	public string? Read(string name)
	{
		var path = Path.Combine(Directory, name);
		return File.Exists(path) ? File.ReadAllText(path) : null;
	}

	/// <summary>Finds <c>game/content</c> by walking up from a start directory (tests, tools).</summary>
	public static DirectorySource FindRepositoryContent(string? start = null)
	{
		var dir = new DirectoryInfo(start ?? AppContext.BaseDirectory);
		while (dir is not null)
		{
			var candidate = Path.Combine(dir.FullName, "game", "content");
			if (System.IO.Directory.Exists(candidate))
				return new DirectorySource(candidate);
			dir = dir.Parent;
		}
		throw new DirectoryNotFoundException($"Could not find game/content above {start ?? AppContext.BaseDirectory}");
	}
}

public sealed class MemorySource(IReadOnlyDictionary<string, string> files) : IContentSource
{
	public string? Read(string name) => files.TryGetValue(name, out var text) ? text : null;
}

/// <summary>One validation problem, naming the file, the record and the field.</summary>
public sealed record ContentError(string File, string Record, string Field, string Reason)
{
	public override string ToString() => $"{File}: {Record}.{Field}: {Reason}";
}
