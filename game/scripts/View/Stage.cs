using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

// One quiet jade surface, anchored marks and individual lifted faces. All model coordinates stay integral.
sealed partial class Stage : Node2D
{
	public FightScreen Screen { get; set; } = null!;
	FightScreen S => Screen;
	bool HeroExposed => S.ShowStandingRisk && S.IncomingDamage > 0;
	Color HeroRing => !S.ShowStandingRisk ? Ice : HeroExposed ? Coral : Mint;
	static readonly Color Gold = new("ffbc50"), Mint = new("6ef8c6"), Coral = new("ff7060"), Ice = new("ffefb0");
	readonly ColorRect[] blocks = new ColorRect[Ui.N * Ui.N];
	readonly ShaderMaterial jade = new();
	readonly ColorRect shade = new();
	Rect2I footprint;
	readonly float[] heights = new float[Ui.N * Ui.N];
	static readonly StringName Neighbours = "neighbours";
	// Include the largest lateral shear plus a pixel of coverage at the smallest scale.
	const float Pad = 6;
	const float Joint = 1.24f;
	const float Thickness = 9f; // projected from the same height on all seven rows
	const float Bed = -2 * Thickness; // a gap never shades a neighbouring wall, even during compression
	static readonly StringName Hatch = "hatch", Motion = "motion", Rim = "rim", Flow = "flow";

	public override void _Ready()
	{
		TextureFilter = TextureFilterEnum.Nearest;
		jade.Shader = GD.Load<Shader>("res://shaders/jade.gdshader");
		shade.Material = jade;
		shade.ShowBehindParent = true;
		shade.MouseFilter = Control.MouseFilterEnum.Ignore;
		AddChild(shade);
		shade.SetInstanceShaderParameter(Motion, new Vector4(0, 0, 0, -1));
		for (int y = 0; y < Ui.N; y++)
		{
			// Draw the far corners first. The camera sees the inside of a raised stone.
			for (int i = 0; i < Ui.N; i++)
			{
				int x = i % 2 == 0 ? i / 2 : Ui.N - 1 - i / 2;
				var (a, b, d, e) = Surface(x, y);
				var block = new ColorRect
				{
					Material = jade, ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore,
					Size = new Vector2(Math.Max(b.X, e.X) - a.X + 2 * Pad, d.Y - a.Y + 2 * Pad + Thickness),
				};
				AddChild(block);
				blocks[y * Ui.N + x] = block;
				block.SetInstanceShaderParameter("shape", new Vector4(b.X - a.X, e.X - d.X, d.X - a.X, d.Y - a.Y));
				block.SetInstanceShaderParameter("stone", new Vector4(a.X, a.Y, Thickness, Ui.Hash(x, y, 13)));
			}
		}
		jade.SetShaderParameter("margin", Pad);
		jade.SetShaderParameter("joint", Joint);
		jade.SetShaderParameter("centre", AmberGrid.At(Ui.N / 2f, 0).X);
	}

	// Small, uniform joints. The next row occludes the front of each solid.
	static (Vector2 A, Vector2 B, Vector2 D, Vector2 E) Surface(int x, int y)
	{
		var inset = new Vector2(.48f, Joint / 2);
		return (AmberGrid.At(x, y) + inset, AmberGrid.At(x + 1, y) + inset * new Vector2(-1, 1),
			AmberGrid.At(x, y + 1) + inset * new Vector2(1, -1), AmberGrid.At(x + 1, y + 1) - inset);
	}

	float Height(int x, int y) => x < 0 || y < 0 || x >= Ui.N || y >= Ui.N ? Bed : heights[y * Ui.N + x];

	public override void _Process(double delta)
	{
		jade.SetShaderParameter(Flow, (float)(S.Clock.Now * .00018));
		QueueRedraw();
	}

	public static Vector2 Foot(UnitView u) =>
		(Ui.CellCentre(u.X, u.Y) + new Vector2(u.Ox, 9 + u.Oy - u.Ride)).Round();
	// Keep the plate's anchor fixed while showing the contact just above it.
	public static Vector2 ContactPoint(UnitView u) => Foot(u) + Vector2.Up * (u.Inert ? 0 : 2);
	Vector2 Centre(Cell c) => Ui.CellCentre(c.X, c.Y) - new Vector2(0, S.FloorHeight(c.X, c.Y));

	// Keep the shadow under internal openings, but withdraw it with each lost outside edge.
	void SampleFloor()
	{
		int left = Ui.N, top = Ui.N, right = 0, bottom = 0;
		for (int y = 0; y < Ui.N; y++) for (int x = 0; x < Ui.N; x++)
		{
			bool gap = S.ShownHoles.Contains(new Cell(x, y));
			heights[y * Ui.N + x] = gap ? Bed : S.FloorHeight(x, y);
			if (gap) continue;
			left = Math.Min(left, x);
			top = Math.Min(top, y);
			right = Math.Max(right, x + 1);
			bottom = Math.Max(bottom, y + 1);
		}
		var bounds = new Rect2I(left, top, right - left, bottom - top);
		if (footprint == bounds) return;
		footprint = bounds;
		shade.Visible = left < right;
		if (left >= right) return;
		var far = AmberGrid.At(left, top);
		var near = AmberGrid.At(left, bottom);
		float backWidth = AmberGrid.At(right, top).X - far.X;
		float frontWidth = AmberGrid.At(right, bottom).X - near.X;
		shade.Position = new Vector2(near.X - 30, far.Y - 20);
		shade.Size = new Vector2(frontWidth + 60, near.Y - far.Y + 60);
		shade.SetInstanceShaderParameter("shape", new Vector4(backWidth, frontWidth, near.X - far.X, near.Y - far.Y));
	}

	public override void _Draw()
	{
		SampleFloor();
		var aiming = S.Selected != null || S.HoverSlot is not null && S.HoverTargets.Count > 0;
		var targets = S.Selected == null ? S.HoverTargets : S.Targets;
		var inspected = !aiming && S.ShowDanger && S.HoveredUnit is { } id && S.Fight.UnitById(id) is { IsObject: false } foe
			? foe : null;
		for (int y = 0; y < Ui.N; y++) for (int x = 0; x < Ui.N; x++)
		{
			var c = new Cell(x, y);
			DrawTile(c, aiming, targets.Contains(c), inspected);
		}
		if (S.Planning || S.ShowNext)
		{
			var from = S.Fight.Hero;
			foreach (var step in S.HoverPath)
			{
				Vector2 a = Centre(from), b = Centre(step);
				var dir = (b - a).Normalized();
				if (from.IsAdjacent(step))
					DrawDashedLine(a + dir * 8, b - dir * 8, Mint, 1.25f, 3.6f);
				else
				{
					DrawDashedLine(a + dir * 13, b - dir * 16, PassageInk, 2, 5);
					var tip = b - dir * 12;
					var side = dir.Orthogonal() * 4;
					DrawColoredPolygon([tip, tip - dir * 8 + side, tip - dir * 8 - side], PassageInk);
				}
				from = step;
			}
			foreach (var (exit, victim) in S.Crossings)
				Crossing(victim, exit);
			if (!aiming || (S.Selected ?? S.HoverSlot) is { } hand && S.Fight.Bar[hand].Id == S.Fight.Tableau.PassageSpell)
				foreach (var (cell, ray) in S.RingAngles)
					RingArrow(cell, ray.Entry);
			if (S.Aimed is { } hit && hit != S.Fight.Hero && !S.Crossings.ContainsKey(hit))
			{
				var a = Centre(S.Fight.Hero);
				var b = Centre(hit);
				var dir = (b - a).Normalized();
				DrawDashedLine(a + dir * 16, b - dir * 13, Gold, 1.5f, 3.5f);
			}
		}

		foreach (var cell in S.ShownRocks)
		{
			var sprite = Art.Sprite(S.ShownCrates.Contains(cell) ? "crate" : "rock");
			Contact(Centre(cell) + Vector2.Down * 10);
			DrawTexture(sprite, (Centre(cell) - sprite.GetSize() / 2).Round());
			if (S.ShownCrates.Contains(cell) && S.Run.IsDepotCrate(cell))
			{
				var centre = Centre(cell).Round();
				Discoveries.Seal(this, centre.X, centre.Y + 1, 3);
			}
		}
		DrawBlast();
		DrawForecast();
		foreach (var u in S.AllViews())
		{
			if (u.Gone) continue;
			Vector2 p = Foot(u);
			var beat = u.IsHero ? S.LaunchBeat : 0;
			Contact(ContactPoint(u), u.IsHero ? HeroRing.Lerp(Gold, beat) : u.Id == S.AimedUnit ? Gold : null);
			if (beat > 0)
				Launch(u, beat);
			if (u.IsHero || u.Inert || u.Dead || u.Dis >= 0.5f) continue;
			if (u.Prey)
				DrawArc(p - new Vector2(0, 8), 17, 0, Mathf.Tau, 32, Gold, 1.4f, true);
			if (u.Slowed)
				Glyphs.Draw(this, "kw_entrave", p.X - 19, p.Y - 5, Ice);
		}
	}

	void Rect(Vector2 c, float w, float h, Color col) => DrawRect(new Rect2(c - new Vector2(w, h) * .5f, new Vector2(w, h)), col);

	// A gold pressure mark opens out under the feet. Break it on the near side for the HP plate.
	void Launch(UnitView hero, float beat)
	{
		var radius = 16 + 7 * beat;
		DrawSetTransform(ContactPoint(hero), 0, new Vector2(1, .32f));
		DrawCircle(Vector2.Zero, radius, Ui.A(Gold, .23f * beat));
		DrawArc(Vector2.Zero, radius, -2.2f, .52f, 20, Ui.A(Ice, beat), 2, true);
		DrawArc(Vector2.Zero, radius, 2.6f, 3.9f, 14, Ui.A(Gold, beat), 2, true);
		DrawArc(Vector2.Zero, radius + 3, 3.35f, 4.8f, 12, Ui.A(Gold, .8f * beat), 1.4f, true);
		DrawSetTransform(Vector2.Zero);
		if (!S.HighGuard) return;
		var tip = FightScreen.GuardTip(hero);
		var r = beat * 6;
		DrawLine(tip - Vector2.Up * r, tip + Vector2.Up * r, Ui.A(Ice, beat), 1.5f);
		DrawLine(tip - Vector2.Right * r, tip + Vector2.Right * r, Ui.A(Gold, beat), 1.5f);
	}

	void Contact(Vector2 feet, Color? mark = null)
	{
		// The lamp is above left, as on the bevels. A short solid cut grounds the feet.
		DrawSetTransform(feet, 0, new Vector2(1, .28f));
		DrawCircle(new Vector2(3, 3), 15, new Color("03091780"), true, -1, true);
		DrawCircle(Vector2.Zero, 12, new Color("050c1ccb"), true, -1, true);
		if (mark is { } ink)
		{
			DrawArc(Vector2.Zero, 16, -.9f, .73f, 16, ink, 2, true);
			DrawArc(Vector2.Zero, 16, 2.45f, 4.2f, 16, ink, 2, true);
			DrawArc(Vector2.Zero, 19, 2.95f, 3.75f, 10, Ui.A(ink, .6f), 1.2f, true);
		}
		DrawSetTransform(Vector2.Zero);
	}

	void DrawTile(Cell c, bool aiming, bool target, Unit? inspected)
	{
		int x = c.X, y = c.Y;
		var block = blocks[y * Ui.N + x];
		float h = Height(x, y);
		block.Visible = h != Bed;
		if (h == Bed) return;
		var (a, b, d, e) = Surface(x, y);
		var delta = new Vector2(0, h);
		block.Position = a - delta - Vector2.One * Pad;
		block.SetInstanceShaderParameter(Motion, new Vector4(h, S.Prism ? 1 : 0, Height(x - 1, y - 1) - h, 0));
		block.SetInstanceShaderParameter(Neighbours, new Vector4(
			Height(x - 1, y) - h, Height(x + 1, y) - h, Height(x, y - 1) - h, Height(x, y + 1) - h));

		var m = Ui.CellCentre(x, y) - delta;
		float hot = Mathf.Clamp(h / 7, 0, 1);
		bool walk = S.Reach.ContainsKey(c);
		bool danger = S.ShowDanger && S.DangerMap.ContainsKey(c);
		bool focus = S.Hovered == c && (S.Planning || S.ShowNext && (aiming ? target : walk));
		bool hero = c == S.Fight.Hero;
		bool preview = S.PreviewArea.Contains(c);
		bool exit = S.Crossings.ContainsKey(c);
		bool rebound = S.Rebounds.Contains(c);
		// At rest the only question on the floor is whether a step is safe.
		// Inspecting one foe reveals its reach without the other attackers' fields.
		bool shade = inspected is not null
			? S.DangerOrders.TryGetValue(c, out var sources) && sources.Contains(inspected.Order)
			: danger && walk && !aiming;
		// Staying put has a cost too. Keep this mark paired with the loss at the hero's
		// feet even while hovering the hero, inspecting one attacker or choosing a spell.
		if (hero)
			shade = HeroExposed;
		if (S.Preview?.HeroTo == c)
			shade = S.LandingDanger > 0;
		var ground = shade ? Risk : Jade;
		var col = ground;
		bool ring = S.Fight.Tableau.PassageSpell is not null && S.Fight.Tableau.Passage is { } pair && (pair.A == c || pair.B == c);
		bool bracket = target && (exit || focus || S.Fight.UnitAt(c) is not null || hero || ring);
		if (aiming && !target && S.RangeView.Any(v => v.Cell == c && v.Sight))
			col = col.Lerp(Gold, .086f);
		col = col.Darkened(.14f * MathF.Abs(x - 3) / 3f);
		if (target) col = col.Lerp(exit || rebound ? Mint : new Color("b58933"), exit ? .16f : bracket ? .4f : .30f);
		if (S.Blast.Contains(c)) col = col.Lerp(new Color("db5c25"), .46f);
		if (preview || S.StrikeFlashes.Any(p => p.Cell == c && S.Clock.Now - p.Start < 160)) col = col.Lerp(new Color("e77735"), .5f);
		var hoverInk = exit || rebound ? Mint : target ? Gold : walk && !danger ? Mint : Ice;
		var rim = hero ? HeroRing : rebound ? Mint : focus ? hoverInk : bracket ? Gold : Colors.Transparent;
		if (focus) col = col.Lerp(rim, .2f);
		if (bracket && (hero || S.Fight.UnitAt(c) is not null))
			col = col.Lerp(ground, .68f);
		// A travelling highlight leaves the colour of the stone intact.
		col = col.Lerp(new Color("489786"), hot * .36f);
		block.SelfModulate = col;
		block.SetInstanceShaderParameter(Hatch, shade ? 1f : 0f);
		block.SetInstanceShaderParameter(Rim, new Vector4(rim.R, rim.G, rim.B, rim.A));
		if (S.ShownCracks.Contains(c))
			Crack(c, a - delta, b - delta, d - delta, e - delta);
		if (S.Fight.Tableau.Passage is { } passage && (passage.A == c || passage.B == c))
			PassageRing(m, S.Fight.PassageOpen, S.Preview?.ThroughRing is not null || !aiming && (S.Hovered == passage.A || S.Hovered == passage.B));
		if (S.ShownRunes.Contains(c))
		{
			var r = new Vector2(10, 0);
			var u = new Vector2(0, 8);
			DrawPolyline([m - r, m - u, m + r, m + u, m - r], new Color("bf9aff"), 1.6f, true);
		}
		if (!(S.Planning || S.ShowNext)) return;
		if (walk && !aiming && (S.Planning || focus))
			DrawCircle(m, focus ? 3.3f : 2.55f, danger ? Ice : Mint, true, -1, true);
		if (S.Locked && focus)
		{
			var top = (a + b) / 2 - delta;
			DrawPolyline([a - delta, b - delta, e - delta, d - delta, a - delta], Mint, 2, true);
			DrawPolyline([top + new Vector2(-4, 4), top + new Vector2(-1, 7), top + new Vector2(5, 1)], Mint, 2, true);
		}
		if (bracket)
		{
			float snap = S.Aimed == c ? 3f * (1 - Clock.Out((float)Math.Clamp((S.Clock.Real - S.AimAt) / FightScreen.AimMs, 0, 1))) : 0;
			var inset = 4 - snap;
			foreach (int k in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 })
			{
				var corner = j < 0 ? (k < 0 ? a : b) : (k < 0 ? d : e);
				var p = corner - delta - new Vector2(k, j) * inset;
				DrawPolyline([p - new Vector2(k * 5, 0), p, p - new Vector2(0, j * 5)], rebound ? Mint : Ice, rebound ? 2 : 1.5f, true);
			}
		}
	}

	static readonly Color Jade = new("103d42"), Risk = new("522739");
	static readonly Color PassageInk = new("67ddff");

	// Matching rims leave the walk dot and the danger hatching visible.
	void PassageRing(Vector2 centre, bool open, bool focused)
	{
		var ink = open ? focused ? Ice : PassageInk : Ui.Dim;
		var ring = new Vector2[25];
		for (int i = 0; i < ring.Length; i++)
			ring[i] = centre + Vector2.FromAngle(i * Mathf.Tau / 24) * new Vector2(13, 9);
		DrawPolyline(ring, Hud.Ink, 5, true);
		DrawPolyline(ring, ink, 2, true);
		foreach (var sign in new[] { -1, 1 })
		{
			var at = centre + Vector2.Right * (sign * 13);
			var h = Vector2.Up * 5;
			var w = Vector2.Right * 4;
			DrawColoredPolygon([at - h, at + w, at + h, at - w], ink);
		}
		if (!open)
			DrawLine(centre - new Vector2(10, -7), centre + new Vector2(10, -7), Coral, 2, true);
	}

	// Keep the centre clear even when the same crack changes from unreachable to walkable.
	void Crack(Cell cell, Vector2 a, Vector2 b, Vector2 d, Vector2 e)
	{
		float Noise(int seed) => Ui.Hash(cell.X, cell.Y, seed);
		bool right = Noise(3) > .5f;
		Vector2 Point(float x, float y) => a.Lerp(d, y).Lerp(b.Lerp(e, y), right ? 1 - x : x);
		float elbow = .32f + .28f * Noise(5);
		var bend = Point(.28f + .06f * Noise(13), elbow);
		Vector2[] cut = [
			Point(.1f + .44f * Noise(27), .05f), Point(.16f + .08f * Noise(8), elbow - .13f),
			bend, Point(.13f + .1f * Noise(11), elbow + .15f), Point(.12f + .44f * Noise(21), .95f)
		];
		var fissure = new Color("0d0b1c");
		var ember = new Color("ef8052");
		var branch = Point(.4f + .26f * Noise(15), .14f + .05f * Noise(17));
		DrawLine(bend, branch, fissure, 2, true);
		DrawLine(bend, bend.Lerp(branch, .65f), ember, .7f, true);
		DrawPolyline(cut, fissure, 3.2f, true);
		DrawPolyline(cut, ember, .95f, true);
	}

	// The perimeter follows the projected cells, so adjacent blasts share one footprint.
	void DrawBlast()
	{
		foreach (var cell in S.Blast)
		{
			int x = cell.X, y = cell.Y;
			var a = AmberGrid.At(x, y);
			var b = AmberGrid.At(x + 1, y);
			var d = AmberGrid.At(x, y + 1);
			var e = AmberGrid.At(x + 1, y + 1);
			if (!S.Blast.Contains(new Cell(x, y - 1))) DrawLine(a, b, Ui.Ember, 1.35f, true);
			if (!S.Blast.Contains(new Cell(x, y + 1))) DrawLine(d, e, Ui.Ember, 1.35f, true);
			if (!S.Blast.Contains(new Cell(x - 1, y))) DrawLine(a, d, Ui.Ember, 1.35f, true);
			if (!S.Blast.Contains(new Cell(x + 1, y))) DrawLine(b, e, Ui.Ember, 1.35f, true);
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
		if (S.Preview is not { } preview) return;
		foreach (var hit in preview.Hits)
			DrawArc(Centre(hit.Cell), 16, 0, Mathf.Tau, 48, Gold, 1.25f, true);
		foreach (var placed in preview.Placed)
			DrawArc(Centre(placed.Cell) + Vector2.Up * 2.5f, 9, 0, Mathf.Tau, 9, Ice, 1.7f, true);
		if (preview.ThroughRing is { } route)
		{
			var start = Centre(route.Exit);
			var end = Centre(route.Target);
			var direction = (end - start).Normalized();
			DrawDashedLine(start + direction * 10, end - direction * 13, PassageInk, 2, 4);
			RingArrow(route.Exit, route.Target);
		}
		if (preview.Ricochet is { } shot)
			Bounce(shot);
		if (preview.HeroTo is { } landing && !preview.Crossing)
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

	void RingArrow(Cell from, Cell to)
	{
		var dir = (Centre(to) - Centre(from)).Normalized();
		var tip = Centre(from) + dir * 13;
		var side = dir.Orthogonal() * 6;
		Vector2[] arrow = [tip - dir * 6 + side, tip, tip - dir * 6 - side];
		DrawPolyline(arrow, Hud.Ink, 5, true);
		DrawPolyline(arrow, PassageInk, 2.5f, true);
	}

	void Crossing(Cell victim, Cell exit)
	{
		var centre = Centre(exit);
		var dir = (centre - Centre(victim)).Normalized();
		var side = dir.Orthogonal() * 7;
		var ink = S.Aimed == exit ? Ice : Mint;
		for (int i = 0; i < 2; i++)
		{
			var tip = centre + dir * (i * 7);
			var baseAt = tip - dir * 6;
			Vector2[] chevron = [baseAt - side, tip, baseAt + side];
			DrawPolyline(chevron, Hud.Ink, 5, true);
			DrawPolyline(chevron, ink, 2.5f, true);
		}
	}

	// A curved mint leg distinguishes the secondary shot from a straight push or pull.
	void Bounce(Ricochet shot)
	{
		var a = Centre(shot.From);
		var b = Centre(shot.To);
		var mid = (a + b) / 2;
		var outward = (b - a).Normalized().Orthogonal();
		if (outward.Dot(mid - Centre(S.Fight.Hero)) < 0)
			outward = -outward;
		var turn = mid + outward * 29;
		Vector2 Point(float t) => a.Lerp(turn, t).Lerp(turn.Lerp(b, t), t);
		// Stop at the destination's ring even if the return crosses most of the board.
		var trim = Mathf.Min(.19f, 16 / a.DistanceTo(b));
		var path = new Vector2[9];
		for (var i = 0; i < path.Length; i++)
			path[i] = Point(Mathf.Lerp(trim, 1 - trim, i / 8f));
		var colour = shot.Missed ? Coral : Mint;
		DrawPolyline(path, Hud.Ink, 4, true);
		DrawPolyline(path, colour, 2, true);
		var direction = (path[^1] - path[^2]).Normalized();
		var side = direction.Orthogonal() * 4;
		var tail = path[^1] - direction * 10;
		DrawColoredPolygon([path[^1], tail - side, tail + side], colour);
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
