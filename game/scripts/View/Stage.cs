using Arena.Core.Fights;
using Arena.Core.Grid;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The pixel stage, 320×180, scaled ×4 (the mock-up's <c>drawStage</c>): the arena's floor and stone rim, the reading
/// layer (reach, spell targets, the cast's preview, intents), rocks, braziers, the figurines on their bases, particles
/// and embers. The smoke behind it is a shader (<see cref="Shaders.Swirl"/>). It draws the screen's state; it decides
/// nothing.
/// </summary>
sealed partial class Stage : Node2D
{
	static readonly (int X, int Y)[] Braziers =
	[
		(Ui.LBX - 6, Ui.LBY - 2), (Ui.LBX + Ui.N * Ui.CS + 1, Ui.LBY - 2),
		(Ui.LBX - 6, Ui.LBY + Ui.N * Ui.CS - 9), (Ui.LBX + Ui.N * Ui.CS + 1, Ui.LBY + Ui.N * Ui.CS - 9),
	];

	public FightScreen Screen { get; set; } = null!;

	FightScreen S => Screen;

	public static float Flick(int i, double t) => 0.5f + 0.25f * MathF.Sin((float)(t * 0.011) + i * 2.1f) + 0.25f * MathF.Sin((float)(t * 0.027) + i * 5.3f);

	public static IEnumerable<(int X, int Y)> BrazierSpots => Braziers;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		Ui.Alpha = 1;
		Floor();
		Reading();
		Rocks();
		BrazierFires();
		Figurines();
		Particles();
		Embers();
	}

	void R(float x, float y, float w, float h, Color c) => Ui.R(this, x, y, w, h, c);

	void Floor()
	{
		const int cs = Ui.CS, bx = Ui.LBX, by = Ui.LBY, n = Ui.N;
		R(bx - 4, by - 3, cs * n + 7, cs * n + 7, new Color("0b0710"));
		R(bx - 3, by - 3, cs * n + 5, cs * n + 5, new Color("29232f"));
		R(bx - 3, by - 3, cs * n + 5, 1, new Color("4d4558"));
		R(bx - 1, by - 1, cs * n + 1, cs * n + 1, new Color("120c1a"));
		for (var y = 0; y < n; y++)
		{
			for (var x = 0; x < n; x++)
			{
				var odd = (x + y) % 2 == 1;
				R(bx + x * cs, by + y * cs, cs - 1, cs - 1, odd ? new Color("38333f") : new Color("332e3a"));
				R(bx + x * cs, by + y * cs, cs - 1, 1, odd ? new Color("46404f") : new Color("413b4a"));
				if (Ui.Hash(x, y, 7) < 0.35f)
					R(bx + x * cs + 3 + MathF.Floor(Ui.Hash(x, y, 1) * 12), by + y * cs + 4 + MathF.Floor(Ui.Hash(x, y, 2) * 10), 2, 1, new Color("2d2934"));
			}
		}
	}

	// ---- The reading layer: marching dither for reach and danger, solid outlines for the cast ----

	int Crawl => (int)Math.Floor(S.Clock.Now / 140);

	void Dither(Cell cell, Color col, int step)
	{
		var crawl = Crawl;
		var x0 = Ui.LBX + cell.X * Ui.CS;
		var y0 = Ui.LBY + cell.Y * Ui.CS;
		for (var j = 1; j < Ui.CS - 2; j++)
		{
			for (var i = 1; i < Ui.CS - 2; i++)
			{
				if ((i + j + crawl) % step == 0)
					R(x0 + i, y0 + j, 1, 1, col);
			}
		}
	}

	void Frame(Cell cell, Color col)
	{
		var x = Ui.LBX + cell.X * Ui.CS;
		var y = Ui.LBY + cell.Y * Ui.CS;
		const int cs = Ui.CS;
		R(x, y, cs - 1, 1, col);
		R(x, y + cs - 2, cs - 1, 1, col);
		R(x, y, 1, cs - 1, col);
		R(x + cs - 2, y, 1, cs - 1, col);
	}

	static Vector2 Centre(Cell c) => new(Ui.LBX + c.X * Ui.CS + Ui.CS / 2 - 1, Ui.LBY + c.Y * Ui.CS + Ui.CS / 2 - 1);

	void Reading()
	{
		var planning = S.Planning;
		if (planning && S.Selected is null)
		{
			foreach (var cell in S.Reach.Keys)
				Dither(cell, Ui.A(Ui.Blue, 0.38f), 5);
		}
		if (planning && S.Selected is not null)
		{
			foreach (var cell in S.Targets)
				Dither(cell, Ui.A(Ui.Gold, 0.30f), 5);
		}

		if (S.ShowIntents)
		{
			foreach (var unit in S.Fight.Units)
			{
				if (unit.Intent is null)
					continue;
				Ui.Alpha = S.IntentAlpha(unit.Id);
				var (path, strike) = S.Fight.IntentCells(unit);
				foreach (var cell in strike)
				{
					Dither(cell, Ui.Red, 3);
					Frame(cell, Ui.Red);
				}
				if (path.Count > 0)
					Dotted(unit.Cell, path[^1], Ui.Red, ring: true);
				Ui.Alpha = 1;
			}
		}

		foreach (var (cell, start) in S.StrikeFlashes)
		{
			var age = S.Clock.Now - start;
			if (age is < 0 or > 260)
				continue;
			R(Ui.LBX + cell.X * Ui.CS, Ui.LBY + cell.Y * Ui.CS, Ui.CS - 1, Ui.CS - 1, Ui.A(Ui.Red, 0.6f * (float)(1 - age / 260)));
		}

		if (planning && S.Preview is { } preview)
		{
			var pulse = Math.Sin(S.Clock.Now * 0.006) > 0 ? Ui.Gold : new Color("c98a10");
			foreach (var hit in preview.Hits)
				Frame(hit.Cell, pulse);
			if (preview.HeroTo is { } to)
			{
				Frame(to, Ui.Gold);
				Dotted(S.Fight.Hero, to, Ui.Gold, arrow: true);
			}
			foreach (var push in preview.Pushes)
				Dotted(push.From, push.To, Ui.Gold, arrow: true);
			foreach (var impact in preview.Impacts)
				Star((Centre(impact.Cell) + Centre(impact.Against)) / 2);
		}

		if (planning && S.Hovered is { } h && S.Fight.InBounds(h))
			Frame(h, Ui.A(Ui.Text, 0.35f));
	}

	/// <summary>A marching dotted line between two cells' centres, with an arrowhead or a ring at its end.</summary>
	void Dotted(Cell from, Cell to, Color col, bool arrow = false, bool ring = false)
	{
		var a = Centre(from);
		var b = Centre(to);
		var dir = (b - a).Normalized();
		var length = a.DistanceTo(b);
		for (float i = 6 + Crawl % 4; i < length - 5; i += 4)
		{
			var p = (a + dir * i).Round();
			R(p.X, p.Y, 2, 2, col);
		}
		var end = (b - dir * 3).Round();
		if (arrow)
		{
			var side = new Vector2(-dir.Y, dir.X);
			for (var k = 0; k < 4; k++)
			{
				var p = (end - dir * k + side * k).Round();
				var q = (end - dir * k - side * k).Round();
				R(p.X, p.Y, 2, 2, col);
				R(q.X, q.Y, 2, 2, col);
			}
		}
		if (ring)
		{
			R(b.X - 2, b.Y - 1, 1, 3, col);
			R(b.X + 2, b.Y - 1, 1, 3, col);
			R(b.X - 1, b.Y - 2, 3, 1, col);
			R(b.X - 1, b.Y + 2, 3, 1, col);
		}
	}

	void Star(Vector2 c)
	{
		c = c.Round();
		R(c.X, c.Y - 3, 1, 7, Ui.Gold);
		R(c.X - 3, c.Y, 7, 1, Ui.Gold);
		R(c.X - 2, c.Y - 2, 1, 1, Ui.Gold);
		R(c.X + 2, c.Y - 2, 1, 1, Ui.Gold);
		R(c.X - 2, c.Y + 2, 1, 1, Ui.Gold);
		R(c.X + 2, c.Y + 2, 1, 1, Ui.Gold);
	}

	void Rocks()
	{
		foreach (var rock in S.Fight.Rocks)
		{
			var px = Ui.LBX + rock.X * Ui.CS;
			var py = Ui.LBY + rock.Y * Ui.CS;
			R(px + 3, py + 5, 13, 12, new Color("0e0a14"));
			R(px + 3, py + 4, 13, 11, new Color("6e6874"));
			R(px + 3, py + 4, 13, 3, new Color("918a96"));
			R(px + 5, py + 3, 8, 1, new Color("918a96"));
			R(px + 3, py + 13, 13, 2, new Color("55505c"));
			R(px + 9, py + 7, 1, 4, new Color("55505c"));
		}
	}

	/// <summary>Braziers at the four corners: their flames flicker by noise and throw embers.</summary>
	void BrazierFires()
	{
		var t = S.Clock.Now;
		for (var i = 0; i < Braziers.Length; i++)
		{
			var (x, y) = Braziers[i];
			R(x, y + 3, 5, 9, new Color("0b0710"));
			R(x + 1, y + 4, 3, 8, new Color("4d4558"));
			R(x + 1, y + 4, 1, 8, new Color("6c6378"));
			R(x - 1, y + 2, 7, 2, new Color("7a5c2b"));
			R(x - 1, y + 2, 7, 1, new Color("c9a45c"));
			var hgt = 2 + (int)MathF.Round(Flick(i, t) * 3 + S.Heat * 2);
			for (var k = 0; k < hgt; k++)
			{
				var wdt = k == 0 ? 5 : k < hgt - 1 ? 3 : 1;
				var xo = MathF.Round(MathF.Sin((float)(t * 0.02) + k + i) * 0.6f);
				R(x + (5 - wdt) / 2 + xo, y + 1 - k, wdt, 1, k == 0 ? Ui.Ember : k < 2 ? Ui.Gold : new Color("fff2b0"));
			}
			if (!S.Clock.Frozen && Random.Shared.NextSingle() < 0.02f + S.Heat * 0.15f)
				S.Fx.EmberAt(x + 2.5f, y - hgt, 1, 1, t);
		}
	}

	// ---- Figurines, back to front: base (rim, golden back, facing notch), then the sprite ----

	void Figurines()
	{
		foreach (var u in S.AllViews().Where(v => !v.Gone).OrderBy(v => v.Y))
		{
			var cx = MathF.Round(Ui.LBX + (u.X + 0.5f) * Ui.CS + u.Ox / Ui.PX);
			var cy = MathF.Round(Ui.LBY + u.Y * Ui.CS + 15 + u.Oy / Ui.PX);
			var hov = S.HoveredUnit == u.Id && !u.Dead;
			if (u.Dis < 0.5f)
				Base(u, cx, cy, hov);
			var lift = (u.Lift > 0 ? 2 : 0) + (hov ? 1 : 0);
			var squash = u.Sq > 0.4f ? 1 : 0;
			var bob = u.Dead ? 0 : (int)Math.Floor((S.Clock.Now / 650 + u.Phase) % 2);
			Sprites.Draw(this, u.Kind, cx - 6, cy - 14 - lift + squash - bob, u.LookLeft,
				white: S.Clock.Now < u.FlashUntil, wob: u.Wob, dis: u.Dis, seed: u.Seed, clipY: cy + 1);
		}
	}

	void Base(UnitView u, float cx, float cy, bool hov)
	{
		var rim = u.IsHero ? new Color("c9a45c") : u.Inert ? new Color("7a5c3b") : new Color("8a2b33");
		Ellipse(cx, cy + 1, 7, 2, new Color("0b0710"));
		Ellipse(cx, cy, 7, 2, hov ? new Color("f3eadb") : rim);
		Ellipse(cx, cy, 6, 1, new Color("29232f"));
		if (u.IsHero || u.Dead)
			return;
		var unit = S.Fight.UnitById(u.Id);
		var lit = unit is not null && S.Planning && S.Fight.IsBehind(unit) && Math.Sin(S.Clock.Now * 0.008) > -0.3;
		var back = lit ? Ui.Gold : new Color("8a6a20");
		var notch = u.Inert ? new Color("e9d9c0") : Ui.Red;
		switch (u.Face)
		{
			case Direction.Right or Direction.Left:
				var b = u.Face == Direction.Right ? -1 : 1;
				for (var dy = -1; dy <= 1; dy++)
				{
					R(cx + b * 7, cy + dy, 1, 1, back);
					R(cx + b * 6, cy + dy, 1, 1, back);
				}
				R(cx - b * 8 - (b > 0 ? 1 : 0), cy - 1, 2, 2, notch);
				break;
			case Direction.Down:
				R(cx - 5, cy - 1, 11, 1, back);
				R(cx, cy - 2, 1, 1, back);
				R(cx - 1, cy + 2, 2, 2, notch);
				break;
			case Direction.Up:
				R(cx - 5, cy + 1, 11, 1, back);
				R(cx, cy + 2, 1, 1, back);
				R(cx - 7, cy - 2, 2, 1, notch);
				R(cx + 6, cy - 2, 2, 1, notch);
				break;
		}
	}

	void Ellipse(float cx, float cy, int rx, int ry, Color col)
	{
		for (var dy = -ry; dy <= ry; dy++)
		{
			var w = (int)Math.Floor(rx * Math.Sqrt(Math.Max(0, 1 - (double)(dy * dy) / (ry * ry))));
			R(cx - w, cy + dy, 2 * w + 1, 1, col);
		}
	}

	void Particles()
	{
		var now = S.Clock.Now;
		foreach (var p in S.Fx.Parts)
		{
			var age = (float)(now - p.T0);
			if (age < 0 || age > p.Life)
				continue;
			var k = age / (float)p.Life;
			if (p.Type == "ring")
			{
				var r = MathF.Round((10 + 130 * (1 - MathF.Pow(1 - k, 3))) / Ui.PX);
				for (var i = 0; i < 28; i++)
				{
					var a = i / 28f * Mathf.Tau;
					R(MathF.Round(p.X / Ui.PX + MathF.Cos(a) * r), MathF.Round(p.Y / Ui.PX + MathF.Sin(a) * r), 1, 1, p.Col);
				}
				continue;
			}
			var x = (p.X + p.Vx * age) / Ui.PX;
			var y = (p.Y + p.Vy * age + 0.5f * p.G * age * age) / Ui.PX;
			var col = p.Type == "dust" ? (k < 0.5f ? p.Col : new Color("8f86a3")) : p.Col;
			var size = k < 0.4f ? 2 : 1;
			R(MathF.Round(x), MathF.Round(y), size, size, col);
		}
	}

	void Embers()
	{
		var now = S.Clock.Now;
		foreach (var e in S.Fx.Embers)
		{
			var age = (float)(now - e.T0);
			var k = age / (float)e.Life;
			if (k is < 0 or > 1)
				continue;
			var x = e.X + e.Vx * age + MathF.Sin(age * 0.004f + e.Ph) * 1.5f;
			var y = e.Y + e.Vy * age;
			var col = k < 0.3f ? new Color("fff2b0") : k < 0.6f ? Ui.Gold : k < 0.85f ? Ui.Ember : new Color("8a2b33");
			R(MathF.Round(x), MathF.Round(y), 1, 1, col);
		}
	}
}
