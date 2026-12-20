using Godot;

namespace Arena.Game.View;

/// <summary>
/// The project palette (docs/design/art-direction.md, 3.2): warm charcoals for everything, saturated colour spent on
/// meaning only. Gold is the player's (opportunities, figures, Mult), red is theirs (threats).
/// </summary>
static class Palette
{
	public static readonly Color Ink = new("141017");
	public static readonly Color Panel = new("201b25");
	public static readonly Color Panel2 = new("29232f");
	public static readonly Color Line = new("3b3343");
	public static readonly Color Line2 = new("5a4e64");
	public static readonly Color Text = new("f4ecdf");
	public static readonly Color Dim = new("a197a8");
	public static readonly Color Gold = new("ffb81c");
	public static readonly Color GoldDim = new("8a6a20");
	public static readonly Color Red = new("ff4a3d");
	public static readonly Color Teal = new("3ec7c0");
	public static readonly Color Violet = new("b36bff");
	public static readonly Color Blue = new("79aee8");
	public static readonly Color Ember = new("ff8a2a");
	public static readonly Color Heal = new("6fcf6f");

	public static readonly Color FloorA = new("332e3a");
	public static readonly Color FloorB = new("38333f");
	public static readonly Color FloorEdgeA = new("413b4a");
	public static readonly Color FloorEdgeB = new("46404f");
	public static readonly Color Rim = new("29232f");
	public static readonly Color RimLight = new("4d4558");
	public static readonly Color Void = new("0b0710");
	public static readonly Color Rock = new("6e6874");
	public static readonly Color RockTop = new("918a96");
	public static readonly Color RockShade = new("55505c");

	public static readonly Color HeroBase = new("c9a45c");
	public static readonly Color EnemyBase = new("8a2b33");
	public static readonly Color InertBase = new("7a5c3b");

	public static Color Shade(Color c, float f) => new(c.R * f, c.G * f, c.B * f, c.A);

	public static Color Alpha(Color c, float a) => new(c.R, c.G, c.B, c.A * a);
}
