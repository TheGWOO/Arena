using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The numbers that live on the projected board (docs/design/ambre-hud.md), drawn over the interface: each unit's HP
/// plate under its base and its order tag above its head, the danger on your cell, Base and Mult on the aimed cell,
/// each hit and each Mult stamp where they land, and the cast's total swelling over the chain before it crashes into
/// the enemies' HP bar.
/// </summary>
sealed partial class HudFx : Node2D
{
	public FightScreen Screen { get; set; } = null!;

	FightScreen S => Screen;

	/// <summary>How long a struck unit's HP plate takes to settle, in the fight's ms.</summary>
	const double PlateMs = 180;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		DrawSetTransform(S.ShakeNow + S.WorldShift);
		Plates();
		Danger();
		Signature();
		AimTags();
		Pops();
		DrawSetTransform(Vector2.Zero);
		Flames();
		Total();
	}

	/// <summary>
	/// The plates: HP under the base (white, gold for you), the order above the head (a red tag that pulses when that
	/// enemy would hit you if the turn ended now).
	/// </summary>
	void Plates()
	{
		var pulse = 0.55f + 0.45f * MathF.Sin((float)(S.Clock.Real * 0.012));
		foreach (var u in S.AllViews())
		{
			// Fallen into the void: its plate and tag go with it, wherever the slide left its view.
			if (u.Dead || u.Fell)
				continue;
			if (u.Inert)
			{
				Fuse(u);
				Destination(u);
				continue;
			}
			var foot = Stage.Foot(u) * Ui.PX;
			var x = foot.X;
			var y = foot.Y + 5;
			var hp = u.IsHero ? (long)MathF.Round(S.HeroHpShown) : (long)MathF.Round(u.Hpd);
			var text = Ui.Badge(hp);
			var w = Width(text) + 13;
			var loss = u.IsHero && S.ShowStandingRisk ? S.IncomingDamage : 0;
			var lossText = $"-{Ui.Badge(loss)}";
			var extra = loss > 0 ? Width(lossText) + 4 : 0;
			var left = MathF.Round(x - (w + extra) / 2);
			if (!u.IsHero && u.Face is Direction.Up or Direction.Down)
				left = MathF.Min(left, x + 11 - w);
			// Struck: the plate blanches and jumps 2 pixels, then settles (PlateMs). Hovered: a white rim; aimed: gold.
			var struck = (float)Math.Clamp((S.Clock.Now - u.PlateAt) / PlateMs, 0, 1);
			var blank = struck < 0.35f;
			y -= MathF.Round((1 - struck) * 2) * Ui.PX / 2;
			var mark = u.IsHero ? 0 : S.Fight.Scale.Stage;
			var lit = S.AimedUnit == u.Id;
			var face = blank ? Hud.Paper : lit ? Hud.Amber : S.HoveredUnit == u.Id ? Hud.Line
				: mark > 0 ? TitanSlab : Hud.Ink;
			var ink = blank || lit ? Hud.Ink : u.IsHero ? Hud.Amber : Hud.Paper;
			Hud.Stamp(this, left, y - 5, w + extra, 11, face, 2);
			Ui.Glyph(this, "heart", left + 2, y - 3, Hud.Hot);
			Ui.Write(this, text, left + 10, y, 10, ink, align: HorizontalAlignment.Left);
			if (loss > 0)
			{
				Hud.Stamp(this, left + w, y - 5, extra, 11, new Color("ac2037"));
				Ui.Write(this, lossText, left + w + extra / 2, y, 10, Hud.Paper);
			}
			Destination(u);
			if (u.IsHero || u.Order <= 0)
				continue;
			var centre = foot - Vector2.Down * 9;
			// A pivot at the same place gets a single dotted orientation until the sprite turns.
			if (S.ShowNext && S.Fight.UnitById(u.Id) is { } next && next.Cell == u.Tile && next.Facing != u.Face)
			{
				Dots(centre, Hud.Mint);
				Facing(centre, next.Facing, next.GuardReady);
			}
			else
				Facing(centre, u.Face, u.GuardReady);
			var threat = S.ShowStandingRisk && S.Strikers.Contains(u.Id);
			// Keep the order behind the figure, clear of the face and the leading weapon.
			var tx = x + (u.LookLeft ? 18 : -18);
			var ty = foot.Y - 24 - (threat ? MathF.Round(pulse) : 0);
			ThreatInk.Badge(this, u.Order, tx, ty);
			if (mark > 0)
				Chevrons(tx - 3, ty - 6, mark);
			// A gold crown matches the order and its beneficiaries in the initiative list.
			var supporter = S.Fight.UnitById(u.Id);
			if (supporter?.Def.AllySteps > 0)
			{
				var top = ty - 12 - Math.Min(mark, 3) * 3;
				Hud.Stamp(this, tx - 6, top - 1, 12, 6, Hud.Ink);
				Ui.R(this, tx - 5, top + 2, 10, 2, Hud.Amber);
				for (int dx = -5; dx <= 3; dx += 4)
					Ui.R(this, tx + dx, top, 2, 2, Hud.Amber);
			}
			else if (supporter?.Def.AllyRange > 0)
			{
				var top = ty - 12 - Math.Min(mark, 3) * 3;
				var sees = S.Fight.HasLineOfSight(supporter.Cell, S.Fight.Hero);
				Hud.Stamp(this, tx - 6, top - 1, 12, 6, Hud.Ink);
				Ui.R(this, tx - 5, top + 1, 10, 2, sees ? Hud.Amber : Hud.Quiet);
				if (sees)
				{
					Ui.R(this, tx - 3, top, 6, 4, Hud.Amber);
					Ui.R(this, tx - 1, top + 1, 2, 2, Hud.Ink);
				}
			}
		}
	}

	// Match the dotted landing with the badge on the solid, moving figure.
	void Destination(UnitView v)
	{
		if (!S.ShowNext || v.Gone)
			return;
		var unit = S.Fight.UnitById(v.Id);
		var final = v.IsHero ? S.Fight.Hero : unit?.Cell;
		if (final is not { } at || v.Tile == at || !S.CanDrawDestination(at))
			return;
		var centre = (Ui.CellCentre(at.X, at.Y) - new Vector2(0, S.FloorHeight(at.X, at.Y))).Round();
		Dots(centre, v.IsHero ? Hud.Amber : Hud.Mint);
		if (unit is { IsObject: false })
		{
			ThreatInk.Badge(this, unit.Order, centre.X, centre.Y - 3);
			Facing(centre, unit.Facing, unit.GuardReady);
		}
		else
			Ui.Glyph(this, v.IsHero ? "heart" : "turn", centre.X - 3, centre.Y - 4, v.IsHero ? Hud.Amber : Hud.Mint);
		S.DrewDestination(at, v.Id);
	}

	void Dots(Vector2 centre, Color colour)
	{
		for (var i = 0; i < 16; i++)
		{
			var p = (centre + new Vector2(15, 9) * Vector2.FromAngle(i * Mathf.Tau / 16)).Round();
			Ui.R(this, p.X - 2, p.Y - 2, 4, 4, Hud.Ink);
			Ui.R(this, p.X - 1, p.Y - 1, 2, 2, colour);
		}
	}

	// Stay inside the smallest projected tile. The vertical pair sits on the right rim,
	// leaving the figure's face, initiative tag and HP plate clear.
	void Facing(Vector2 centre, Direction facing, bool guard)
	{
		var step = facing.Offset();
		var dir = new Vector2(step.X, step.Y);
		var lateral = dir.Orthogonal();
		var anchor = centre + (step.Y == 0 ? new Vector2(0, 2) : new Vector2(16, 0));
		var radius = step.Y == 0 ? 15 : 12;
		var front = anchor + dir * radius;
		var rear = anchor - dir * radius;
		for (var offset = -2; offset <= 2; offset += 4)
		{
			var p = rear + lateral * offset;
			DrawLine(p - dir * 3, p + dir * 3, Hud.Ink, 4);
			DrawLine(p - dir * 2, p + dir * 2, Hud.Amber, 2);
		}
		// Keep a shaft visible on the narrow rim so the front reads as an arrow at 1×.
		DrawLine(front - dir * 7, front, Hud.Ink, 6);
		DrawColoredPolygon([front + dir * 6, front - dir * 4 + lateral * 5, front - dir * 4 - lateral * 5], Hud.Ink);
		DrawLine(front - dir * 6, front, Hud.Paper, 3);
		DrawColoredPolygon([front + dir * 4, front - dir * 2 + lateral * 4, front - dir * 2 - lateral * 4], Hud.Paper);
		if (guard)
		{
			var shield = front - dir * 7;
			Hud.Stamp(this, shield.X - 4, shield.Y - 4, 9, 9, Hud.Ink);
			Ui.Glyph(this, "shield", shield.X - 3, shield.Y - 3, Ui.Blue);
		}
	}

	static float Width(string text) => Hud.Display.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X;

	static readonly Color TitanSlab = new("5a1820");

	/// <summary>
	/// A titan's mark over its order tag: one red chevron per stage above the first, stacked upward from
	/// (<paramref name="x"/>, <paramref name="y"/>); past three, one chevron and the number.
	/// </summary>
	void Chevrons(float x, float y, int mark)
	{
		var shown = mark > 3 ? 1 : mark;
		for (var t = 0; t < shown; t++)
		{
			var yy = y - t * 3;
			for (var i = 0; i < 4; i++)
			{
				Ui.R(this, x + i, yy - i + 1, 1, 1, Ui.Ink);
				Ui.R(this, x + 6 - i, yy - i + 1, 1, 1, Ui.Ink);
				Ui.R(this, x + i, yy - i, 1, 1, Ui.Red);
				Ui.R(this, x + 6 - i, yy - i, 1, 1, Ui.Red);
			}
		}
		if (mark > 3)
			Ui.Write(this, mark.ToString(), x + 9, y - 2, 10, Ui.Red, outline: Ui.Ink, align: HorizontalAlignment.Left);
	}

	// Reserve the bottom lip for the action and any immediate cost in HP, separate from end-of-turn danger.
	void Signature()
	{
		var hint = S.AimHint();
		var loss = S.Preview?.SelfDamage ?? 0;
		// An angle describes the hit on this unit. Never print it on a neighbouring square.
		var first = S.Preview?.Hits.FirstOrDefault(h => h.Kind == HitKind.Spell);
		var figure = S.PreviewFigure;
		if (first is { Prey: true })
			figure = figure is null ? "Proie" : $"Proie · {figure}";
		if (figure is not null && first is not null && S.Fight.UnitById(first.UnitId) is { IsObject: false } target)
			figure = $"{target.Def.Name} · {figure}";
		if (hint is null && loss == 0 && figure is null)
			return;
		var cost = loss == 0 ? null : $"Explosion · −{loss} PV";
		var size = 11;
		float Measure(string? text) => text is null ? 0 : Hud.Detail.GetStringSize(text, fontSize: size).X + 14;
		float TotalWidth() => Measure(figure) + Measure(hint) + Measure(cost);
		while (size > 9 && TotalWidth() > 390)
			size--;
		var x = MathF.Round(350 - TotalWidth() / 2);
		Segment(figure, first is { Protection: not Protection.None } ? Ui.Blue : Hud.Amber, Hud.Ink);
		Segment(hint, Hud.Mint, Hud.Ink);
		Segment(cost, Ui.White, new Color("ac2037"));

		void Segment(string? text, Color ink, Color background)
		{
			if (text is null)
				return;
			var width = Measure(text);
			Hud.RoundBox(this, x, 342, width, 16, background);
			Hud.Caption(this, text, x + width / 2, 350, size, ink);
			x += width;
		}
	}

	/// <summary>While aiming: the spell's Base (teal) and the Mult its first hit will have (gold), small, on the aimed cell. Never the damage.</summary>
	void AimTags()
	{
		if (S.Preview is not { } p || S.Hovered is not { } cell || !S.ShowAimValues)
			return;
		if (S.Crossings.TryGetValue(cell, out var struck))
			cell = struck;
		if (p.ThroughRing is { } ray)
			cell = ray.Target;
		var centre = Ui.CellCentre(cell.X, cell.Y);
		var baseText = Ui.Badge(p.Base);
		var mult = $"×{Ui.Badge(p.FirstMult)}";
		var w = Width(baseText) + Width(mult) + 12;
		// Prefer the gap above the target. Keep units, rocks and all landing markers visible.
		var x = centre.X;
		var y = centre.Y - 31;
		var above = cell with { Y = cell.Y - 1 };
		if (!Clear(above, x, y))
		{
			var below = cell with { Y = cell.Y + 1 };
			if (Clear(below, x, centre.Y + 32))
				y = centre.Y + 32;
			else if (Clear(cell with { X = cell.X + 1 }, centre.X + 48, centre.Y))
				(x, y) = (centre.X + 48, centre.Y);
			else if (Clear(cell with { X = cell.X - 1 }, centre.X - 48, centre.Y))
				(x, y) = (centre.X - 48, centre.Y);
			else
			{
				// A crowded board can leave no unoccupied neighbour. Use the seam below the HP bar.
				(x, y) = (355, 39);
			}
		}
		Hud.Stamp(this, x - w / 2, y - 6, w, 13, Hud.Ink);
		Ui.Write(this, baseText, x - w / 2 + 4, y, 10, Hud.Mint, align: HorizontalAlignment.Left);
		Ui.Write(this, mult, x + w / 2 - 4, y, 10, Hud.Amber, align: HorizontalAlignment.Right);

		bool Clear(Arena.Core.Grid.Cell c, float cx, float cy)
		{
			if (!S.Fight.InBounds(c) || S.Fight.UnitAt(c) is not null || c == S.Fight.Hero
				|| c == p.HeroTo || c == p.ThroughRing?.Exit || S.ShownRocks.Contains(c) || S.Crossings.ContainsKey(c)
				|| S.Busy && S.AllViews().Any(v => !v.Gone && v.Tile == c)
				|| p.Pushes.Any(q => q.To == c) || p.Placed.Any(q => q.Cell == c))
				return false;
			// A second aim can coexist with the first hit and its rising labels.
			var tag = new Rect2(cx - w / 2, cy - 7, w, 15);
			if (S.TotalAt() is { Y: > 21 } total && tag.Intersects(new Rect2(total - new Vector2(58, 35), new Vector2(116, 61))))
				return false;
			return !S.Fx.Pops.Any(pop => S.Clock.Now < pop.T0 + pop.Life && pop.Bounds().Intersects(tag));
		}
	}

	/// <summary>Pulse the type over the exact sum. Intermediate counter values can read as damage.</summary>
	void Total()
	{
		if (S.TotalAt() is not { } at)
			return;
		var m = S.Meter;
		var fly = S.TotalFly;
		var pulse = 1 - (float)Math.Clamp((S.Clock.Now - m.Ft) / 240, 0, 1);
		var text = Ui.Number(m.Cast);
		var alpha = 1 - fly * 0.6f;
		var ink = Ui.A(Ui.Gold.Lerp(Ui.White, pulse), alpha);
		if (m.Home.Y == 21)
		{
			var size = 17 + (int)MathF.Round(pulse * 3);
			var caption = m.Label == "Record !" ? "Record !" : "Total";
			var width = Width(caption) + Hud.Display.GetStringSize(text, HorizontalAlignment.Left, -1, size).X + 18;
			var x = at.X - width / 2;
			Hud.Stamp(this, x, at.Y - 12, width, 24, Ui.A(Ui.Ink, alpha), 3);
			Ui.Write(this, caption, x + 6, at.Y, 10, Ui.A(Ui.Gold, alpha), align: HorizontalAlignment.Left);
			Ui.Write(this, text, x + width - 6, at.Y, size, ink, align: HorizontalAlignment.Right);
			return;
		}

		var scale = Math.Min(30, 20 + m.Chain * 2) + 8 * pulse;
		var height = (int)MathF.Round(Mathf.Lerp(scale, 14, fly));
		Ui.Write(this, text, at.X, at.Y, height, ink, Ui.A(Ui.Ink, alpha));
		if (fly > 0)
			return;
		var title = m.Label == "" ? "Total" : $"Total · {m.Label}";
		Ui.Write(this, title, at.X, at.Y - height / 2 - 8, 10, Ui.Gold, Ui.Ink);
		for (var i = 0; i < m.Chain && i < 12; i++)
			Ui.R(this, at.X - Math.Min(m.Chain, 12) * 4 + i * 8, at.Y + height / 2 + 2, 6, 3, i < 3 ? Ui.Gold : Ui.Ember);
	}

	/// <summary>A bomb's fuse: the enemy phases left before it explodes on its own, in an ember badge.</summary>
	void Fuse(UnitView u)
	{
		if (S.Fight.UnitById(u.Id) is not { Fuse: > 0 } bomb)
			return;
		var foot = Stage.Foot(u) * Ui.PX;
		var x = foot.X + 6;
		var y = foot.Y - 30;
		Ui.R(this, x, y - 5, 9, 10, Ui.Ember);
		Ui.Write(this, bomb.Fuse.ToString(), x + 5, y, 10, Ui.Ink);
	}

	/// <summary>The danger, in numbers, where it matters: on the hero's cell and on the hovered one.</summary>
	void Danger()
	{
		if (!(S.ShowDanger || S.ShowNext))
			return;
		var cells = new List<Arena.Core.Grid.Cell>();
		if (S.ShowDanger && S.Hovered is { } h && h != S.Fight.Hero && S.Selected is null)
			cells.Add(h);
		var landing = S.ShowNext && S.HoverPath.Count > 0 ? S.HoverPath[^1] : S.Preview?.HeroTo;
		if (landing is { } to && to != S.Fight.Hero)
			cells.Add(to);
		foreach (var c in cells)
		{
			var d = c == landing ? S.LandingDanger : S.DangerMap.GetValueOrDefault(c);
			if (d <= 0)
				continue;
			var text = $"-{Ui.Badge(d)}";
			var w = Hud.Display.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X + 2;
			// A swap still shows the outgoing enemy's initiative at top left while aiming.
			var centre = Ui.CellCentre(c.X, c.Y);
			var x = centre.X + 20 - w;
			var y = centre.Y - 18;
			Hud.Stamp(this, x, y, w, 10, new Color("ac2037"), 1);
			Ui.Write(this, text, x + 2, y + 5, 10, Ui.White, align: HorizontalAlignment.Left);
		}
	}

	void Pops()
	{
		var now = S.Clock.Now;
		foreach (var p in S.Fx.Pops)
		{
			var k = (float)((now - p.T0) / p.Life);
			if (k is < 0 or > 1)
				continue;
			var rise = p.Rise * (1 - MathF.Pow(1 - Math.Min(1, k * 1.6f), 3));
			var pop = Math.Max(0, 1 - k / 0.12f);
			var a = k > 0.7f ? 1 - (k - 0.7f) / 0.3f : 1;
			var size = p.Size + (int)MathF.Round((Effects.Pop.PeakSize(p.Size) - p.Size) * pop);
			var y = MathF.Round(p.Y - rise);
			if (p.Fly && k > 0.6f)
			{
				var fly = (k - 0.6f) / 0.4f;
				y = MathF.Round(Mathf.Lerp(y, 21, fly * fly));
				size = (int)MathF.Round(Mathf.Lerp(size, 12, fly));
			}
			if (p.Back is { } back)
			{
				var w = Hud.Display.GetStringSize(p.Text, HorizontalAlignment.Left, -1, size).X + 6;
				Ui.R(this, p.X - w / 2, y - size / 2 - 2, w, size + 3, Ui.A(Ui.Shade(back, 0.35f), a));
				Ui.R(this, p.X - w / 2, y - size / 2 - 2, w, 1, Ui.A(back, a));
				Ui.R(this, p.X - w / 2, y + size / 2, w, 1, Ui.A(back, a));
			}
			Ui.Write(this, p.Text, p.X, y, size, Ui.A(p.Color, a), Ui.A(Ui.Ink, a));
		}
	}

	void Flames()
	{
		var now = S.Clock.Now;
		foreach (var f in S.Fx.Flames)
		{
			var k = (float)((now - f.T0) / f.Life);
			if (k is < 0 or > 1)
				continue;
			var size = k < 0.4f ? 4 : 2;
			var x = MathF.Round((f.X + MathF.Sin((float)(now - f.T0) * 0.02f + f.X) * 2) / 2) * 2;
			var y = MathF.Round((f.Y + f.Vy * (float)(now - f.T0)) / 2) * 2;
			Ui.R(this, x, y, size, size, k < 0.2f ? new Color("fff2b0") : k < 0.45f ? Ui.Gold : k < 0.75f ? Ui.Ember : new Color("9a2a22"));
		}
	}
}
