using Arena.Core.Grid;
using Arena.Core.Fights;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

// One quiet jade surface, anchored marks and individual lifted faces. All model coordinates stay integral.
sealed partial class Stage : Node2D
{
	public FightScreen Screen { get; set; } = null!;
	FightScreen S => Screen;
	static readonly Color Gold = new("ffbc50"), Mint = new("6ef8c6"), Coral = new("ff7060"), Ice = new("ffefb0");
	readonly ColorRect[] blocks = new ColorRect[Ui.N * Ui.N];
	readonly ShaderMaterial jade = new();
	// Include the largest lateral shear plus a pixel of coverage at the smallest scale.
	const float Pad = 5;
	const float WallRoom = 16; // even the front wall plus the peak of a ripple
	static readonly StringName Motion = "motion", Rim = "rim", Flow = "flow";

	public override void _Ready()
	{
		TextureFilter = TextureFilterEnum.Nearest;
		jade.Shader = GD.Load<Shader>("res://shaders/jade.gdshader");
		// A continuous contact shadow closes the gaps even when the ink behind the floor flares.
		AddChild(new Polygon2D
		{
			Polygon = [AmberGrid.At(0, 0) + new Vector2(3, 3), AmberGrid.At(Ui.N, 0) + new Vector2(-3, 3),
				AmberGrid.At(Ui.N, Ui.N) + new Vector2(-3, -1), AmberGrid.At(0, Ui.N) + new Vector2(3, -1)],
			Color = new Color("090e1b"), Antialiased = true, ShowBehindParent = true,
		});
		for (int y = 0; y < Ui.N; y++)
		{
			for (int x = 0; x < Ui.N; x++)
			{
				var (a, b, d, e) = Surface(x, y);
				var block = new ColorRect
				{
					Material = jade, ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore,
					Size = new Vector2(Math.Max(b.X, e.X) - a.X + 2 * Pad, d.Y - a.Y + 2 * Pad + WallRoom),
				};
				AddChild(block);
				blocks[y * Ui.N + x] = block;
				block.SetInstanceShaderParameter("shape", new Vector4(b.X - a.X, e.X - d.X, d.X - a.X, d.Y - a.Y));
				block.SetInstanceShaderParameter("stone", new Vector4(a.X, a.Y, Depth(y), Ui.Hash(x, y, 13)));
			}
		}
		jade.SetShaderParameter("margin", Pad);
	}

	static float Depth(int row) => row == Ui.N - 1 ? 5.85f : 3.65f + .07f * row;

	// Leave room for the wall below each face without changing the picking plane.
	static (Vector2 A, Vector2 B, Vector2 D, Vector2 E) Surface(int x, int y)
	{
		var bottom = y == Ui.N - 1 ? 4 : Depth(y) + .75f;
		return (AmberGrid.At(x, y) + new Vector2(1.05f, .9f), AmberGrid.At(x + 1, y) + new Vector2(-1.05f, .9f),
			AmberGrid.At(x, y + 1) + new Vector2(1.05f, -bottom), AmberGrid.At(x + 1, y + 1) - new Vector2(1.05f, bottom));
	}

	public override void _Process(double delta)
	{
		jade.SetShaderParameter(Flow, (float)(S.Clock.Now * .00018));
		QueueRedraw();
	}

	public static Vector2 Foot(UnitView u) =>
		(Ui.CellCentre(u.X, u.Y) + new Vector2(u.Ox, 9 + u.Oy - u.Ride)).Round();
	Vector2 Centre(Cell c) => Ui.CellCentre(c.X, c.Y) - new Vector2(0, S.FloorHeight(c.X, c.Y));

	public override void _Draw()
	{
		var aiming = S.Selected != null || S.HoverSlot is not null && S.HoverTargets.Count > 0;
		var targets = S.Selected == null ? S.HoverTargets : S.Targets;
		for (int y = 0; y < Ui.N; y++) for (int x = 0; x < Ui.N; x++)
		{
			var c = new Cell(x, y);
			DrawTile(c, aiming, targets.Contains(c));
		}
		if (S.Planning)
		{
			var from = S.Fight.Hero;
			foreach (var step in S.HoverPath)
			{
				Vector2 a = Centre(from), b = Centre(step);
				DrawDashedLine(a.Lerp(b, .22f), b, Mint, 1.3f, 3.8f);
				from = step;
			}
			if (S.Aimed is { } hit && hit != S.Fight.Hero)
			{
				var a = Centre(S.Fight.Hero);
				var b = Centre(hit);
				var dir = (b - a).Normalized();
				for (float offset = 16; offset < a.DistanceTo(b) - 13; offset += 7)
				{
					var dot = a + dir * offset;
					var cell = AmberGrid.Hit(dot);
					if (S.DangerMap.ContainsKey(cell) && Math.Abs(dot.Y + dir.Y * 1.5f - Centre(cell).Y - 11) < 5)
						continue;
					DrawLine(dot, dot + dir * 3, Gold, 1.5f, true);
				}
			}
		}

		foreach (var cell in S.ShownRocks)
		{
			var sprite = Art.Sprite(S.ShownCrates.Contains(cell) ? "crate" : "rock");
			DrawTexture(sprite, (Centre(cell) - sprite.GetSize() / 2).Round());
		}
		DrawForecast();
		foreach (var u in S.AllViews())
		{
			if (u.Gone) continue;
			Vector2 p = Foot(u);
			DrawSetTransform(p, 0, new Vector2(1, .26f));
			DrawCircle(Vector2.Zero, 15f, new Color("040b17ac"), true, -1, true);
			if (u.IsHero || u.Id == S.AimedUnit)
				DrawArc(Vector2.Zero, 16, 0, Mathf.Tau, 32, u.IsHero ? Mint : Gold, 1.9f, true);
			DrawSetTransform(Vector2.Zero);
			if (u.IsHero || u.Inert || u.Dead || u.Dis >= 0.5f) continue;
			if (u.Prey)
				DrawArc(p - new Vector2(0, 8), 17, 0, Mathf.Tau, 32, Gold, 1.4f, true);
			if (u.Slowed)
				Glyphs.Draw(this, "kw_entrave", p.X - 19, p.Y - 5, Ice);
			var unit = S.Fight.UnitById(u.Id);
			var d = u.Face.Offset();
			var dir = new Vector2(d.X, d.Y);
			var mid = p - new Vector2(0, 10);
			var edge = new Vector2(dir.X * 20, dir.Y * 17);
			// The centre of the near edge belongs to the HP plate.
			var tip = mid + edge + (dir.Y > 0 ? new Vector2(18, -4) : Vector2.Zero);
			var bar = dir.Orthogonal() * 6;
			var back = unit != null && S.Fight.IsBehind(unit) ? Gold : new Color("bf8546");
			var rear = mid - edge + (dir.Y < 0 ? new Vector2(18, -4) : Vector2.Zero);
			if (dir.Y != 0)
				bar *= .65f;
			DrawLine(rear - bar, rear + bar, back, 2);
			if (unit?.Def.Has(Arena.Core.Content.Quirk.FrontGuard) == true)
				DrawLine(tip - bar, tip + bar, Ui.Blue, 3);
			DrawColoredPolygon([tip + dir * 3, tip - dir * 1.6f + dir.Orthogonal() * 3, tip - dir * 1.6f - dir.Orthogonal() * 3], new Color("ffba7d"));
		}
	}

	void Rect(Vector2 c, float w, float h, Color col) => DrawRect(new Rect2(c - new Vector2(w, h) * .5f, new Vector2(w, h)), col);
	void DrawTile(Cell c, bool aiming, bool target)
	{
		int x = c.X, y = c.Y;
		float h = S.FloorHeight(x, y);
		var (a, b, d, e) = Surface(x, y);
		var delta = new Vector2(0, h);
		var block = blocks[y * Ui.N + x];
		var hole = S.ShownHoles.Contains(c);
		block.Position = a - delta - Vector2.One * Pad;
		block.SetInstanceShaderParameter(Motion, new Vector3(h, S.Prism ? 1 : 0, hole ? 1 : 0));
		if (hole)
			return;

		var m = Ui.CellCentre(x, y) - delta;
		float hot = Mathf.Clamp(h / 7, 0, 1);
		var col = new Color((x + y) % 2 == 0 ? "073c36" : "093834");
		if (S.Planning && S.Selected is null && S.HoveredUnit is { } id && S.Fight.UnitById(id) is { IsObject: false } foe)
		{
			var facing = foe.Facing.Offset();
			var dot = (x - foe.Cell.X) * facing.X + (y - foe.Cell.Y) * facing.Y;
			if (dot < 0) col = col.Lerp(Gold, .14f);
			if (dot > 0 && foe.Def.Has(Arena.Core.Content.Quirk.FrontGuard)) col = col.Lerp(Ui.Blue, .2f);
		}
		float shade = MathF.Abs(x - 3) / 3f;
		col = col.Lerp(new Color("172330"), shade * .46f);
		bool walk = S.Reach.ContainsKey(c);
		bool danger = S.ShowDanger && S.DangerMap.ContainsKey(c);
		bool focus = S.Hovered == c && S.Planning;
		bool hero = c == S.Fight.Hero;
		bool preview = S.PreviewArea.Contains(c);
		if (walk && !aiming) col = col.Lerp(new Color("0e7065"), .29f);
		if (danger && (walk || hero)) col = col.Lerp(new Color("823237"), .29f);
		if (!aiming && S.HoverReach.Contains(c)) col = col.Lerp(new Color("a13d47"), .3f);
		if (target) col = col.Lerp(new Color("947033"), .48f);
		if (preview || S.StrikeFlashes.Any(p => p.Cell == c && S.Clock.Now - p.Start < 160)) col = col.Lerp(new Color("e77735"), .5f);
		if (focus) col = col.Lerp(target ? Gold : walk ? Mint : Ice, .17f);
		col = col.Lerp(new Color("f58235"), hot * .32f);
		var rim = focus ? (target ? Gold : walk ? Mint : Ice) : hero ? (danger ? Coral : Mint) : target ? Gold : Colors.Transparent;
		block.SelfModulate = col;
		block.SetInstanceShaderParameter(Rim, new Vector4(rim.R, rim.G, rim.B, rim.A));
		if (S.ShownCracks.Contains(c))
		{
			var offset = Ui.Hash(x, y, 23) * 5 + (walk ? 7 : 0);
			Vector2[] split = [a.Lerp(b, .29f + offset * .03f) - delta + Vector2.Down * 2,
				m + new Vector2(1 + offset, -6), m + new Vector2((walk ? -1 : -5) + offset, -1),
				d.Lerp(e, .64f + offset * .018f) - delta - Vector2.Down * 2];
			DrawPolyline(split, Ui.Ink, 3.4f, true);
			DrawPolyline(split, Ui.Ember, 1, true);
		}
		if (S.ShownRunes.Contains(c))
		{
			var r = new Vector2(10, 0);
			var u = new Vector2(0, 8);
			DrawPolyline([m - r, m - u, m + r, m + u, m - r], new Color("bb8aff"), 2, true);
		}
		if (S.Blast.Contains(c))
		{
			// A threatened cell needs its lower strip even when a blast covers the whole row.
			bool share = danger && !hero;
			DrawArc(share ? m + Vector2.Up * 3 : m, share ? 10 : 12, 0, Mathf.Tau, 32, Ui.Ember, 1.5f, true);
		}
		if (danger && !hero)
		{
			bool covered = S.Preview is not null && S.Aimed == new Cell(x, y + 1);
			var mark = m + (covered ? new Vector2(13, -11)
				: S.ShownCracks.Contains(c) ? new Vector2(-11, 10) : new Vector2(0, 11));
			bool urgent = walk || focus || target || S.Preview?.HeroTo == c || (!aiming && S.HoverReach.Contains(c));
			int n = S.DangerMap[c] >= 10 ? 3 : 2;
			for (int k = 0; k < n; k++)
			{
				var pt = mark + new Vector2((k - (n - 1) * .5f) * 4.5f, 0);
				DrawLine(pt + new Vector2(-1.6f, 1.9f), pt + new Vector2(1.6f, -1.9f), urgent ? Coral : new Color("db7770bb"), urgent ? 1.9f : 1.15f, true);
			}
		}
		if (!S.Planning) return;
		if (walk && !aiming)
		{
			DrawCircle(m, focus ? 4 : 2.6f, Mint, true, -1, true);
			if (focus) DrawArc(m, 7, 0, Mathf.Tau, 24, Mint, 1, true);
		}
		if (aiming && !target && S.RangeView.Any(v => v.Cell == c && v.Sight))
			DrawCircle(m, 1.55f, new Color("dda15a95"), true, -1, true);
		if (target)
		{
			float snap = S.Aimed == c ? 3f * (1 - Clock.Out((float)Math.Clamp((S.Clock.Real - S.AimAt) / FightScreen.AimMs, 0, 1))) : 0;
			var inset = 4 - snap;
			foreach (int k in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 })
			{
				var corner = j < 0 ? (k < 0 ? a : b) : (k < 0 ? d : e);
				var p = corner - delta - new Vector2(k, j) * inset;
				DrawPolyline([p - new Vector2(k * 5, 0), p, p - new Vector2(0, j * 5)], Ice, 1.5f, true);
			}
		}
	}

	void DrawForecast()
	{
		foreach (var group in S.ShownDelayed)
		{
			foreach (var cell in group)
			{
				var m = Centre(cell);
				for (int i = 0; i < 4; i++)
					Rect(m + new Vector2(12, 9).Rotated(i * Mathf.Pi / 2), 2, 2, Gold);
			}
			if (group.Count > 0)
			{
				var at = Centre(group[0]);
				Glyphs.Draw(this, "kw_differe", at.X - 15, at.Y - 5, Gold);
			}
		}
		if (!S.Press.Ok && S.Clock.Real - S.Press.At is >= 0 and < FightScreen.NopeMs)
		{
			var at = Centre(S.Press.Cell);
			DrawLine(at - new Vector2(5, 5), at + new Vector2(5, 5), Ui.Dim, 2);
			DrawLine(at - new Vector2(-5, 5), at + new Vector2(-5, 5), Ui.Dim, 2);
		}
		if (!S.Planning || S.Preview is not { } preview) return;
		foreach (var hit in preview.Hits)
			DrawArc(Centre(hit.Cell), 16, 0, Mathf.Tau, 48, Gold, 1.25f, true);
		foreach (var placed in preview.Placed)
			DrawArc(Centre(placed.Cell) + Vector2.Up * 2.5f, 9, 0, Mathf.Tau, 9, Ice, 1.7f, true);
		if (preview.HeroTo is { } landing)
			Arrow(S.Fight.Hero, landing);
		foreach (var push in preview.Pushes)
			Arrow(push.From, push.To);
		foreach (var impact in preview.Impacts)
		{
			var at = Centre(impact.Cell).Lerp(Centre(impact.Against), .5f);
			Rect(at, 3, 14, Gold);
			Rect(at, 14, 3, Gold);
			Rect(at, 5, 5, Ice);
		}
	}

	void Arrow(Cell from, Cell to)
	{
		if (from == to) return;
		Vector2 a = Centre(from), b = Centre(to);
		var dir = (b - a).Normalized();
		var side = dir.Orthogonal() * 5;
		var tip = b - dir * 7;
		DrawLine(a + dir * 11, tip, Ice, 1.5f, true);
		DrawColoredPolygon([tip, tip - dir * 8 + side, tip - dir * 8 - side], Gold);
	}
}
