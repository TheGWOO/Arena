using Godot;

namespace Arena.Game.View;

/// <summary>Same initiative ink on a unit, its queue entry and its threatened cells.</summary>
internal static class ThreatInk
{
	static readonly Color[] Colours = [
		new("ffb762"), new("ff668b"), new("d698ff"), new("92afff"),
		new("73e0d9"), new("f7da7d"), new("ef95cc"), new("afdfa0"),
	];

	public static Color For(int order) => order <= 0 ? new Color("ffe6cd") : Colours[(order - 1) % Colours.Length];
}
