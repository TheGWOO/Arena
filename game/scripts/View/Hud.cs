using Arena.Core.Fights;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The full-resolution layer: numbers over the board (HP plates, order badges, intent damage, pop-ups) and the
/// interface in its fixed homes (the cast's total, the hero, the spell bar, the enemies' queue). Icons and numbers
/// first; words only on hover (art direction, 3.4; foundations, « Show, don't tell »).
/// </summary>
sealed partial class Hud : Node2D
{
	public FightScreen Screen { get; set; } = null!;

	FightScreen S => Screen;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		var shake = S.ShakeNow * Layout.Scale;
		DrawSetTransform(shake);
		Plates();
		Intents();
		PreviewFigures();
		Pops();
		DrawSetTransform(Vector2.Zero);

		Progress();
		Bar();
		Total();
		Hero();
		Spells();
		Queue();
		EndTurn();
		Tooltip();
		Toast();
		Edge();
	}

	// ---- Over the board ----

	void Plates()
	{
		foreach (var v in S.AllViews())
		{
			if (v.IsHero || v.Dead)
				continue;
			var c = Layout.ToScreen(Layout.BaseCentre(v.Pos) + v.Nudge) + new Vector2(0, 26);
			var text = PixelFont.Number((long)MathF.Round(v.HpShown));
			var w = PixelFont.Width(text, 2) + 12;
			DrawRect(new Rect2(c.X - w / 2 + 2, c.Y - 6, w, 18), new Color(0, 0, 0, 0.5f));
			DrawRect(new Rect2(c.X - w / 2, c.Y - 9, w, 18), Palette.Ink);
			DrawRect(new Rect2(c.X - w / 2, c.Y - 9, w, 2), Palette.Line2);
			PixelFont.Draw(this, text, c + new Vector2(0, 1), 2, Palette.Text);
			if (v.Order > 0 && !S.Busy)
			{
				var b = new Rect2(c.X - w / 2 - 20, c.Y - 9, 18, 18);
				DrawRect(b, Palette.Text);
				DrawRect(new Rect2(b.Position.X, b.End.Y - 2, 18, 2), Palette.Dim);
				PixelFont.Draw(this, v.Order.ToString(), b.GetCenter(), 2, Palette.Ink);
			}
		}
	}

	void Intents()
	{
		if (S.Busy || S.Fight.Status != FightStatus.Playing)
			return;
		foreach (var unit in S.Fight.Units)
		{
			if (unit.Intent is not { } intent)
				continue;
			var (_, strike) = S.Fight.IntentCells(unit);
			if (strike.Count == 0)
				continue;
			var alpha = S.HoveredEnemy is { } h && h != unit.Id ? 0.25f : 1f;
			var at = Layout.ToScreen(Layout.CellOrigin(Layout.V(strike[0]))) + new Vector2(22, 22);
			PixelFont.Draw(this, intent.Damage.ToString(), at, 3, Palette.Alpha(Palette.Red, alpha), PixelFont.Align.Left, Palette.Alpha(Palette.Ink, alpha));
		}
	}

	void PreviewFigures()
	{
		if (S.Busy || S.Preview is not { } preview)
			return;
		var bob = MathF.Round(MathF.Sin((float)S.Clock.Real * 0.006f) * 3);
		foreach (var hit in preview.Hits)
		{
			var at = Layout.ScreenCentre(Layout.V(hit.Cell)) + new Vector2(0, -64 + bob);
			if (hit.Blocked)
				Sprites.DrawGlyph(this, "guard", at, 5, Palette.Dim, Palette.Ink);
			else if (hit.Figures.Contains(Figure.Dos))
				Sprites.DrawGlyph(this, "dos", at, 5, Palette.Gold, Palette.Ink);
		}
		foreach (var impact in preview.Impacts)
		{
			var a = Layout.ScreenCentre(Layout.V(impact.Cell));
			var b = Layout.ScreenCentre(Layout.V(impact.Against));
			Sprites.DrawGlyph(this, "mur", (a + b) / 2 + new Vector2(0, -44 + bob), 5, Palette.Gold, Palette.Ink);
		}
	}

	void Pops()
	{
		var now = S.Clock.Now;
		foreach (var p in S.Fx.Pops)
		{
			var age = (float)(now - p.Start);
			if (age < 0 || age > p.Life)
				continue;
			var k = age / (float)p.Life;
			var scale = age < 110 ? 0.4f + 0.6f * Clock.OutBack(age / 110) : 1;
			var y = p.At.Y - p.Rise * Clock.Out(Math.Min(1, age / 400));
			var alpha = k > 0.72f ? (1 - k) / 0.28f : 1;
			var size = p.Size * scale;
			if (p.Glyph is { } glyph)
				Sprites.DrawGlyph(this, glyph, new Vector2(p.At.X, y), size, Palette.Alpha(p.Color, alpha), Palette.Alpha(Palette.Ink, alpha));
			else
				PixelFont.Draw(this, p.Text!, new Vector2(p.At.X, y), size, Palette.Alpha(p.Color, alpha), outline: Palette.Alpha(Palette.Ink, alpha));
		}
	}

	// ---- The interface ----

	void Progress()
	{
		for (var i = 0; i < S.TableauCount; i++)
		{
			var r = new Rect2(64 + i * 34, 64, 24, 24);
			var color = i < S.TableauIndex ? Palette.GoldDim : i == S.TableauIndex ? Palette.Gold : Palette.Line;
			DrawRect(r, color);
			if (i == S.TableauIndex)
				DrawRect(new Rect2(r.Position.X, r.End.Y + 4, r.Size.X, 3), Palette.Gold);
		}
	}

	void Bar()
	{
		var total = S.AllViews().Where(v => !v.IsHero && !v.Dead).Sum(v => v.HpShown);
		var start = Math.Max(1, S.Fight.StartTotalHp);
		var width = 520f;
		var x = 960 - width / 2;
		DrawRect(new Rect2(x, 112, width, 10), Palette.Ink);
		DrawRect(new Rect2(x, 112, width * Math.Clamp(total / start, 0, 1), 10), Palette.Red);
		DrawRect(new Rect2(x, 112, width, 2), Palette.Line2);
		PixelFont.Draw(this, PixelFont.Number((long)MathF.Round(total)), new Vector2(960, 78), 5, Palette.Text, shadow: new Color(0, 0, 0, 0.55f));
	}

	void Total()
	{
		var box = Layout.TotalBox;
		var m = S.Meter;
		var hot = m.Active ? 1 : 0;
		var bump = (float)Math.Max(0, 1 - (S.Clock.Now - m.BumpAt) / 160);
		Slab(box, hot > 0 ? Palette.Shade(Palette.Ember, 0.25f) : Palette.Panel, hot > 0 ? Palette.Ember : Palette.Line, floating: hot > 0);
		string text;
		Color color;
		if (m.Shown > 0 || m.Active)
		{
			text = PixelFont.Number((long)MathF.Round(m.Shown));
			color = m.Stamped ? Palette.Text : Palette.Gold;
		}
		else
		{
			text = S.Selected is not null ? "?" : "";
			color = Palette.Line2;
		}
		var k = text.Length switch { <= 3 => 14f, 4 => 12f, 5 => 10f, _ => 8f } + bump * 2;
		PixelFont.Draw(this, text, box.GetCenter() + new Vector2(0, 4), k, color, shadow: new Color(0, 0, 0, 0.6f));

		// Base × Mult: the spell's Base and its first Mult before the cast, the chain's Mult as it climbs.
		var showBase = m.Active ? m.Base : S.Preview?.Base;
		var showMult = m.Active ? m.Mult : S.Preview?.FirstMult;
		ValueBox(Layout.BaseBox, Palette.Teal, showBase);
		ValueBox(Layout.MultBox, Palette.Gold, showMult);
		PixelFont.Draw(this, "×", new Vector2(274, Layout.BaseBox.GetCenter().Y), 4, Palette.Dim);
	}

	void ValueBox(Rect2 r, Color tint, long? value)
	{
		Slab(r, value is null ? Palette.Panel : Palette.Shade(tint, 0.32f), value is null ? Palette.Line : tint);
		if (value is { } v)
			PixelFont.Draw(this, PixelFont.Number(v), r.GetCenter() + new Vector2(0, -2), 6, Palette.Text, shadow: new Color(0, 0, 0, 0.5f));
	}

	void Hero()
	{
		var r = Layout.HeroBox;
		var f = S.Fight;
		var hp = S.HeroHpShown;
		Sprites.DrawGlyph(this, "heart", new Vector2(r.Position.X + 22, r.Position.Y + 30), 5, Palette.Text, Palette.Ink);
		var bar = new Rect2(r.Position.X + 56, r.Position.Y + 14, r.Size.X - 56, 32);
		DrawRect(bar, Palette.Ink);
		DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * Math.Clamp(hp / f.MaxHp, 0, 1), bar.Size.Y)), Palette.Text);
		DrawRect(new Rect2(bar.Position.X, bar.End.Y - 4, bar.Size.X, 4), new Color(0, 0, 0, 0.25f));
		PixelFont.Draw(this, ((int)MathF.Round(hp)).ToString(), bar.GetCenter(), 3, Palette.Ink);

		// AP in gold, MP in blue: one pip each; the AP a selected spell would spend blink.
		var cost = S.Selected is { } slot ? f.Bar[slot].Cost : 0;
		var blink = Math.Sin(S.Clock.Real * 0.012) > 0;
		for (var i = 0; i < f.HeroDef.ActionPoints; i++)
		{
			var have = i < f.ActionPoints;
			var spending = have && i >= f.ActionPoints - cost;
			var p = new Rect2(r.Position.X + i * 56, r.Position.Y + 76, 44, 44);
			Slab(p, have ? (spending && blink ? Palette.Shade(Palette.Gold, 0.5f) : Palette.Gold) : Palette.Panel, have ? Palette.Shade(Palette.Gold, 0.6f) : Palette.Line, shadow: false);
		}
		for (var i = 0; i < f.HeroDef.MovementPoints; i++)
		{
			var have = i < f.MovementPoints;
			var p = new Rect2(r.Position.X + i * 56, r.Position.Y + 136, 44, 30);
			Slab(p, have ? Palette.Blue : Palette.Panel, have ? Palette.Shade(Palette.Blue, 0.6f) : Palette.Line, shadow: false);
		}
		Sprites.DrawGlyph(this, "turn", new Vector2(r.Position.X + 22, r.Position.Y + 214), 4, Palette.Dim);
		PixelFont.Draw(this, f.Turn.ToString(), new Vector2(r.Position.X + 56, r.Position.Y + 214), 5, Palette.Dim, PixelFont.Align.Left);
	}

	void Spells()
	{
		var f = S.Fight;
		for (var i = 0; i < f.Bar.Count; i++)
		{
			var spell = f.Bar[i];
			var r = Layout.SpellSlab(i);
			var selected = S.Selected == i;
			var usable = f.CanCast(i) && !S.Busy;
			var hovered = S.HoveredSlot == i;
			var lift = selected ? -10 : hovered && usable ? -4 : 0;
			r.Position += new Vector2(selected ? -16 : 0, lift);
			var fill = selected ? Palette.Shade(Palette.Gold, 0.3f) : usable ? Palette.Panel2 : Palette.Panel;
			Slab(r, fill, selected ? Palette.Gold : usable ? Palette.Line2 : Palette.Line, floating: selected);
			var icon = Sprites.Icon(spell.Id);
			var iconRect = new Rect2(r.Position + new Vector2(22, 14), new Vector2(72, 72));
			DrawTextureRect(icon, iconRect, false, usable || selected ? Colors.White : new Color(1, 1, 1, 0.25f));
			for (var p = 0; p < spell.Cost; p++)
			{
				var pip = new Rect2(r.End.X - 36 - p * 30, r.Position.Y + 34, 22, 22);
				var afford = spell.Cost <= f.ActionPoints;
				DrawRect(pip, f.IsUsed(i) ? Palette.Line : afford ? Palette.Gold : Palette.Shade(Palette.Red, 0.7f));
			}
			PixelFont.Draw(this, (i + 1).ToString(), r.Position + new Vector2(124, 50), 2, Palette.Line2);
		}
	}

	void Queue()
	{
		var r = Layout.QueueBox;
		var enemies = S.Fight.Units.Where(u => u.Intent is not null).OrderBy(u => u.Order).ToList();
		if (S.Busy || enemies.Count == 0 || S.Fight.Status != FightStatus.Playing)
			return;
		Slab(r, Palette.Panel, Palette.Line);
		var y = r.Position.Y + 36;
		foreach (var u in enemies.Take(4))
		{
			var badge = new Rect2(r.Position.X + 20, y - 12, 24, 24);
			DrawRect(badge, Palette.Text);
			PixelFont.Draw(this, u.Order.ToString(), badge.GetCenter(), 2, Palette.Ink);
			var tex = Sprites.Figurine(u.Def.Id);
			DrawTextureRect(tex, new Rect2(r.Position.X + 60, y - 24, 36, 48), false);
			PixelFont.Draw(this, u.Intent!.Damage.ToString(), new Vector2(r.Position.X + 130, y), 3, Palette.Red, PixelFont.Align.Left);
			y += 52;
		}
		// What will reach the hero if the turn ends now.
		var incoming = S.IncomingDamage;
		var at = new Vector2(r.End.X - 40, r.End.Y - 40);
		Sprites.DrawGlyph(this, "heart", at - new Vector2(70, 0), 4, incoming > 0 ? Palette.Red : Palette.Line2, Palette.Ink);
		PixelFont.Draw(this, incoming > 0 ? $"-{incoming}" : "0", at, 4, incoming > 0 ? Palette.Red : Palette.Line2, PixelFont.Align.Right);
	}

	void EndTurn()
	{
		var r = Layout.EndTurn;
		var hovered = S.HoveredEndTurn && !S.Busy;
		if (hovered)
			r.Position += new Vector2(0, -4);
		Slab(r, hovered ? Palette.Panel2 : Palette.Panel, Palette.Line2, floating: hovered);
		PixelFont.Draw(this, "FIN DU TOUR", r.GetCenter() + new Vector2(0, -2), 4, S.Busy ? Palette.Line2 : Palette.Text, shadow: new Color(0, 0, 0, 0.5f));
	}

	void Tooltip()
	{
		if (S.Busy)
			return;
		if (S.HoveredSlot is { } slot)
		{
			var r = Layout.SpellSlab(slot);
			var name = S.Fight.Bar[slot].Name;
			var w = PixelFont.Width(name, 3) + 36;
			var box = new Rect2(r.Position.X - w - 14, r.GetCenter().Y - 26, w, 52);
			Slab(box, Palette.Panel2, Palette.Line2, floating: true);
			PixelFont.Draw(this, name, box.GetCenter(), 3, Palette.Text);
		}
		else if (S.HoveredEnemy is { } id && S.Fight.UnitById(id) is { } unit)
		{
			var c = Layout.ScreenCentre(Layout.V(unit.Cell));
			var name = unit.Def.Name;
			var w = PixelFont.Width(name, 3) + 36 + (unit.Def.Quirks.Count > 0 ? 50 : 0);
			var box = new Rect2(c.X - w / 2, c.Y - 150, w, 52);
			Slab(box, Palette.Panel2, Palette.Line2, floating: true);
			PixelFont.Draw(this, name, box.Position + new Vector2(18, 26), 3, Palette.Text, PixelFont.Align.Left);
			if (unit.Def.Has(Core.Content.Quirk.FrontGuard))
				Sprites.DrawGlyph(this, "guard", box.End - new Vector2(34, 26), 4, Palette.Dim);
			if (unit.Def.Has(Core.Content.Quirk.Explodes))
				Sprites.DrawGlyph(this, "boom", box.End - new Vector2(34, 26), 4, Palette.Ember);
		}
	}

	void Toast()
	{
		if (S.Busy || S.Fight.Status == FightStatus.Playing)
			return;
		var won = S.Fight.Status == FightStatus.Won;
		var box = new Rect2(760, 440, 400, 200);
		Slab(box, Palette.Panel2, won ? Palette.Gold : Palette.Red, floating: true);
		Sprites.DrawGlyph(this, won ? "check" : "skull", box.GetCenter() + new Vector2(-90, -10), 10, won ? Palette.Gold : Palette.Red, Palette.Ink);
		var text = won ? S.Fight.Turn.ToString() : "R";
		PixelFont.Draw(this, text, box.GetCenter() + new Vector2(70, -10), 10, Palette.Text, shadow: new Color(0, 0, 0, 0.5f));
	}

	void Edge()
	{
		if (S.Fx.Edge is not { } e)
			return;
		var age = S.Clock.Real - e.Start;
		if (age > e.Life)
			return;
		var a = (float)(1 - age / e.Life) * 0.8f;
		var c = Palette.Alpha(e.Color, a);
		const float t = 18;
		DrawRect(new Rect2(0, 0, 1920, t), c);
		DrawRect(new Rect2(0, 1080 - t, 1920, t), c);
		DrawRect(new Rect2(0, 0, t, 1080), c);
		DrawRect(new Rect2(1920 - t, 0, t, 1080), c);
	}

	/// <summary>A slab on the 4-pixel grid: notched corners, a lit top edge, a shaded lip and a soft shadow.</summary>
	void Slab(Rect2 r, Color fill, Color border, bool floating = false, bool shadow = true)
	{
		var (x, y, w, h) = (r.Position.X, r.Position.Y, r.Size.X, r.Size.Y);
		if (shadow)
		{
			var o = floating ? 10 : 5;
			DrawRect(new Rect2(x + 4, y + o, w - 8, h), new Color(0, 0, 0, 0.35f));
			DrawRect(new Rect2(x, y + 4 + o, w, h - 8), new Color(0, 0, 0, 0.35f));
		}
		DrawRect(new Rect2(x + 4, y, w - 8, h), border);
		DrawRect(new Rect2(x, y + 4, w, h - 8), border);
		DrawRect(new Rect2(x + 4, y + 4, w - 8, h - 8), fill);
		if (h > 16)
			DrawRect(new Rect2(x + 4, y + h - 8, w - 8, 4), Palette.Shade(fill, 0.72f));
		DrawRect(new Rect2(x + 4, y + 4, w - 8, 4), new Color(1, 1, 1, 0.07f));
	}
}
