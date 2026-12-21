using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A token: a small physical piece (a disc, a gem, a slab) rather than a flat icon. Baked once per shape, size and
/// colour into a pixel-true texture: a rim lit on its top-left and shaded on its bottom-right, an inner bevel, a glint;
/// drawn with a hard shadow that lengthens with its lift. A sunk token is a socket: an empty place where one was (a
/// spent AP). Used by the HUD and, through feel, the board (bases, HP plates, order tags). See graphic-grammar.md,
/// "Tokens".
/// </summary>
public static class Token
{
	public enum Shape { Disc, Gem, Slab }

	static readonly Dictionary<(Shape, Vector2I, Color, bool), ImageTexture> baked = [];

	static readonly Color Ink = new("1a1420"), Glint = new("fffaf0");

	/// <summary>
	/// Draws a token at <paramref name="at"/> (its size sets the texture's, whole pixels): its shadow, 1 + <paramref name="lift"/>
	/// pixels under it, then the token raised by <paramref name="lift"/>.
	/// </summary>
	public static void Draw(CanvasItem g, Shape shape, Rect2 at, Color face, float lift = 0, bool sunk = false, float shadow = 0.5f)
	{
		var tex = Texture(shape, new Vector2I((int)at.Size.X, (int)at.Size.Y), face, sunk);
		var up = MathF.Round(lift);
		var pos = new Vector2(MathF.Round(at.Position.X), MathF.Round(at.Position.Y));
		if (!sunk && shadow > 0)
			g.DrawTexture(tex, pos + new Vector2(0, 1), new Color(0, 0, 0, shadow));
		g.DrawTexture(tex, pos - new Vector2(0, up));
	}

	/// <summary>The token's picture, baked once.</summary>
	public static Texture2D Texture(Shape shape, Vector2I size, Color face, bool sunk = false)
	{
		var key = (shape, size, face, sunk);
		if (baked.TryGetValue(key, out var tex))
			return tex;
		var img = Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rgba8);
		var lit = face.Lerp(Glint, 0.45f);
		var bevel = face.Lerp(Glint, 0.18f);
		var lip = face.Darkened(0.5f);
		var under = face.Darkened(0.2f);
		for (var y = 0; y < size.Y; y++)
		{
			for (var x = 0; x < size.X; x++)
			{
				if (!Inside(shape, size, x, y))
					continue;
				Color c;
				// the rim: lit where the outside is up or left, shaded where it is down or right
				var up = !Inside(shape, size, x, y - 1) || !Inside(shape, size, x - 1, y);
				var down = !Inside(shape, size, x, y + 1) || !Inside(shape, size, x + 1, y);
				var up2 = !Inside(shape, size, x - 1, y - 1) || !Inside(shape, size, x, y - 2) || !Inside(shape, size, x - 2, y);
				var down2 = !Inside(shape, size, x + 1, y + 1) || !Inside(shape, size, x, y + 2) || !Inside(shape, size, x + 2, y);
				if (sunk)
				{
					// a socket: the light falls on its far side
					c = up ? Ink.Darkened(0.3f) : down ? face.Darkened(0.35f) : Ink.Lerp(face, 0.12f);
				}
				else if (down)
					c = lip;
				else if (up)
					c = lit;
				else if (down2)
					c = under;
				else if (up2)
					c = bevel;
				else
					c = face;
				img.SetPixel(x, y, c);
			}
		}
		if (!sunk)
			Sparkle(img, shape, size);
		tex = ImageTexture.CreateFromImage(img);
		baked[key] = tex;
		return tex;
	}

	/// <summary>The glint: a pixel (two on a big token) on the bevel, up and left.</summary>
	static void Sparkle(Image img, Shape shape, Vector2I size)
	{
		var (x, y) = shape switch
		{
			Shape.Gem => (size.X / 2 - 1, Math.Max(1, size.Y / 4)),
			Shape.Slab => (2, 1),
			_ => ((int)MathF.Round(size.X * 0.3f), (int)MathF.Round(size.Y * 0.28f)),
		};
		if (Inside(shape, size, x, y))
			img.SetPixel(x, y, Glint);
		if (size.X >= 10 && Inside(shape, size, x + 1, y) && shape != Shape.Gem)
			img.SetPixel(x + 1, y, Glint);
	}

	static bool Inside(Shape shape, Vector2I size, int x, int y)
	{
		if (x < 0 || y < 0 || x >= size.X || y >= size.Y)
			return false;
		var dx = x + 0.5f - size.X / 2f;
		var dy = y + 0.5f - size.Y / 2f;
		return shape switch
		{
			// an ellipse fitting the box
			Shape.Disc => dx * dx / (size.X * size.X / 4f) + dy * dy / (size.Y * size.Y / 4f) <= 1.0f + 0.5f / Math.Max(size.X, size.Y),
			Shape.Gem => MathF.Abs(dx) / (size.X / 2f) + MathF.Abs(dy) / (size.Y / 2f) <= 1.0f + 0.5f / Math.Max(size.X, size.Y),
			// notched corners
			_ => !((x == 0 || x == size.X - 1) && (y == 0 || y == size.Y - 1)),
		};
	}
}
