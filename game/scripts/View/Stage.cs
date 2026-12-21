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
	readonly ColorRect[] seams = new ColorRect[Ui.N * Ui.N];
	readonly Vector2[] corners = new Vector2[8];
	public override void _Ready()
	{
		Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/jade.gdshader") };
		var effect = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/seam.gdshader") };
		for (int i = 0; i < seams.Length; i++)
		{
			seams[i] = new ColorRect { Material = effect, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
			AddChild(seams[i]);
		}
	}
	public override void _Process(double delta)
	{
		((ShaderMaterial)Material).SetShaderParameter("flow", (float)(S.Clock.Now * .00018));
		QueueRedraw();
	}

	public static Vector2 Foot(UnitView u) =>
		(Ui.CellCentre(u.X, u.Y) + new Vector2(u.Ox, 10 + u.Oy - u.Ride)).Round();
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
					if (S.DangerMap.ContainsKey(cell) && Math.Abs(dot.Y - Centre(cell).Y - 13) < 5) continue;
					DrawLine(dot, dot + dir * 3, Gold, 1.5f);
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
			DrawCircle(Vector2.Zero, 15f, new Color("040b17ac"));
			if (u.IsHero || u.Id == S.AimedUnit)
				DrawArc(Vector2.Zero, 16, 0, Mathf.Tau, 32, u.IsHero ? Mint : Gold, 1.9f);
			DrawSetTransform(Vector2.Zero);
			if (u.IsHero || u.Inert || u.Dead || u.Dis >= 0.5f) continue;
			if (u.Prey)
				DrawArc(p - new Vector2(0, 8), 17, 0, Mathf.Tau, 24, Gold, 1.4f);
			if (u.Slowed)
				Glyphs.Draw(this, "kw_entrave", p.X - 19, p.Y - 5, Ice);
			var unit = S.Fight.UnitById(u.Id);
			var d = u.Face.Offset();
			var dir = new Vector2(d.X, d.Y);
			var mid = p - new Vector2(0, 10);
			var edge = new Vector2(dir.X * 20, dir.Y * 17);
			// The centre of the near edge belongs to the HP plate.
			var tip = mid + edge + (dir.Y > 0 ? new Vector2(19, -2) : Vector2.Zero);
			var bar = dir.Orthogonal() * 6;
			var back = unit != null && S.Fight.IsBehind(unit) ? Gold : new Color("bf8546");
			var rear = mid - edge + (dir.Y < 0 ? new Vector2(19, -2) : Vector2.Zero);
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
		var delta = new Vector2(0, h);
		var a = AmberGrid.At(x, y) - delta + new Vector2(.8f, .8f);
		var b = AmberGrid.At(x + 1, y) - delta + new Vector2(-.8f, .8f);
		var d = AmberGrid.At(x, y + 1) - delta + new Vector2(.8f, -.8f);
		var e = AmberGrid.At(x + 1, y + 1) - delta - new Vector2(.8f, .8f);
		float w = e.X - d.X;
		var m = (a + b + d + e) * .25f;
		float hot = Mathf.Clamp(h / 7, 0, 1);
		var seam = seams[y * Ui.N + x];
		seam.Visible = h > 2 && !S.ShownHoles.Contains(c) && S.Prism;
		if (S.ShownHoles.Contains(c))
		{
			DrawColoredPolygon([a, b, e, d], new Color("100b1dd9"));
			DrawLine(a, b, new Color("56203c"), 3);
			DrawLine(d, e, new Color("b96a58"), 1);
			return;
		}
		if (h > 0.5f)
		{
			seam.Position = d - new Vector2(w * .06f, 9 - h * .35f);
			seam.Size = new Vector2(w * 1.12f, 18);
			seam.Modulate = new Color(1, 1, 1, hot);
			Rect((d + e) * .5f + new Vector2(0, h * .5f), w, h + 1, new Color("100f22"));
			DrawLine(d + delta, e + delta, Ui.A(Gold, .88f * hot), 1);
			for (int k = 0; k < 4; k++)
			{
				float t = (float)(S.Clock.Now / 226 + k * .264 + x * .37 + y * .23) % 1;
				var dot = d.Lerp(e, Ui.Hash(x + y, k, 5)) + new Vector2(k - 1, -t * 16);
				Rect(dot, 1.6f, 2, Ui.A(k == 2 ? Mint : Ice, hot * (1 - t)));
			}
		}
		corners[0] = a + new Vector2(2, 0); corners[1] = b - new Vector2(2, 0);
		corners[2] = b + new Vector2(0, 2); corners[3] = e - new Vector2(0, 2);
		corners[4] = e - new Vector2(2, 0); corners[5] = d + new Vector2(2, 0);
		corners[6] = d - new Vector2(0, 2); corners[7] = a + new Vector2(0, 2);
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
		DrawColoredPolygon(corners, Ui.A(col, .94f));
		if (S.ShownCracks.Contains(c))
		{
			Vector2[] split = [a.Lerp(b, .32f), m + new Vector2(1, -5), m + new Vector2(-6, 1), d.Lerp(e, .67f)];
			DrawPolyline(split, Ui.Ink, 4);
			DrawPolyline(split, Ui.Ember, 1);
		}
		if (S.ShownRunes.Contains(c))
		{
			var r = new Vector2(10, 0);
			var u = new Vector2(0, 8);
			DrawPolyline([m - r, m - u, m + r, m + u, m - r], new Color("bb8aff"), 2);
		}
		if (S.Blast.Contains(c))
			DrawArc(m, 12, 0, Mathf.Tau, 16, Ui.Ember, 1.5f);
		var line = focus ? (target ? Gold : walk ? Mint : Ice) : hero ? (danger ? Coral : Mint) : target ? Gold : new Color("cd8a4966");
		for (int i = 0; i < 8; i++) DrawLine(corners[i], corners[(i + 1) % 8], line, focus || hero || target ? 1.4f : 1f);
		Rect(a - new Vector2(.7f, .7f), 2.3f, 2.3f, new Color("f4ac59c0"));
		if (danger && !hero)
		{
			bool covered = S.Preview is not null && S.Aimed == new Cell(x, y + 1);
			var mark = m + (covered ? new Vector2(13, -11) : new Vector2(0, 13));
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
			DrawCircle(m, 1.55f, new Color("dda15a95"));
		if (target)
		{
			float snap = S.Aimed == c ? 3f * (1 - Clock.Out((float)Math.Clamp((S.Clock.Real - S.AimAt) / FightScreen.AimMs, 0, 1))) : 0;
			var v = new Vector2(4 - snap, 4 - snap);
			foreach (int k in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 })
			{
				var p = m + new Vector2((w * .5f - v.X) * k, ((e.Y - a.Y) * .5f - v.Y) * j);
				DrawLine(p, p - new Vector2(k * 5, 0), Ice, 1.5f);
				DrawLine(p, p - new Vector2(0, j * 5), Ice, 1.5f);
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
			DrawArc(Centre(hit.Cell), 17, 0, Mathf.Tau, 32, Gold, 1.25f);
		foreach (var placed in preview.Placed)
			DrawArc(Centre(placed.Cell), 11, 0, Mathf.Tau, 8, Ice, 2);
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
		DrawLine(a + dir * 11, tip, Ice, 1.5f);
		DrawColoredPolygon([tip, tip - dir * 8 + side, tip - dir * 8 - side], Gold);
	}
}
