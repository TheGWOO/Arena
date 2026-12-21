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

	public static void Badge(CanvasItem g, int order, float x, float y)
	{
		Hud.Stamp(g, x - 7, y - 7, 14, 14, Hud.Ink, 4);
		Hud.Stamp(g, x - 6, y - 6, 12, 12, For(order), 3);
		Ui.Write(g, order.ToString(), x, y, 10, Hud.Ink);
	}
}
