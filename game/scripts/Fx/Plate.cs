using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// What every plate shares (a spell's sheet, a relic's medal, the pact, the pack, a door's arch): its footprint, 82
/// wide and 122 high, shorter in the shop; its own shadow, dropped once a hand holds it (<see cref="Tactile"/>); the
/// palette; and how it writes a line and lays an emblem. Each kind draws its own silhouette. Drawn by code on the
/// 640×360 canvas; the pointer goes through it to its card.
/// </summary>
public abstract partial class Plate : Control
{
	/// <summary>A tall plate's size; the shop's are shorter (<see cref="Height"/>).</summary>
	public static readonly Vector2 PlateSize = new(82, 122);

	/// <summary>The content's rules, for the numbers a plate shows (a bleed's AP, the far distance); set at creation.</summary>
	public Rules Rules { get; set; } = null!;

	/// <summary>Draws its own shadow; off when held, the hand draws one.</summary>
	public bool Shadow { get; set; } = true;

	float height = PlateSize.Y;

	/// <summary>The plate's height: 122, or less in the shop.</summary>
	public float Height
	{
		get => height;
		set
		{
			height = value;
			Changed();
		}
	}

	/// <summary>Too short for a tall plate's layout: the shop's, whose parts move up.</summary>
	protected bool Short => height < PlateSize.Y - 10;

	public override void _Ready()
	{
		CustomMinimumSize = new Vector2(PlateSize.X, height);
		MouseFilter = MouseFilterEnum.Ignore;
	}

	static readonly HashSet<string> unknown = [];

	/// <summary>
	/// The words of the content a plate met and has no drawing for (an effect, an area, a figure, a tag, a trigger…):
	/// the plate shows a stand-in, and the smoke check fails on any (<see cref="Art.Missing"/>).
	/// </summary>
	public static IReadOnlyCollection<string> Unknown => unknown;

	/// <summary>Records <paramref name="word"/> as undrawn and returns the stand-in.</summary>
	protected static T Missed<T>(string word, T stand)
	{
		unknown.Add(word);
		return stand;
	}

	/// <summary>Measures every spell's and relic's plate, so that <see cref="Unknown"/> holds every undrawn word.</summary>
	public static void Survey(GameContent content)
	{
		var spell = new SpellPlate { Rules = content.Rules };
		foreach (var s in content.Spells.Values)
			spell.Measure(s);
		spell.Free();
		foreach (var r in content.Relics.Values.Concat(content.Heroes.Select(h => h.Trait).OfType<RelicDef>()))
			RelicPlate.Measure(r, content.Rules);
	}

	/// <summary>After a change of what it shows: its footprint again, and a redraw.</summary>
	protected void Changed()
	{
		CustomMinimumSize = new Vector2(PlateSize.X, height);
		QueueRedraw();
	}

	protected static readonly Color Ink = new("1a1420"), Panel2 = new("29232f"), Rim = new("3b3343"), Rim2 = new("5a4e64"),
		Text = new("f4ecdf"), Dim = new("a197a8"), Gold = new("ffb81c"), Teal = new("3ec7c0"), TealFill = new("173634"),
		Red = new("ff4a3d"), Heal = new("6fcf6f");

	/// <summary>
	/// An emblem in colour (art's, 18×18), <paramref name="zoom"/> canvas pixels an art pixel, top-left at
	/// <paramref name="at"/>, over its shadow one art pixel lower (docs/art/style.md: code draws the shadow).
	/// </summary>
	public static void Emblem(CanvasItem g, Texture2D tex, Vector2 at, int zoom, Color? modulate = null)
	{
		var size = new Vector2(18, 18) * zoom;
		g.DrawTextureRect(tex, new Rect2(at + new Vector2(0, zoom), size), false, new Color(0, 0, 0, 0.5f));
		g.DrawTextureRect(tex, new Rect2(at, size), false, modulate ?? Colors.White);
	}

	/// <summary>
	/// A line of the pixel font, its top near (x, y) (or its right end at x), over a one-pixel shadow; returns its
	/// width. Measures only, without drawing, when <paramref name="draw"/> is false.
	/// </summary>
	protected float Write(string text, float x, float y, Color c, int size = 10, bool draw = true, bool shadow = true,
		HorizontalAlignment align = HorizontalAlignment.Left)
	{
		var font = Ui.Pixel;
		var tw = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
		if (!draw)
			return tw;
		var left = align == HorizontalAlignment.Right ? x - tw : x;
		var at = new Vector2(MathF.Round(left), MathF.Round(y + size * 0.8f));
		if (shadow)
			DrawString(font, at + new Vector2(1, 1), text, HorizontalAlignment.Left, -1, size, new Color(0, 0, 0, 0.8f));
		DrawString(font, at, text, HorizontalAlignment.Left, -1, size, c);
		return tw;
	}

	protected void R(float x, float y, float w, float h, Color c) => DrawRect(new Rect2(x, y, w, h), c);
}
