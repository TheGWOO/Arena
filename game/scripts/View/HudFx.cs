using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The numbers that live on the board (B2, docs/design/graphic-grammar.md), drawn over the interface: each unit's HP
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
				continue;
			}
			var foot = Stage.Foot(u) * Ui.PX;
			var x = foot.X;
			var y = foot.Y + 4;
			var hp = u.IsHero ? (long)MathF.Round(S.HeroHpShown) : (long)MathF.Round(u.Hpd);
			var text = Ui.Badge(hp);
			var w = Ui.Pixel.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X + 5;
			// Struck: the plate blanches and jumps 2 pixels, then settles (PlateMs). Hovered: a white rim; aimed: gold.
			var struck = (float)Math.Clamp((S.Clock.Now - u.PlateAt) / PlateMs, 0, 1);
			var blank = struck < 0.35f;
			y -= MathF.Round((1 - struck) * 2) * Ui.PX / 2;
			// A slab token (the cards' Fx.Token): dark for a foe, bronze for you, lit when hovered, gold when aimed at.
			// A titan's slab is wider, taller and dark red, over its iron drum.
			var mark = u.IsHero ? 0 : S.Fight.Scale.Stage;
			var face = blank ? Ui.Text : S.AimedUnit == u.Id ? Ui.Shade(Ui.Gold, 0.55f) : S.HoveredUnit == u.Id ? Ui.Line2
				: u.IsHero ? Ui.Shade(Ui.Gold, 0.35f) : mark > 0 ? TitanSlab : Ui.Panel2;
			if (mark > 0)
				w += 4;
			Token.Draw(this, Token.Shape.Slab, new Rect2(MathF.Round(x - w / 2), y - 5 - (mark > 0 ? 1 : 0), MathF.Round(w), mark > 0 ? 12 : 11), face, shadow: 0.7f);
			Ui.Write(this, text, x, y, 10, blank ? Ui.Ink : Ui.Text);
			if (u.IsHero || u.Order <= 0)
				continue;
			var threat = S.ShowDanger && S.Strikers.Contains(u.Id);
			var tx = x - Ui.C / 2 + 2;
			// Above the head, however tall the figurine (a boss is taller than 16).
			var ty = foot.Y - 33 - (Art.Sprite(u.Kind).GetHeight() - 16) * Ui.PX;
			// The order: a disc token, red and lifting with the pulse when it would hit you.
			var tag = threat ? Ui.Red : new Color("a22633");
			var lift = threat ? MathF.Round(pulse) : 0;
			Token.Draw(this, Token.Shape.Disc, new Rect2(tx - 1, ty - 1, 12, 12), tag, lift, shadow: 0.7f);
			Ui.Write(this, u.Order.ToString(), tx + 5, ty + 5 - lift, 10, threat ? Ui.Ink : Ui.Text);
			if (mark > 0)
				Chevrons(tx + 2, ty - 3, mark);
		}
	}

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

	/// <summary>While aiming: the spell's Base (teal) and the Mult its first hit will have (gold), small, on the aimed cell. Never the damage.</summary>
	void AimTags()
	{
		if (!S.Planning || S.Preview is not { } p || S.Hovered is not { } cell || p.Spell.Base <= 0)
			return;
		var cx = MathF.Round(Ui.BX + (cell.X + 0.5f) * Ui.C);
		var py = Ui.BY + cell.Y * Ui.C;
		Tag(cx - 23, py - 12, Ui.Badge(p.Base), Ui.Teal);
		Tag(cx + 1, py - 12, $"×{Ui.Badge(p.FirstMult)}", Ui.Gold);
		if (S.PreviewFigure is { } figure)
			Ui.Write(this, figure, cx, py - 20, 10, figure.StartsWith("Bloqu") ? Ui.Dim : Ui.Gold, Ui.Ink);

		void Tag(float x, float y, string text, Color colour)
		{
			Ui.R(this, x, y, 22, 12, Ui.Shade(colour, 0.3f));
			Ui.R(this, x, y, 22, 1, colour);
			Ui.R(this, x, y + 11, 22, 1, colour);
			Ui.R(this, x, y, 1, 12, colour);
			Ui.R(this, x + 21, y, 1, 12, colour);
			Ui.Write(this, text, x + 11, y + 6, 10, Ui.White);
		}
	}

	/// <summary>
	/// The cast's total: it swells over the chain above the board's middle, then flies into the enemies' HP bar. Past
	/// 9 999 it sits on the bar itself, so the figurines stay clear.
	/// </summary>
	void Total()
	{
		if (S.TotalAt() is not { } at)
			return;
		var m = S.Meter;
		var now = S.Clock.Now;
		var fly = S.TotalFly;
		var big = m.Shown >= 10_000;
		var bump = now - m.Ft is >= 0 and < 110;
		var size = big ? 20 : bump ? 40 : 30;
		var text = Ui.Number((long)MathF.Round(m.Shown));
		var a = 1 - fly * 0.6f;
		var colour = m.Done || fly > 0 ? Ui.Gold : bump ? Ui.White : new Color("ffd56b");
		if (big)
		{
			var w = Ui.Pixel.GetStringSize(text, HorizontalAlignment.Left, -1, size).X + 16;
			Ui.R(this, at.X - w / 2, at.Y - size / 2 - 3, w, size + 4, Ui.A(Ui.Ink, 0.92f * a));
			Ui.R(this, at.X - w / 2, at.Y + size / 2, w, 1, Ui.A(m.Done ? Ui.Gold : Ui.Ember, a));
		}
		Ui.Write(this, text, at.X, at.Y, size, Ui.A(colour, a), Ui.A(Ui.Ink, a));
		if (m.Label != "" && !big)
			Ui.Write(this, m.Label, at.X, at.Y - size / 2 - 8, 10, Ui.A(Ui.Gold, a), Ui.A(Ui.Ink, a));
		if (big || fly > 0)
			return;
		for (var i = 0; i < m.Chain && i < 12; i++)
			Ui.R(this, at.X - Math.Min(m.Chain, 12) * 4 + i * 8, at.Y + size / 2 + 2, 6, 3, i < 3 ? Ui.Gold : Ui.Ember);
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
		if (!S.ShowDanger)
			return;
		var cells = new List<Arena.Core.Grid.Cell> { S.Fight.Hero };
		if (S.Hovered is { } h && h != S.Fight.Hero && S.Selected is null)
			cells.Add(h);
		var landing = S.Preview?.HeroTo;
		if (landing is { } to && to != S.Fight.Hero)
			cells.Add(to);
		foreach (var c in cells)
		{
			var d = c == landing ? S.LandingDanger : S.DangerMap.GetValueOrDefault(c);
			if (d <= 0)
				continue;
			var text = $"-{d}";
			var w = Ui.Pixel.GetStringSize(text, HorizontalAlignment.Left, -1, 10).X + 2;
			// A swap still shows the outgoing enemy's initiative at top left while aiming.
			var x = Ui.BX + c.X * Ui.C + (c == landing ? Ui.C - w - 1 : 1);
			var y = Ui.BY + c.Y * Ui.C + 1;
			Ui.R(this, x, y, w, 10, Ui.Red);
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
			var pop = k < 0.12f ? 1 + 0.5f * (1 - k / 0.12f) : 1;
			var a = k > 0.7f ? 1 - (k - 0.7f) / 0.3f : 1;
			var size = Math.Max(10, (int)(p.Size * pop / 10) * 10);
			var y = MathF.Round(p.Y - rise);
			if (p.Back is { } back)
			{
				var w = Ui.Pixel.GetStringSize(p.Text, HorizontalAlignment.Left, -1, size).X + 6;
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
