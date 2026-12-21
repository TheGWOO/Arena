using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A token: a small piece (a disc, a gem, a slab) in flat pixel art. Baked once per shape, size and colour into a
/// pixel-true texture: one flat face and a 1 px outline a shade darker than the face (never black), no light, no bevel,
/// no glint; drawn with a hard flat shadow under it that lengthens with its lift. A sunk token is a socket: an empty
/// place where one was (a spent AP), a darker flat face with the same outline. Used by the HUD and, through feel, the
/// board (bases, HP plates, order tags). See graphic-grammar.md, "Tokens".
/// </summary>
public static class Token
{
	public enum Shape { Disc, Gem, Slab }

	static readonly Dictionary<(Shape, Vector2I, Color, bool), ImageTexture> baked = [];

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
		var fill = sunk ? face.Darkened(0.6f) : face;
		var rim = face.Darkened(sunk ? 0.75f : 0.45f);
		for (var y = 0; y < size.Y; y++)
		{
			for (var x = 0; x < size.X; x++)
			{
				if (!Inside(shape, size, x, y))
					continue;
				var edge = !Inside(shape, size, x, y - 1) || !Inside(shape, size, x - 1, y)
					|| !Inside(shape, size, x, y + 1) || !Inside(shape, size, x + 1, y);
				img.SetPixel(x, y, edge ? rim : fill);
			}
		}
		tex = ImageTexture.CreateFromImage(img);
		baked[key] = tex;
		return tex;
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
