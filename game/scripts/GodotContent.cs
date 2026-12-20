using Arene.Core.Content;

namespace Arene.Game;

/// <summary>Reads content files from <c>res://content</c> for the core's loaders.</summary>
public sealed class GodotContent : IContentSource
{
	public string? Read(string name)
	{
		var path = $"res://content/{name}";
		return Godot.FileAccess.FileExists(path) ? Godot.FileAccess.GetFileAsString(path) : null;
	}
}
