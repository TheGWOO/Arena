using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The pixel stage's ground, 320×180 shown ×2: the arena's floor and stone rim, the reading layer (reach, spell
/// targets, the cast's preview, intents), rocks, braziers and the figurines' bases. The figurines stand above it
/// (<see cref="Figurines"/>), particles above them (<see cref="StageFx"/>), the smoke below (shaders/swirl.gdshader).
/// It draws the screen's state; it decides nothing.
/// </summary>
sealed partial class Stage : Node2D
{
	static readonly (int X, int Y)[] Braziers =
	[
		(Ui.LBX - 8, Ui.LBY), (Ui.LBX + Ui.N * Ui.CS + 3, Ui.LBY),
		(Ui.LBX - 8, Ui.LBY + Ui.N * Ui.CS - 7), (Ui.LBX + Ui.N * Ui.CS + 3, Ui.LBY + Ui.N * Ui.CS - 7),
	];

	public FightScreen Screen { get; set; } = null!;

	FightScreen S => Screen;

	public static float Flick(int i, double t) => 0.5f + 0.25f * MathF.Sin((float)(t * 0.011) + i * 2.1f) + 0.25f * MathF.Sin((float)(t * 0.027) + i * 5.3f);

	public static IEnumerable<(int X, int Y)> BrazierSpots => Braziers;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		Floor();
		Runes();
		Delayed();
		Reading();
		FacingMarks();
		Rocks();
		BrazierFires();
		Bases();
	}

	float alpha = 1;

	void R(float x, float y, float w, float h, Color c) => Ui.R(this, x, y, w, h, alpha >= 1 ? c : Ui.A(c, alpha));

	void Floor()
	{
		const int cs = Ui.CS, bx = Ui.LBX, by = Ui.LBY, n = Ui.N;
		R(bx - 4, by - 3, cs * n + 7, cs * n + 7, new Color("0b0710"));
		R(bx - 3, by - 3, cs * n + 5, cs * n + 5, new Color("29232f"));
		R(bx - 3, by - 3, cs * n + 5, 1, new Color("4d4558"));
		R(bx - 1, by - 1, cs * n + 1, cs * n + 1, new Color("120c1a"));
		var holes = S.ShownHoles;
		for (var y = 0; y < n; y++)
		{
			for (var x = 0; x < n; x++)
			{
				if (holes.Contains(new Cell(x, y)))
					continue;
				var odd = (x + y) % 2 == 1;
				// A victory's breath lifts and lights each tile on its beat.
				var (lift, light) = S.TileBreath(x, y);
				var (sink, glow) = Pressed(x, y);
				var ty = by + y * cs - lift + sink;
				light *= glow;
				R(bx + x * cs, ty, cs - 1, cs - 1, Lit(odd ? new Color("38333f") : new Color("332e3a"), light));
				R(bx + x * cs, ty, cs - 1, 1, Lit(odd ? new Color("46404f") : new Color("413b4a"), light));
				if (Ui.Hash(x, y, 7) < 0.35f)
					R(bx + x * cs + 3 + MathF.Floor(Ui.Hash(x, y, 1) * 12), ty + 4 + MathF.Floor(Ui.Hash(x, y, 2) * 10), 2, 1, new Color("2d2934"));
				if (S.ShownCracks.Contains(new Cell(x, y)))
					Crack(bx + x * cs, ty, x, y);
			}
		}
		foreach (var h in holes)
			Hole(h, holes);
	}

	// ---- The board's new cells (docs/design/board.md): holes and cracks; crates stand with the rocks ----

	static readonly Color[] FarWall = [new("6a6176"), new("433b4e"), new("3a3344"), new("2b2533"), new("221d29"), new("17121e")];
	static readonly Color Deep = new("08050c"), DeepLow = new("1a1229"), Wisp = new("4a3168"), Void = new("05030a"),
		WallLit = new("2e2738"), WallDim = new("1d1726"), Joint = new("1d1824"), Course = new("17121e");

	/// <summary>
	/// A hole: no floor. The pit's far wall in courses of stone, lit from above, then the smoke the arena floats on,
	/// a slow violet wisp in the deep. Holes side by side make one pit, without joints.
	/// </summary>
	void Hole(Cell h, IReadOnlyCollection<Cell> holes)
	{
		const int w = Ui.CS + 1;
		var x0 = Ui.LBX + h.X * Ui.CS - 1;
		var y0 = Ui.LBY + h.Y * Ui.CS - 1;
		var left = holes.Contains(new Cell(h.X - 1, h.Y));
		var right = holes.Contains(new Cell(h.X + 1, h.Y));
		var up = holes.Contains(new Cell(h.X, h.Y - 1));
		var down = holes.Contains(new Cell(h.X, h.Y + 1));
		var xa = left ? x0 - 1 : x0;
		var xb = right ? x0 + w + 1 : x0 + w;
		var drift = (int)Math.Floor(S.Clock.Now / 900);
		for (var j = up ? -1 : 0; j < w + (down ? 1 : 0); j++)
		{
			var k = Math.Max(0, (j - 6f) / (w - 6));
			R(xa, y0 + j, xb - xa, 1, Deep.Lerp(DeepLow, k));
			for (var i = xa; i < xb; i++)
			{
				if ((i + j) % 2 == 0 && Ui.Hash(i + drift, y0 + j, 3) < 0.1f + 0.25f * k)
					R(i, y0 + j, 1, 1, Deep.Lerp(DeepLow, k).Lerp(Wisp, 0.45f));
			}
		}
		if (!up)
		{
			for (var j = 0; j < FarWall.Length; j++)
				R(xa, y0 + j, xb - xa, 1, FarWall[j]);
			R(xa, y0 + 3, xb - xa, 1, Joint);
			for (var i = xa; i < xb; i++)
			{
				if ((i - h.X * 5) % 7 == 0)
					R(i, y0 + 1, 1, 2, FarWall[3]);
				if ((i + 3 - h.X * 5) % 7 == 0)
					R(i, y0 + 4, 1, 1, Course);
			}
		}
		if (!left)
			R(x0, y0 + (up ? 0 : 1), 1, w - (up ? 0 : 1), Void);
		if (!right)
		{
			var top = up ? 0 : 1;
			R(x0 + w - 1, y0 + top, 1, Math.Max(0, 7 - top), WallLit);
			R(x0 + w - 1, y0 + 7, 1, w - 7, WallDim);
		}
		if (!down)
			R(xa, y0 + w - 1, xb - xa, 1, Void);
	}

	static readonly Color CrackDark = new("120c1a"), CrackLit = new("c9bfd6");

	/// <summary>A cracked tile: a split across it, its lip catching the light, pulsing: it goes next.</summary>
	void Crack(float x0, float y0, int x, int y)
	{
		var pulse = 0.55f + 0.45f * MathF.Sin((float)(S.Clock.Now * 0.008));
		// a zigzag from the top left to the bottom right, seeded by the cell
		var cy = 3 + (int)(Ui.Hash(x, y, 11) * 4);
		for (var i = 1; i < Ui.CS - 2; i++)
		{
			if (i % 3 == 0)
				cy += Ui.Hash(x + i, y, 12) < 0.5f ? 1 : -1;
			cy = Math.Clamp(cy + (i % 2), 2, Ui.CS - 4);
			R(x0 + i, y0 + cy, 1, 1, CrackDark);
			R(x0 + i, y0 + cy - 1, 1, 1, Ui.A(CrackLit, pulse));
		}
	}

	static Color Lit(Color c, float light) => light == 1 ? c : Ui.Shade(c, light);

	/// <summary>A tile clicked to be played sinks a pixel and lights up, then comes back (<see cref="FightScreen.PressMs"/>).</summary>
	(int Sink, float Glow) Pressed(int x, int y)
	{
		var press = S.Press;
		if (!press.Ok || press.Cell.X != x || press.Cell.Y != y)
			return (0, 1);
		var k = (S.Clock.Real - press.At) / FightScreen.PressMs;
		return k is < 0 or >= 1 ? (0, 1) : (k < 0.6 ? 1 : 0, 1 + 0.25f * (float)(1 - k));
	}

	/// <summary>A cell that could not be played: a grey cross that fades (<see cref="FightScreen.NopeMs"/>).</summary>
	void Refused()
	{
		var press = S.Press;
		var k = (S.Clock.Real - press.At) / FightScreen.NopeMs;
		if (press.Ok || k is < 0 or >= 1)
			return;
		var c = Centre(press.Cell);
		var col = Ui.A(Ui.Dim, (float)(1 - k));
		for (var i = -3; i <= 3; i++)
		{
			R(c.X + i, c.Y + i, 1, 1, col);
			R(c.X + i, c.Y - i, 1, 1, col);
		}
	}

	// ---- Reading: the centre for a step, corners for targets, bottom for danger, rim for the cast. ----

	int Crawl => (int)Math.Floor(S.Clock.Now / 140);

	static readonly Color Threat = new("ab273d"), Near = new("ff7060"), Far = new("c26569"), Walk = new("84cefe");

	// Each cell has an 18×18 face and a one-pixel joint. Centre is the meeting point of the four middle pixels.
	static Vector2 Centre(Cell c) => new(Ui.LBX + c.X * Ui.CS + Ui.CS / 2, Ui.LBY + c.Y * Ui.CS + Ui.CS / 2);

	// Reserve rows 14–16 for the slashes. Over the aimed unit use rows 2–4, clear of the Base and Mult.
	int SlashRow(Cell cell) =>
		S.Preview is { Spell.Base: > 0 } && S.Aimed is { } a && a.X == cell.X && a.Y == cell.Y + 1 ? 2 : 14;

	void Danger()
	{
		// Red wash for the hovered foe's reach. Keep every other foe's warning in view.
		var focus = S.Selected is null && S.HoverReach.Count > 0;
		if (focus)
		{
			foreach (var cell in S.HoverReach)
				R(Ui.LBX + cell.X * Ui.CS, Ui.LBY + cell.Y * Ui.CS, Ui.CS - 1, Ui.CS - 1, Ui.A(Ui.Red, 0.21f));
		}
		var slot = S.Selected ?? S.HoverSlot;
		var teleport = slot is { } i && S.Bar[i].Effect == Arena.Core.Content.SpellEffect.Teleport;
		var targets = S.Selected is null ? S.HoverTargets : S.Targets;
		foreach (var (cell, damage) in S.DangerMap)
		{
			if (cell == S.Fight.Hero)
			{
				// The figurine and its loss own this cell.
				Frame(cell, Ui.Red);
				continue;
			}
			var near = S.Reach.ContainsKey(cell) || S.Preview?.HeroTo == cell || teleport && targets.Contains(cell);
			var c = Centre(cell);
			if (near)
				R(c.X - 9, c.Y - 9, 18, 18, Ui.A(Threat, focus ? 0.16f : 0.32f));
			var y = Ui.LBY + cell.Y * Ui.CS + SlashRow(cell) + 2;
			var colour = near ? Near : Far;
			var count = damage >= 10 ? 3 : 2;
			var x = c.X - (count == 3 ? 5 : 3);
			for (var k = 0; k < count; k++)
			{
				for (var j = 0; j < 3; j++)
					R(x + k * 3 + j, y - j, near ? 2 : 1, 1, colour);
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

	/// <summary>A checker of single pixels: the grammar's dither, for an area.</summary>
	void Speckle(Cell cell, Color col)
	{
		var x0 = Ui.LBX + cell.X * Ui.CS;
		var y0 = Ui.LBY + cell.Y * Ui.CS;
		var top = SlashRow(cell) == 2 && S.DangerMap.ContainsKey(cell) ? 6 : 2;
		for (var j = top; j < Ui.CS - 5; j += 2)
		{
			for (var i = 2 + (j / 2 % 2); i < Ui.CS - 2; i += 2)
				R(x0 + i, y0 + j, 1, 1, col);
		}
	}

	/// <summary>Corner brackets: a cell that can be targeted.</summary>
	void Brackets(Cell cell, Color col, int arm)
	{
		var x0 = Ui.LBX + cell.X * Ui.CS + 1;
		var y0 = Ui.LBY + cell.Y * Ui.CS + 1;
		var e = Ui.CS - 4;
		R(x0, y0, arm, 1, col);
		R(x0, y0, 1, arm, col);
		R(x0 + e - arm + 1, y0, arm, 1, col);
		R(x0 + e, y0, 1, arm, col);
		R(x0, y0 + e, arm, 1, col);
		R(x0, y0 + e - arm + 1, 1, arm, col);
		R(x0 + e - arm + 1, y0 + e, arm, 1, col);
		R(x0 + e, y0 + e - arm + 1, 1, arm, col);
	}

	/// <summary>
	/// Walking shows the discs and the path, aiming the brackets and the area. Danger stays in both.
	/// </summary>
	void Reading()
	{
		var planning = S.Planning;
		var aiming = S.Selected is not null || S.HoverSlot is not null && S.HoverTargets.Count > 0;

		if (S.ShowDanger)
			Danger();

		if (planning && S.Selected is null && S.HoveredUnit is { } hid && S.Fight.UnitById(hid) is { IsObject: false } foe)
			HalfPlanes(foe);

		foreach (var cell in S.Blast)
			Speckle(cell, Ui.Ember);

		if (planning && !aiming)
		{
			// The same disc as a movement point, even when the cell is dangerous.
			foreach (var cell in S.Reach.Keys)
			{
				if (S.HoverPath.Count > 0 && cell == S.HoverPath[^1])
					continue;
				var c = Centre(cell);
				if (S.ShownDelayed.Count > 0 && S.ShownDelayed.Any(area => area.Count > 0 && area[0] == cell))
					c.X += 4;
				Token.Draw(this, Token.Shape.Disc, new Rect2(c.X - 3, c.Y - 3, 6, 6), Walk, shadow: 0);
			}
			var from = S.Fight.Hero;
			foreach (var step in S.HoverPath)
			{
				Dotted(from, step, Ui.Blue, arrow: step == S.HoverPath[^1]);
				from = step;
			}
			if (S.HoverPath.Count > 0)
				Frame(S.HoverPath[^1], Ui.Blue);
		}

		if (planning && aiming)
		{
			// Aiming: dim brackets where the spell reaches in sight, gold ones on what it can hit, bold on units.
			var targets = S.Selected is not null ? S.Targets : S.HoverTargets;
			var targetSet = targets.ToHashSet();
			// Taken in hand, the reach opens: the brackets grow from a dot to their arms (SelectMs).
			var open = S.Selected is null ? 1 : (float)Math.Clamp((S.Clock.Real - S.SelectAt) / FightScreen.SelectMs, 0, 1);
			int Arm(int full) => Math.Max(1, (int)MathF.Round(full * Clock.Out(open)));
			foreach (var (cell, sight) in S.RangeView)
			{
				if (sight && !targetSet.Contains(cell))
					Brackets(cell, Ui.A(Ui.Line2, 0.8f), Arm(2));
			}
			foreach (var cell in targets)
			{
				var unit = S.Fight.UnitAt(cell) is not null;
				Brackets(cell, Ui.A(Ui.Gold, unit ? 1 : 0.5f), Arm(unit ? 4 : 2));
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
			foreach (var cell in S.PreviewArea)
				Speckle(cell, Ui.A(Ui.Gold, 0.7f));
			foreach (var placed in preview.Placed)
			{
				Speckle(placed.Cell, Ui.Gold);
				Frame(placed.Cell, pulse);
			}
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

		if (planning && S.Hovered is { } h && S.Fight.InBounds(h) && S.Aimed is null)
			Frame(h, Ui.A(Ui.Text, 0.35f));
		if (planning && S.Aimed is { } aimed)
			Closing(aimed);
		Refused();
	}

	/// <summary>The aimed cell: gold brackets close on it from a few pixels out (<see cref="FightScreen.AimMs"/>).</summary>
	void Closing(Cell cell)
	{
		var k = (float)Math.Clamp((S.Clock.Real - S.AimAt) / FightScreen.AimMs, 0, 1);
		var spread = MathF.Round(3 * (1 - Clock.Out(k)));
		var x0 = Ui.LBX + cell.X * Ui.CS - spread;
		var y0 = Ui.LBY + cell.Y * Ui.CS - spread;
		var e = Ui.CS - 2 + 2 * spread;
		const int arm = 4;
		var col = Ui.Gold;
		R(x0, y0, arm, 1, col);
		R(x0, y0, 1, arm, col);
		R(x0 + e - arm, y0, arm, 1, col);
		R(x0 + e - 1, y0, 1, arm, col);
		R(x0, y0 + e - 1, arm, 1, col);
		R(x0, y0 + e - arm, 1, arm, col);
		R(x0 + e - arm, y0 + e - 1, arm, 1, col);
		R(x0 + e - 1, y0 + e - arm, 1, arm, col);
	}

	/// <summary>
	/// A hovered enemy's back half-plane in gold (hit from there: dos), and, behind a guard, its front half-plane in
	/// grey (hit from there: nothing).
	/// </summary>
	void HalfPlanes(Unit u)
	{
		var f = u.Facing.Offset();
		for (var y = 0; y < Ui.N; y++)
		{
			for (var x = 0; x < Ui.N; x++)
			{
				var dot = (x - u.Cell.X) * f.X + (y - u.Cell.Y) * f.Y;
				if (dot < 0)
					Speckle(new Cell(x, y), Ui.A(Ui.Gold, 0.35f));
				else if (dot > 0 && u.Def.Has(Arena.Core.Content.Quirk.FrontGuard))
					Speckle(new Cell(x, y), Ui.A(Ui.Line2, 0.5f));
			}
		}
	}

	/// <summary>
	/// Where each enemy looks, on its cell's edges: a gold bar on its back edge (lit when the hero stands behind it),
	/// a red chevron on its front edge, a steel bar there too when its front is guarded.
	/// </summary>
	void FacingMarks()
	{
		foreach (var u in S.AllViews().Where(v => !v.IsHero && !v.Inert && !v.Dead && v.Dis < 0.5f))
		{
			var unit = S.Fight.UnitById(u.Id);
			var lit = unit is not null && S.Planning && S.Fight.IsBehind(unit) && Math.Sin(S.Clock.Now * 0.008) > -0.3;
			var guard = unit?.Def.Has(Arena.Core.Content.Quirk.FrontGuard) == true;
			var x0 = MathF.Round(Ui.LBX + u.X * Ui.CS + u.Ox / Ui.PX);
			var y0 = MathF.Round(Ui.LBY + u.Y * Ui.CS + u.Oy / Ui.PX);
			const int cs = Ui.CS;
			var back = lit ? Ui.Gold : new Color("b8891c");
			var (fx, fy) = u.Face switch
			{
				Direction.Up => (0, -1),
				Direction.Down => (0, 1),
				Direction.Left => (-1, 0),
				_ => (1, 0),
			};
			// The back edge: a gold bar across the cell's side opposite the face.
			if (fx == 0)
				R(x0 + 3, fy > 0 ? y0 : y0 + cs - 3, cs - 7, 2, back);
			else
				R(fx > 0 ? x0 : x0 + cs - 3, y0 + 3, 2, cs - 7, back);
			// The front edge: a steel bar when guarded, and a red chevron pointing out.
			if (guard)
			{
				if (fx == 0)
					R(x0 + 3, fy > 0 ? y0 + cs - 3 : y0, cs - 7, 2, new Color("c8d0dc"));
				else
					R(fx > 0 ? x0 + cs - 3 : x0, y0 + 3, 2, cs - 7, new Color("c8d0dc"));
			}
			var tip = new Vector2(x0 + cs / 2 - 1 + fx * (cs / 2 + 1), y0 + cs / 2 - 1 + fy * (cs / 2 + 1));
			for (var k = 0; k < 3; k++)
			{
				var w = 2 * k + 1;
				if (fx == 0)
					R(tip.X - k, tip.Y - fy * k, w, 1, Ui.Red);
				else
					R(tip.X - fx * k, tip.Y - k, 1, w, Ui.Red);
			}
		}
	}

	/// <summary>A marching dotted line between two cells' centres, with an arrowhead or a ring at its end.</summary>
	void Dotted(Cell from, Cell to, Color col, bool arrow = false, bool ring = false)
	{
		var a = Centre(from) - Vector2.One;
		var b = Centre(to) - Vector2.One;
		var dir = (b - a).Normalized();
		var length = a.DistanceTo(b);
		for (float i = 6 + Crawl % 4; i < length - 5; i += 4)
		{
			var p = (a + dir * i).Round();
			var x = (int)p.X - Ui.LBX;
			var y = (int)p.Y - Ui.LBY;
			var cell = new Cell(x / Ui.CS, y / Ui.CS);
			if (S.DangerMap.ContainsKey(cell) && y % Ui.CS - SlashRow(cell) is >= -1 and <= 2)
				continue;
			R(p.X, p.Y, 2, 2, col);
		}
		if (arrow)
		{
			var side = new Vector2(-dir.Y, dir.X);
			for (var k = 0; k < 4; k++)
			{
				var p = (b - dir * k + side * k).Round();
				var q = (b - dir * k - side * k).Round();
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

	/// <summary>Rocks, and crates (rocks that break): one sprite each, a cell's size.</summary>
	void Rocks()
	{
		var rock = Art.Sprite("rock");
		var crate = Art.Sprite("crate");
		foreach (var cell in S.ShownRocks)
			DrawTexture(S.ShownCrates.Contains(cell) ? crate : rock, new Vector2(Ui.LBX + cell.X * Ui.CS, Ui.LBY + cell.Y * Ui.CS));
	}

	/// <summary>Runes: a teal diamond carved in the floor, pulsing slowly.</summary>
	void Runes()
	{
		var glow = 0.6f + 0.4f * MathF.Sin((float)(S.Clock.Now * 0.005));
		foreach (var cell in S.ShownRunes)
		{
			var c = Centre(cell) + Vector2.Up;
			var col = Ui.A(Ui.Teal, glow);
			for (var k = 0; k <= 5; k++)
			{
				R(c.X - k, c.Y - 5 + k, 1, 1, col);
				R(c.X + k, c.Y - 5 + k, 1, 1, col);
				R(c.X - k, c.Y + 5 - k, 1, 1, col);
				R(c.X + k, c.Y + 5 - k, 1, 1, col);
			}
			R(c.X - 1, c.Y - 1, 3, 3, col);
		}
	}

	/// <summary>Braziers at the four corners. The wind moves the tips, a chain raises the core and throws embers.</summary>
	void BrazierFires()
	{
		var t = S.Clock.Now;
		for (var i = 0; i < Braziers.Length; i++)
		{
			var (x, y) = Braziers[i];
			R(x - 1, y + 1, 7, 9, new Color("281727"));
			R(x, y + 2, 5, 7, new Color("562b36"));
			R(x, y + 2, 1, 7, new Color("98503c"));
			R(x - 2, y + 7, 9, 1, new Color("86483e"));
			R(x - 2, y + 2, 9, 2, new Color("773334"));
			R(x - 3, y, 11, 2, new Color("d06a38"));
			R(x - 3, y, 11, 1, new Color("ffad4e"));
			var height = 6 + (int)MathF.Round(Flick(i, t) * 2 + S.Heat * 3);
			var wind = (int)Math.Round(Math.Sin(t * 0.008 + i));
			for (var k = 0; k < height; k++)
			{
				var half = Math.Min(4, (height - k) / 2);
				var cx = x + 2 + (k > 3 ? wind : 0);
				R(cx - half, y - k - 1, 2 * half + 1, 1, Ui.Ember);
				if (half > 0)
					R(cx - half + 1, y - k - 1, 2 * half - 1, 1, Ui.Gold);
				if (k < 3)
					R(cx - 2 + k, y - k - 1, 5 - 2 * k, 1, new Color("fff1a7"));
			}
			R(x - 1 - wind, y - 5, 1, 3, Ui.Ember);
			R(x + 5 - wind, y - 4, 1, 2, Ui.Gold);
			if (!S.Clock.Frozen && Random.Shared.NextSingle() < 0.02f + S.Heat * 0.15f)
				S.Fx.EmberAt(x + 2.5f, y - height, 1, 1, t);
		}
	}

	// ---- The figurines' bases: a rim in the unit's colour, white when hovered ----

	/// <summary>Where a figurine's base sits on the stage, following its moves and nudges.</summary>
	public static Vector2 Foot(UnitView u) =>
		new(MathF.Round(Ui.LBX + (u.X + 0.5f) * Ui.CS + u.Ox / Ui.PX), MathF.Round(Ui.LBY + u.Y * Ui.CS + 15 + u.Oy / Ui.PX - u.Ride));

	void Bases()
	{
		foreach (var u in S.AllViews().Where(v => !v.Gone && v.Dis < 0.5f).OrderBy(v => v.Y))
		{
			var foot = Foot(u);
			Base(u, foot.X, foot.Y, S.HoveredUnit == u.Id && !u.Dead, S.AimedUnit == u.Id && !u.Dead);
		}
	}

	void Base(UnitView u, float cx, float cy, bool hov, bool aimed)
	{
		// A base is a token (the cards' Fx.Token): a disc in the unit's colour, white when hovered, gold when aimed at.
		var rim = u.IsHero ? new Color("0099db") : u.Inert ? new Color("733e39") : new Color("e43b44");
		var face = aimed ? new Color("feae34") : hov ? new Color("ead4aa") : rim;
		// A titan (an enemy of a later stage) stands on a wide iron drum under its disc, a pixel higher.
		var titan = !u.IsHero && !u.Inert && S.Fight.Scale.Stage > 0;
		if (titan && alpha >= 1)
		{
			Arena.Game.Fx.Token.Draw(this, Arena.Game.Fx.Token.Shape.Disc, new Rect2(cx - 9, cy - 1, 19, 7), Iron, shadow: 0.8f);
			for (var i = -6; i <= 6; i += 4)
				R(cx + i, cy + 3, 1, 1, Rivet);
			cy -= 2;
		}
		var at = new Rect2(cx - 7, cy - 2, 15, 6);
		if (alpha >= 1)
			Arena.Game.Fx.Token.Draw(this, Arena.Game.Fx.Token.Shape.Disc, at, face, shadow: 0.8f);
		else
			DrawTexture(Arena.Game.Fx.Token.Texture(Arena.Game.Fx.Token.Shape.Disc, new Vector2I(15, 6), face), at.Position, Ui.A(Colors.White, alpha));
		Ellipse(cx, cy, 5, 1, Ui.A(new Color("29232f"), 0.85f));
		if (u.Dead || alpha < 1)
			return;
		if (u.Prey)
			Sight(cx, cy);
		if (u.Slowed)
			Shackle(cx, cy);
	}

	static readonly Color Iron = new("3a4466"), Rivet = new("8b9bb4");

	/// <summary>
	/// The delayed strikes waiting for your next turn: their cells in a slow gold speckle, the bell's hourglass on the
	/// first. Yours, so gold, and still: an aimed area is brighter and crawls.
	/// </summary>
	void Delayed()
	{
		var pulse = 0.45f + 0.2f * MathF.Sin((float)S.Clock.Now * 0.004f);
		foreach (var cells in S.ShownDelayed)
		{
			alpha = pulse;
			foreach (var cell in cells)
				Speckle(cell, Ui.Gold);
			alpha = 1;
			if (cells.Count == 0)
				continue;
			var c = Centre(cells[0]);
			if (S.Reach.ContainsKey(cells[0]))
				c.X -= 4;
			c.Y += 1;
			Arena.Game.Fx.Glyphs.Draw(this, "kw_differe", c.X - 2, c.Y - 3, Ui.A(Ui.Ink, 0.8f));
			Arena.Game.Fx.Glyphs.Draw(this, "kw_differe", c.X - 3, c.Y - 4, Ui.Gold);
		}
	}

	/// <summary>The prey's mark: a hunter's sight, gold corner brackets around its base, breathing.</summary>
	void Sight(float cx, float cy)
	{
		var c = Ui.A(Ui.Gold, 0.7f + 0.3f * MathF.Sin((float)S.Clock.Now * 0.006f));
		foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
		{
			var x = cx + sx * 10;
			var y = cy + 1 + sy * 5;
			R(sx < 0 ? x : x - 2, y, 3, 1, c);
			R(x, sy < 0 ? y : y - 1, 1, 2, c);
		}
	}

	/// <summary>The shackle of a slowed unit: an iron chain on the left of its base, clear of its HP plate.</summary>
	void Shackle(float cx, float cy)
	{
		Arena.Game.Fx.Glyphs.Draw(this, "kw_entrave", cx - 13, cy + 1, Ui.Ink);
		Arena.Game.Fx.Glyphs.Draw(this, "kw_entrave", cx - 14, cy, Steel);
	}

	static readonly Color Steel = new("a3afc0");

	void Ellipse(float cx, float cy, int rx, int ry, Color col)
	{
		for (var dy = -ry; dy <= ry; dy++)
		{
			var w = (int)Math.Floor(rx * Math.Sqrt(Math.Max(0, 1 - (double)(dy * dy) / (ry * ry))));
			R(cx - w, cy + dy, 2 * w + 1, 1, col);
		}
	}
}
