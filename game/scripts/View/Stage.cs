using Arena.Core.Fights;
using Arena.Core.Grid;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The pixel stage (480×270): the pit, its floor, the reading layer (reach, intents, the cast's preview) and the
/// figurines on their bases. Drawn every frame from the screen's state; it decides nothing.
/// </summary>
sealed partial class Stage : Node2D
{
	static readonly float[] Bayer = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
	static readonly Color[] Smoke = [new("100d13"), new("1a151e"), new("261e29"), new("352936")];

	ImageTexture background = null!;

	public FightScreen Screen { get; set; } = null!;

	FightScreen screen => Screen;

	public override void _Ready()
	{
		TextureFilter = TextureFilterEnum.Nearest;
		background = MakeBackground();
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		DrawTexture(background, Vector2.Zero);
		var shake = screen.ShakeNow;
		DrawSetTransform(shake);
		Braziers();
		Floor();
		Overlays();
		Rocks();
		Figurines();
		Particles();
		DrawSetTransform(Vector2.Zero);
		Embers();
	}

	// ---- The pit ----

	static ImageTexture MakeBackground()
	{
		var image = Image.CreateEmpty(Layout.StageW, Layout.StageH, false, Image.Format.Rgba8);
		var centre = new Vector2(Layout.StageW / 2f, Layout.StageH / 2f);
		for (var y = 0; y < Layout.StageH; y++)
		{
			for (var x = 0; x < Layout.StageW; x++)
			{
				var d = (new Vector2(x, y) - centre) / new Vector2(Layout.StageW * 0.62f, Layout.StageH * 0.62f);
				var v = 1 - Math.Clamp(d.Length(), 0, 1);
				var idx = (int)Math.Clamp(Math.Floor(v * 3.6 + (Bayer[(y & 3) * 4 + (x & 3)] + 0.5) / 16 - 0.6), 0, 3);
				image.SetPixel(x, y, Smoke[idx]);
			}
		}
		return ImageTexture.CreateFromImage(image);
	}

	void Braziers()
	{
		var span = Layout.Cell * Layout.Cells;
		Vector2[] at =
		[
			new(Layout.BoardX - 10, Layout.BoardY - 2), new(Layout.BoardX + span + 5, Layout.BoardY - 2),
			new(Layout.BoardX - 10, Layout.BoardY + span - 10), new(Layout.BoardX + span + 5, Layout.BoardY + span - 10),
		];
		var t = screen.Clock.Real;
		for (var i = 0; i < at.Length; i++)
		{
			var p = at[i];
			Rect(p.X, p.Y + 3, 5, 9, Palette.Void);
			Rect(p.X + 1, p.Y + 4, 3, 8, Palette.RimLight);
			Rect(p.X + 1, p.Y + 4, 1, 8, new Color("6c6378"));
			Rect(p.X - 1, p.Y + 2, 7, 2, new Color("7a5c2b"));
			Rect(p.X - 1, p.Y + 2, 7, 1, Palette.HeroBase);
			var flick = 0.5 + 0.25 * Math.Sin(t * 0.011 + i * 2.1) + 0.25 * Math.Sin(t * 0.027 + i * 5.3);
			var height = 2 + (int)Math.Round(flick * 3 + screen.Heat * 2);
			for (var k = 0; k < height; k++)
			{
				var w = k == 0 ? 5 : k < height - 1 ? 3 : 1;
				var xo = (int)Math.Round(Math.Sin(t * 0.02 + k + i) * 0.6);
				Rect(p.X + (5 - w) / 2 + xo, p.Y + 1 - k, w, 1, k == 0 ? Palette.Ember : k < 2 ? Palette.Gold : new Color("fff2b0"));
			}
			if (screen.Fx.R(0, 1) < 0.02f + screen.Heat * 0.15f)
				screen.Fx.EmbersAt(p + new Vector2(2.5f, -height), 1, 1, screen.Clock.Real);
		}
	}

	void Floor()
	{
		var bx = Layout.BoardX;
		var by = Layout.BoardY;
		var cs = Layout.Cell;
		var span = cs * Layout.Cells;
		Rect(bx - 4, by - 3, span + 7, span + 7, Palette.Void);
		Rect(bx - 3, by - 3, span + 5, span + 5, Palette.Rim);
		Rect(bx - 3, by - 3, span + 5, 1, Palette.RimLight);
		Rect(bx - 1, by - 1, span + 1, span + 1, new Color("120c1a"));
		for (var y = 0; y < Layout.Cells; y++)
		{
			for (var x = 0; x < Layout.Cells; x++)
			{
				var odd = (x + y) % 2 == 1;
				Rect(bx + x * cs, by + y * cs, cs - 1, cs - 1, odd ? Palette.FloorB : Palette.FloorA);
				Rect(bx + x * cs, by + y * cs, cs - 1, 1, odd ? Palette.FloorEdgeB : Palette.FloorEdgeA);
				if (Hash(x, y, 7) < 0.35f)
					Rect(bx + x * cs + 3 + (int)(Hash(x, y, 1) * 18), by + y * cs + 4 + (int)(Hash(x, y, 2) * 16), 2, 1, new Color("2d2934"));
			}
		}
	}

	// ---- The reading layer ----

	void Overlays()
	{
		var crawl = (int)(screen.Clock.Real / 140);
		var fight = screen.Fight;

		if (!screen.Busy && screen.Selected is null)
		{
			foreach (var cell in screen.Reach.Keys)
				Dither(cell, Palette.Alpha(Palette.Blue, 0.45f), 6, crawl);
		}
		if (!screen.Busy && screen.Selected is not null)
		{
			foreach (var cell in screen.Targets)
				Dither(cell, Palette.Alpha(Palette.Gold, 0.55f), 5, crawl);
		}

		if (!screen.Busy && fight.Status == FightStatus.Playing)
		{
			foreach (var unit in fight.Units)
			{
				if (unit.Intent is null)
					continue;
				var alpha = screen.HoveredEnemy is { } h && h != unit.Id ? 0.25f : 1f;
				var (path, strike) = fight.IntentCells(unit);
				foreach (var cell in path)
				{
					var c = Layout.CellOrigin(Layout.V(cell)) + new Vector2(Layout.Cell / 2 - 1, Layout.Cell / 2 - 1);
					Rect(c.X, c.Y, 2, 2, Palette.Alpha(Palette.Red, 0.8f * alpha));
				}
				foreach (var cell in strike)
				{
					Dither(cell, Palette.Alpha(Palette.Red, alpha), 3, crawl);
					Frame(cell, Palette.Alpha(Palette.Red, alpha));
				}
			}
		}

		foreach (var (cell, start) in screen.StrikeFlashes)
		{
			var age = screen.Clock.Now - start;
			if (age is < 0 or > 260)
				continue;
			var o = Layout.CellOrigin(Layout.V(cell));
			Rect(o.X, o.Y, Layout.Cell - 1, Layout.Cell - 1, Palette.Alpha(Palette.Red, 0.55f * (float)(1 - age / 260)));
		}

		if (!screen.Busy && screen.Preview is { } preview)
			Preview(preview, crawl);
		if (!screen.Busy && screen.Hovered is { } hovered && fight.InBounds(hovered))
			Frame(hovered, Palette.Alpha(Palette.Text, 0.35f));
	}

	void Preview(CastPreview preview, int crawl)
	{
		var pulse = Math.Sin(screen.Clock.Real * 0.008) > 0 ? Palette.Gold : new Color("c98a10");
		foreach (var hit in preview.Hits)
			Frame(hit.Cell, pulse);
		if (preview.HeroTo is { } to)
			Frame(to, Palette.Gold);
		foreach (var push in preview.Pushes)
			DottedLine(push.From, push.To, crawl);
		foreach (var impact in preview.Impacts)
		{
			var a = Layout.CellOrigin(Layout.V(impact.Cell)) + new Vector2(Layout.Cell / 2, Layout.Cell / 2);
			var b = Layout.CellOrigin(Layout.V(impact.Against)) + new Vector2(Layout.Cell / 2, Layout.Cell / 2);
			Star((a + b) / 2, Palette.Gold);
		}
	}

	void DottedLine(Cell from, Cell to, int crawl)
	{
		var a = Layout.CellOrigin(Layout.V(from)) + new Vector2(Layout.Cell / 2, Layout.Cell / 2);
		var b = Layout.CellOrigin(Layout.V(to)) + new Vector2(Layout.Cell / 2, Layout.Cell / 2);
		var length = (int)a.DistanceTo(b);
		var dir = (b - a).Normalized();
		for (var i = crawl % 4; i < length; i += 4)
		{
			var p = (a + dir * i).Round();
			Rect(p.X, p.Y, 2, 2, Palette.Gold);
		}
	}

	void Star(Vector2 c, Color color)
	{
		c = c.Round();
		Rect(c.X - 1, c.Y - 4, 2, 8, color);
		Rect(c.X - 4, c.Y - 1, 8, 2, color);
		Rect(c.X - 3, c.Y - 3, 1, 1, color);
		Rect(c.X + 2, c.Y - 3, 1, 1, color);
		Rect(c.X - 3, c.Y + 2, 1, 1, color);
		Rect(c.X + 2, c.Y + 2, 1, 1, color);
	}

	void Dither(Cell cell, Color color, int step, int crawl)
	{
		var o = Layout.CellOrigin(Layout.V(cell));
		for (var j = 1; j < Layout.Cell - 2; j++)
		{
			for (var i = 1; i < Layout.Cell - 2; i++)
			{
				if ((i + j + crawl) % step == 0)
					Rect(o.X + i, o.Y + j, 1, 1, color);
			}
		}
	}

	void Frame(Cell cell, Color color)
	{
		var o = Layout.CellOrigin(Layout.V(cell));
		var s = Layout.Cell;
		Rect(o.X, o.Y, s - 1, 1, color);
		Rect(o.X, o.Y + s - 2, s - 1, 1, color);
		Rect(o.X, o.Y, 1, s - 1, color);
		Rect(o.X + s - 2, o.Y, 1, s - 1, color);
	}

	void Rocks()
	{
		foreach (var rock in screen.Fight.Rocks)
		{
			var o = Layout.CellOrigin(Layout.V(rock));
			Rect(o.X + 5, o.Y + 8, 18, 16, new Color("0e0a14"));
			Rect(o.X + 5, o.Y + 6, 18, 15, Palette.Rock);
			Rect(o.X + 5, o.Y + 6, 18, 4, Palette.RockTop);
			Rect(o.X + 8, o.Y + 5, 11, 1, Palette.RockTop);
			Rect(o.X + 5, o.Y + 18, 18, 3, Palette.RockShade);
			Rect(o.X + 13, o.Y + 11, 1, 5, Palette.RockShade);
		}
	}

	// ---- The figurines ----

	void Figurines()
	{
		var views = screen.AllViews().Where(v => !v.Gone).OrderBy(v => v.Pos.Y).ToList();
		foreach (var v in views)
		{
			var c = (Layout.BaseCentre(v.Pos) + v.Nudge).Round();
			if (v.Dissolve < 0.5f)
				Base(v, c);
			var hovered = screen.HoveredEnemy == v.Id && !v.IsHero;
			var lift = (v.Lift > 0 ? 2 : 0) + (hovered ? 1 : 0);
			var bob = v.Dead ? 0 : (int)((screen.Clock.Real / 650 + v.Phase) % 2);
			var squash = v.Squash > 0.4f ? 1 : 0;
			var at = new Vector2(c.X - Sprites.Width / 2, c.Y - Sprites.Height + 2 - lift + squash - bob);
			Sprite(v, at);
		}
	}

	void Base(UnitView v, Vector2 c)
	{
		var rim = v.IsHero ? Palette.HeroBase : v.Inert ? Palette.InertBase : Palette.EnemyBase;
		if (screen.HoveredEnemy == v.Id)
			rim = new Color("f3eadb");
		Ellipse(c + new Vector2(0, 1), 9, 3, Palette.Void);
		Ellipse(c, 9, 3, rim);
		Ellipse(c, 8, 2, Palette.Rim);
		if (v.IsHero || v.Dead)
			return;
		var unit = screen.Fight.UnitById(v.Id);
		var lit = unit is not null && !screen.Busy && screen.Fight.IsBehind(unit) && Math.Sin(screen.Clock.Real * 0.008) > -0.3;
		var back = lit ? Palette.Gold : Palette.GoldDim;
		var notch = v.Inert ? Palette.Text : Palette.Red;
		switch (v.Facing)
		{
			case Direction.Right:
			case Direction.Left:
				var s = v.Facing == Direction.Right ? 1 : -1;
				Rect(c.X - s * 9 - (s > 0 ? 0 : 1), c.Y - 1, 2, 3, back);
				Rect(c.X - s * 8 - (s > 0 ? 0 : 1), c.Y - 2, 2, 5, back);
				Rect(c.X + s * 10 - (s > 0 ? 1 : 0), c.Y - 1, 2, 2, notch);
				break;
			case Direction.Down:
				Rect(c.X - 5, c.Y - 3, 11, 1, back);
				Rect(c.X - 7, c.Y - 2, 2, 1, back);
				Rect(c.X + 6, c.Y - 2, 2, 1, back);
				Rect(c.X - 1, c.Y + 3, 3, 2, notch);
				break;
			case Direction.Up:
				Rect(c.X - 5, c.Y + 3, 11, 1, back);
				Rect(c.X - 7, c.Y + 2, 2, 1, back);
				Rect(c.X + 6, c.Y + 2, 2, 1, back);
				Rect(c.X - 1, c.Y - 5, 3, 2, notch);
				break;
		}
	}

	void Sprite(UnitView v, Vector2 at)
	{
		var white = screen.Clock.Now < v.FlashUntil;
		var flip = v.LookLeft;
		if (v.Dissolve > 0)
		{
			var rows = Sprites.Rows(v.Kind);
			for (var r = 0; r < rows.Length; r++)
			{
				for (var c = 0; c < Sprites.Width; c++)
				{
					var ch = rows[r][flip ? Sprites.Width - 1 - c : c];
					if (ch == '.')
						continue;
					var n = Hash(r, c, v.Seed);
					if (n < v.Dissolve - 0.2f)
						continue;
					var color = n < v.Dissolve - 0.1f ? new Color("fff2b0") : n < v.Dissolve ? Palette.Ember : Sprites.ColorOf(ch);
					Rect(at.X + c, at.Y + r, 1, 1, color);
				}
			}
			return;
		}
		var texture = Sprites.Figurine(v.Kind, white);
		var wobble = v.Wobble > 0.02f;
		if (!wobble)
		{
			DrawTextureRect(texture, new Rect2(at.X, at.Y, flip ? -Sprites.Width : Sprites.Width, Sprites.Height), false);
			return;
		}
		for (var r = 0; r < Sprites.Height; r++)
		{
			var off = MathF.Round(MathF.Sin(r * 0.9f + (float)screen.Clock.Now * 0.045f) * 1.6f * v.Wobble);
			var dst = new Rect2(at.X + off, at.Y + r, flip ? -Sprites.Width : Sprites.Width, 1);
			DrawTextureRectRegion(texture, dst, new Rect2(0, r, Sprites.Width, 1));
		}
	}

	void Particles()
	{
		var now = screen.Clock.Now;
		foreach (var p in screen.Fx.Particles)
		{
			var age = (float)(now - p.Start);
			if (age < 0 || age > p.Life)
				continue;
			var k = age / (float)p.Life;
			if (p.Kind == "ring")
			{
				var radius = MathF.Round((3 + 32 * Clock.Out(k)));
				for (var i = 0; i < 28; i++)
				{
					var a = i / 28f * Mathf.Tau;
					Rect(MathF.Round(p.At.X + MathF.Cos(a) * radius), MathF.Round(p.At.Y + MathF.Sin(a) * radius), 1, 1, p.Color);
				}
				continue;
			}
			var pos = p.At + p.Velocity * age + new Vector2(0, 0.5f * p.Gravity * age * age);
			var size = k < 0.4f ? 2 : 1;
			var color = p.Kind == "dust" && k >= 0.5f ? new Color("8f86a3") : p.Color;
			Rect(MathF.Round(pos.X), MathF.Round(pos.Y), size, size, color);
		}
	}

	void Embers()
	{
		var real = screen.Clock.Real;
		foreach (var e in screen.Fx.Embers)
		{
			var age = (float)(real - e.Start);
			var k = age / (float)e.Life;
			if (k is < 0 or > 1)
				continue;
			var x = e.At.X + e.Velocity.X * age + MathF.Sin(age * 0.004f + e.Phase) * 1.5f;
			var y = e.At.Y + e.Velocity.Y * age;
			var color = k < 0.3f ? new Color("fff2b0") : k < 0.6f ? Palette.Gold : k < 0.85f ? Palette.Ember : Palette.EnemyBase;
			Rect(MathF.Round(x), MathF.Round(y), 1, 1, color);
		}
	}

	// ---- Pixel helpers ----

	void Rect(float x, float y, float w, float h, Color color) => DrawRect(new Rect2(x, y, w, h), color);

	void Ellipse(Vector2 c, int rx, int ry, Color color)
	{
		for (var dy = -ry; dy <= ry; dy++)
		{
			var w = (int)Math.Floor(rx * Math.Sqrt(Math.Max(0, 1 - (double)(dy * dy) / (ry * ry))));
			Rect(c.X - w, c.Y + dy, 2 * w + 1, 1, color);
		}
	}

	static float Hash(int a, int b, int c)
	{
		var h = unchecked(a * 374761393 + b * 668265263 + c * 1103515245);
		h = unchecked((h ^ (int)((uint)h >> 13)) * 1274126177);
		return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296f;
	}
}
