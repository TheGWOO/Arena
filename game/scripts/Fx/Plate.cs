using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// What every plate shares (a spell's sheet, a relic's medal, the pact, the pack, a door's arch): its footprint,
/// wide for gifts and compact in the shop; its own shadow, dropped once a hand holds it (<see cref="Tactile"/>); the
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

	public float Width { get; init; } = PlateSize.X;

	protected bool Wide => Width >= 110 && Height >= 148;
	protected static readonly Font Heading = new SystemFont { FontNames = ["Segoe UI", "Arial"], FontWeight = 800 };

	/// <summary>Fit long names without cutting through an accent or dropping a word.</summary>
	protected void Letter(string value, float x, float y, float width, int size, Color colour, bool centre = false)
	{
		while (size > 8 && Heading.GetStringSize(value, fontSize: size).X > width)
			size--;
		var at = new Vector2(x, MathF.Round(y + (Heading.GetAscent(size) - Heading.GetDescent(size)) / 2));
		DrawString(Heading, at, value, centre ? HorizontalAlignment.Center : HorizontalAlignment.Left, width, size, colour);
	}

	Tactile.Tier? rarity;

	/// <summary>Its rarity, shown on its frame (<see cref="Tactile.Seal"/>); unset, the content's (a bench's override).</summary>
	public Tactile.Tier? Rarity
	{
		get => rarity;
		set
		{
			rarity = value;
			Changed();
		}
	}

	/// <summary>The tier it shows: <see cref="Rarity"/> if set, else the content's.</summary>
	protected Tactile.Tier TierOf(Arena.Core.Content.Rarity r) => rarity ?? Tactile.TierOf(r);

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
		CustomMinimumSize = new Vector2(Width, height);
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
		foreach (var relic in content.Relics.Values)
			if (!ResourceLoader.Exists(RelicPlate.PrintPath(relic.Id)))
				Missed($"relic print {relic.Id}", false);
		foreach (var r in content.Relics.Values.Concat(content.Heroes.Select(h => h.Trait).OfType<RelicDef>()))
			RelicPlate.Measure(r, content.Rules);
	}

	/// <summary>A line across the face. Keep the pixel title when it fits and use the tooltip font for prose.</summary>
	protected void Caption(string value, float y, Color colour, bool title = false)
	{
		if (Wide && title)
		{
			Letter(value, 6, y, Width - 12, 15, colour, true);
			return;
		}
		if (title && Write(value, 0, 0, colour, draw: false) <= Width - 8)
		{
			Ui.Write(this, value, Width / 2, y, 10, colour);
			return;
		}
		var font = ThemeDB.FallbackFont;
		var size = 10;
		while (size > 8 && font.GetStringSize(value, fontSize: size).X > Width - 8)
			size--;
		var at = new Vector2(4, MathF.Round(y + (font.GetAscent(size) - font.GetDescent(size)) / 2));
		DrawString(font, at, value, HorizontalAlignment.Center, Width - 8, size, colour);
	}

	/// <summary>After a change of what it shows: its footprint again, and a redraw.</summary>
	protected void Changed()
	{
		CustomMinimumSize = new Vector2(Width, height);
		QueueRedraw();
	}

	protected static readonly Color Ink = new("120e1c"), Panel2 = new("241428"), Rim = new("904454"), Rim2 = new("c87859"),
		Text = new("fff0ce"), Dim = new("d7b6ac"), Gold = new("ffbd3c"), Teal = new("88ebae"), TealFill = new("173634"),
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

	// ---- the kinds' codes (graphic-grammar.md, "Reading at a glance"): shape first, then the face, then one mark ----

	/// <summary>What a thing between two fights is; each has its silhouette, its face and its token.</summary>
	public enum Kind { Spell, Relic, Upgrade, Pack, Pact }

	/// <summary>
	/// Each kind's face, flat (pixel's, Endesga): a spell's and an upgrade's night (the spell family), a relic's brown, a
	/// pact's ink. The frame stays the archetype's enamel; the silhouette says the kind, the face its family.
	/// </summary>
	public static Color Face(Kind k) => k switch
	{
		Kind.Relic => RelicFace,
		Kind.Pact => PactFace,
		_ => SpellFace,
	};

	protected static readonly Color SpellFace = new("110f20"), SpellNiche = new("3a4466"), RelicFace = new("281425"),
		PactFace = new("271021"), SpellToken = new("c0cbdc"), RelicToken = new("b86f50");

	/// <summary>
	/// A kind's token, the same everywhere (a door's reward, a pack's sealed fan, what a pact gives, a tooltip's header):
	/// the kind's silhouette in small, art's <c>art/kinds/&lt;kind&gt;.png</c> (11×14) at the biggest whole zoom that fits
	/// <paramref name="at"/>, centred; drawn by code while art has none.
	/// </summary>
	static readonly Dictionary<string, Texture2D?> tokens = [];

	/// <summary>
	/// Art's token, kept for good (with "none" for a missing file) and baked as the code's tokens are: a texture loaded
	/// in the draw and not held is freed after it, and the drawing points at a dead texture (white).
	/// </summary>
	static Texture2D? Baked(string path)
	{
		if (tokens.TryGetValue(path, out var tex))
			return tex;
		tex = ResourceLoader.Exists(path) && GD.Load<Texture2D>(path).GetImage() is { } img ? ImageTexture.CreateFromImage(img) : null;
		tokens[path] = tex;
		return tex;
	}

	public static void KindToken(CanvasItem g, Kind k, Rect2 at, bool rare = false, float shadow = 0.5f)
	{
		var name = k switch
		{
			Kind.Relic => rare ? "rare" : "relic",
			Kind.Upgrade => "upgrade",
			Kind.Pact => "pact",
			Kind.Pack => "spell",
			_ => "spell",
		};
		var path = $"res://art/kinds/{name}.png";
		if (Baked(path) is { } tex)
		{
			var size = tex.GetSize();
			var zoom = Math.Max(1, (int)MathF.Floor(MathF.Min(at.Size.X / size.X, at.Size.Y / size.Y)));
			var drawn = size * zoom;
			var pos = (at.Position + (at.Size - drawn) / 2).Round();
			if (shadow > 0)
				g.DrawTextureRect(tex, new Rect2(pos + new Vector2(0, 1), drawn), false, new Color(0, 0, 0, shadow));
			g.DrawTextureRect(tex, new Rect2(pos, drawn), false);
			return;
		}
		switch (k)
		{
			case Kind.Relic:
				// a sheet with a round head rising above it
				var head = MathF.Round(at.Size.X * 0.6f);
				var body = new Rect2(at.Position.X, at.Position.Y + head / 2, at.Size.X, at.Size.Y - head / 2);
				Token.Draw(g, Token.Shape.Slab, body, rare ? Gold : RelicToken, shadow: shadow);
				Token.Draw(g, Token.Shape.Disc, new Rect2(MathF.Round(at.GetCenter().X - head / 2), at.Position.Y, head, head), rare ? Gold : RelicToken, shadow: 0);
				break;
			case Kind.Upgrade:
				Token.Draw(g, Token.Shape.Slab, at, Gold, shadow: shadow);
				var scale = at.Size.Y >= 18 ? 2 : 1;
				var gs = Glyphs.Size("upgrade", scale);
				Glyphs.Draw(g, "upgrade", MathF.Round(at.GetCenter().X - gs.X / 2), MathF.Round(at.GetCenter().Y - gs.Y / 2), Ink, scale);
				break;
			case Kind.Pact:
				Token.Draw(g, Token.Shape.Slab, at, Red, shadow: shadow);
				break;
			default:
				Token.Draw(g, Token.Shape.Slab, at, SpellToken, shadow: shadow);
				break;
		}
	}
}
