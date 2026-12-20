using Arena.Core.Fights;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The interface around the stage, on the 1280×720 canvas, as the mock-up lays it out: the left column (progress, the
/// cast and its one total, the hero, the turn), the fight's banner and the two buttons under the board, the right
/// column (relic slots, the spells, the queue of what comes next), and over the board the HP plates, order badges,
/// intent numbers and pop-ups.
/// </summary>
sealed partial class Hud : Node2D
{
	public static readonly Rect2 Sidebar = new(16, 16, 280, 688);
	public static readonly Rect2 Total = new(44, 144, 224, 124);
	public static readonly Rect2 Chip = new(44, 336, 224, 32);
	public const float PvY = 444, ApY = 488, PmY = 520;
	public static readonly Rect2 Turn = new(32, 572, 248, 72);
	public static readonly Rect2 RunButton = new(32, 656, 248, 40);
	public const float RcX = 880, RcW = 384;
	public static readonly Rect2 Queue = new(RcX, 488, RcW, 216);
	public static readonly Rect2 EndButton = new(412, 648, 190, 52);
	public static readonly Rect2 UndoButton = new(618, 648, 150, 52);
	public const float SpellH = 66;

	public static float SpellY(int i) => 104 + i * 74;

	public static Rect2 SpellRect(int i) => new(RcX - 16, SpellY(i), RcW + 16, SpellH);

	public static float QueueRow(int i, int count) => Queue.Position.Y + 62 + i * (count > 3 ? 32 : 42);

	public static Vector2 RelicPos(int i) => new(RcX + i * 80, 20);

	/// <summary>Which emblem stands for each spell.</summary>
	public static string EmblemOf(string spell) => spell switch
	{
		"strike" => "sword",
		"shove" => "push",
		"pierce" => "lance",
		"rush" => "chevrons",
		"leap" => "wind",
		_ => "fang",
	};

	public FightScreen Screen { get; set; } = null!;

	FightScreen S => Screen;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		Ui.Alpha = 1;
		DrawSetTransform(S.ShakeNow);
		BoardOverlay();
		DrawSetTransform(Vector2.Zero);
		Banner();
		Buttons();
		Left();
		Right();
		Pops();
	}

	// ---- Over the board: HP plates, order badges, intent numbers ----

	static Vector2 Centre(UnitView u) => new(Ui.BX + (u.X + 0.5f) * Ui.C + u.Ox, Ui.BY + (u.Y + 0.5f) * Ui.C + u.Oy);

	void BoardOverlay()
	{
		foreach (var u in S.AllViews())
		{
			if (u.Dead || u.IsHero)
				continue;
			var cx = Centre(u).X;
			var y = Ui.BY + MathF.Round(u.Y) * Ui.C + Ui.C - 7;
			var s = Ui.Number((long)MathF.Round(u.Hpd));
			var w = Ui.PixWidth(s, 2) + 14;
			Ui.R(this, cx - w / 2 + 2, y - 6, w, 18, new Color(0, 0, 0, 0.5f));
			Ui.R(this, cx - w / 2, y - 9, w, 18, Ui.Ink);
			Ui.R(this, cx - w / 2, y - 9, w, 2, Ui.Line2);
			Ui.PixText(this, s, cx, y + 1, 2, Ui.Text);
			if (u.Order > 0)
			{
				Ui.R(this, cx - w / 2 - 20, y - 9, 18, 18, Ui.Text);
				Ui.R(this, cx - w / 2 - 20, y + 7, 18, 2, Ui.Dim);
				Ui.PixText(this, u.Order.ToString(), cx - w / 2 - 11, y, 2, Ui.Ink);
			}
		}
		if (!S.ShowIntents)
			return;
		foreach (var unit in S.Fight.Units)
		{
			if (unit.Intent is not { } intent)
				continue;
			var (_, strike) = S.Fight.IntentCells(unit);
			if (strike.Count == 0)
				continue;
			Ui.Alpha = S.IntentAlpha(unit.Id);
			var c = strike[0];
			Ui.PixText(this, intent.Damage.ToString(), Ui.BX + c.X * Ui.C + 16, Ui.BY + c.Y * Ui.C + 26, 3, Ui.Red, outline: Ui.Ink);
			Ui.Alpha = 1;
		}
	}

	// ---- The banner and the two buttons ----

	void Banner()
	{
		const string title = "La fosse";
		var cx = Ui.BX + Ui.N * Ui.C / 2f;
		var w = Ui.PixWidth(title, 3, 3);
		Ui.PixText(this, title, cx, 42, 3, Ui.Gold, ls: 3, shadow: new Color("3a1c08"), wave: 1);
		var col = Ui.Shade(Ui.Gold, 0.7f);
		foreach (var s in new[] { -1, 1 })
		{
			Ui.R(this, cx + s * (w / 2 + 24) - (s < 0 ? 40 : 0), 40, 40, 4, col);
			Ui.R(this, cx + s * (w / 2 + 14) - 4, 38, 8, 8, col);
		}
	}

	void Buttons()
	{
		var end = S.Planning && S.Fight.Status == FightStatus.Playing;
		Button(EndButton, "end", end ? new Color("e0a020") : new Color("6b5420"), new Color("ffd56b"), "Fin", Ui.Ink, "du tour · espace", end);
		var undo = S.Planning && S.Fight.CanUndo;
		Button(UndoButton, "undo", Ui.Panel2, Ui.Line2, "Annuler", undo ? Ui.Text : Ui.Line2, "Z", undo);
	}

	void Button(Rect2 b, string id, Color fill, Color rim, string text, Color tcol, string key, bool enabled)
	{
		var hov = enabled && S.HoverUi == id;
		var down = S.Pressed == id && S.Clock.Real - S.PressedAt < 120;
		var y = b.Position.Y + (down ? 4 : hov ? -2 : 0);
		Ui.Pbox(this, b.Position.X, y, b.Size.X, b.Size.Y, hov ? Ui.Shade(fill, 1.12f) : fill, enabled ? rim : Ui.Line, floating: !down, lip: down ? 2 : 6);
		Ui.Label(this, text, b.Position.X + b.Size.X / 2, y + b.Size.Y / 2 - 6, tcol, 3, Ui.Align.Center);
		Ui.Txt(this, key, b.Position.X + b.Size.X / 2, y + b.Size.Y / 2 + 14, 11, tcol == Ui.Ink ? new Color("3a2808") : Ui.Dim, bold: true);
	}

	// ---- The left column ----

	void Left()
	{
		var m = S.Meter;
		var sb = Sidebar;
		Ui.Pbox(this, sb.Position.X, sb.Position.Y, sb.Size.X, sb.Size.Y, Ui.Panel, Ui.Line, floating: true, lip: 0);

		// The run's progress: the fights of this floor, the current one pulsing.
		Ui.Label(this, "Étage 1", 36, 46);
		var count = S.TableauCount;
		for (var i = 0; i < count; i++)
		{
			var x = 268 - (count - 1 - i) * 24;
			if (i > 0)
				Ui.R(this, x - 18, 45, 12, 4, Ui.Line);
			if (i < S.TableauIndex)
				Ui.R(this, x - 6, 41, 12, 12, Ui.Gold);
			else if (i == S.TableauIndex)
			{
				var p = Math.Sin(S.Clock.Real * 0.006) > 0 ? 2 : 0;
				Ui.R(this, x - 8 - p, 39 - p, 16 + 2 * p, 16 + 2 * p, Ui.Text);
				Ui.R(this, x - 4, 43, 8, 8, Ui.Panel);
			}
			else
			{
				Ui.R(this, x - 6, 41, 12, 12, Ui.Line);
				Ui.R(this, x - 3, 44, 6, 6, Ui.Ink);
			}
		}
		Ui.Label(this, $"Combat {S.TableauIndex + 1} sur {count}", 36, 76, Ui.Text);

		// The cast: the spell's name, then the one number that matters. Before casting it is a question mark.
		Ui.Pbox(this, 32, 100, 248, 280, Ui.Panel2, Ui.Line, shadow: false);
		if (S.MeterSpell is { } spell)
			Ui.Label(this, spell.Name, 156, 124, Ui.Dim, 2, Ui.Align.Center);
		Flames();
		var fa = S.Clock.Now - m.Fx;
		var flashX = fa is >= 0 and < 260;
		var rim = flashX ? Ui.White : m.Done ? Ui.Gold : S.Heat > 0.5f ? Ui.Ember : Ui.Line2;
		Ui.Pbox(this, Total.Position.X, Total.Position.Y, Total.Size.X, Total.Size.Y, Ui.Ink, rim, shadow: false, lip: 6);
		var cx = Total.Position.X + Total.Size.X / 2;
		var cy = Total.Position.Y + Total.Size.Y / 2 - 3;
		if (S.MeterOn < 0.5f)
		{
			Ui.PixText(this, "?", cx, cy, 9, S.Selected is null ? Ui.Line : Ui.Line2, shadow: new Color("060408"), wave: 2);
		}
		else
		{
			var v = (long)MathF.Round(m.Shown);
			var s = Ui.Number(v);
			var a = S.Clock.Now - m.Ft;
			var bump = a is >= 0 and < 180 ? 1 + 0.25f * (float)(1 - a / 180) : 1;
			var fin = m.Done && S.Clock.Now - m.Fc < 380 ? 1 + 0.4f * (float)(1 - (S.Clock.Now - m.Fc) / 380) : 1;
			var k = Math.Max(4, Math.Min(12, MathF.Floor(196f / (s.Length * 6))));
			var col = m.Done ? Ui.Gold : v >= 100 ? new Color("ffd56b") : Ui.Text;
			var scale = bump * fin;
			DrawSetTransform(new Vector2(cx, cy), MathF.Sin((float)(S.Clock.Now * 0.004)) * 0.02f * S.Heat, new Vector2(scale, scale));
			Ui.PixText(this, s, 0, 0, k, col, shadow: m.Done || v >= 100 ? new Color("6a300c") : new Color(0, 0, 0), wave: 1 + S.Heat * 2);
			DrawSetTransform(Vector2.Zero);
		}
		if (S.MeterOn < 0.5f)
		{
			// The preview: the spell's Base and Mult with the figure it forms, never the damage.
			var preview = S.Preview;
			var selected = S.Selected is { } slot ? S.Fight.Bar[slot] : null;
			if (selected is null)
			{
				Ui.Pbox(this, 44, 282, 92, 44, Ui.Panel, Ui.Line, shadow: false);
				Ui.Pbox(this, 176, 282, 92, 44, Ui.Panel, Ui.Line, shadow: false);
				Ui.PixText(this, "×", 156, 303, 3, Ui.Line2);
			}
			else
			{
				Ui.ValueBox(this, 44, 282, 92, 44, Ui.Teal, Ui.Number(selected.Base));
				Ui.PixText(this, "×", 156, 303, 3, Ui.Dim, shadow: Ui.Shadow);
				Ui.ValueBox(this, 176, 282, 92, 44, Ui.Gold, Ui.Number(preview?.FirstMult ?? 1));
			}
			if (S.PreviewFigure is { } figure)
			{
				var hov = S.HoverUi == "chip";
				Ui.Pbox(this, Chip.Position.X, Chip.Position.Y, Chip.Size.X, Chip.Size.Y, hov ? new Color("3b2c12") : new Color("2b2010"), Ui.Shade(Ui.Gold, 0.75f), shadow: false, lip: 0);
				Ui.Label(this, figure, Chip.Position.X + Chip.Size.X / 2, Chip.Position.Y + Chip.Size.Y / 2, Ui.Gold, 2, Ui.Align.Center);
			}
		}
		else
		{
			Ui.Label(this, "Chaîne", 52, 304);
			Ui.PixText(this, "×" + m.Chain, 268, 303, 4, m.Chain > 2 ? Ui.Gold : Ui.Text, Ui.Align.Right, shadow: Ui.Shadow);
			for (var i = 0; i < Math.Min(m.Chain, 9); i++)
			{
				Ui.R(this, 52 + i * 22, 344, 14, 14, i < 3 ? Ui.Gold : Ui.Ember);
				Ui.R(this, 52 + i * 22, 344, 14, 3, new Color(1, 1, 1, 0.4f));
			}
		}

		Hero();
		TurnPanel();

		var hb = S.HoverUi == "run";
		Ui.Pbox(this, RunButton.Position.X, RunButton.Position.Y, RunButton.Size.X, RunButton.Size.Y, hb ? new Color("352d3b") : Ui.Panel2, hb ? Ui.Line2 : Ui.Line, shadow: false);
		Ui.Label(this, "La partie", 48, RunButton.Position.Y + 19, Ui.Text);
		Ui.Pbox(this, 214, RunButton.Position.Y + 7, 56, 24, Ui.Ink, Ui.Line2, shadow: false, lip: 0, noHi: true);
		Ui.Label(this, "Tab", 242, RunButton.Position.Y + 19, Ui.Dim, 2, Ui.Align.Center);
	}

	void Flames()
	{
		var now = S.Clock.Now;
		foreach (var f in S.Fx.Flames)
		{
			var k = (float)((now - f.T0) / f.Life);
			if (k is < 0 or > 1)
				continue;
			var size = k < 0.4f ? 8 : 4;
			var x = MathF.Round((f.X + MathF.Sin((float)(now - f.T0) * 0.02f + f.X) * 4) / 4) * 4;
			var y = MathF.Round((f.Y + f.Vy * (float)(now - f.T0)) / 4) * 4;
			Ui.R(this, x, y, size, size, k < 0.2f ? new Color("fff2b0") : k < 0.45f ? Ui.Gold : k < 0.75f ? Ui.Ember : new Color("9a2a22"));
		}
	}

	void Hero()
	{
		var f = S.Fight;
		Ui.Pbox(this, 32, 392, 248, 164, Ui.Panel2, Ui.Line, shadow: false);
		Ui.Pbox(this, 44, 404, 56, 64, Ui.Ink, Ui.Line2, shadow: false, lip: 0);
		Sprites.Draw(this, "hero", 54, 412 + (Math.Floor(S.Clock.Now / 650 % 2) == 0 ? 3 : 0), false, scale: 3);
		Ui.Label(this, f.HeroDef.Name, 112, 420, Ui.Text);
		Ui.Label(this, "PV", 112, PvY);
		var hp = (int)MathF.Round(S.HeroHpShown);
		Ui.PixText(this, $"{hp}/{f.MaxHp}", 268, PvY, 2, hp * 3 <= f.MaxHp ? Ui.Red : Ui.Text, Ui.Align.Right, shadow: Ui.Shadow);
		var full = (int)Math.Ceiling(10.0 * Math.Max(0, S.HeroHpShown) / f.MaxHp);
		for (var i = 0; i < 10; i++)
		{
			Ui.R(this, 112 + i * 16, 456, 13, 8, i < full ? new Color("c9433b") : Ui.Line);
			if (i < full)
				Ui.R(this, 112 + i * 16, 456, 13, 2, new Color("ff8a7a"));
		}

		// AP in gold, MP in blue; the AP a selected spell would spend blink.
		var cost = S.Selected is { } slot ? f.Bar[slot].Cost : 0;
		var blink = Math.Sin(S.Clock.Real * 0.012) > 0;
		Ui.Label(this, "PA", 44, ApY, Ui.Gold);
		Ui.Pips(this, 84, ApY, f.HeroDef.ActionPoints, f.ActionPoints, Ui.Gold);
		if (cost > 0 && blink)
		{
			for (var i = Math.Max(0, f.ActionPoints - cost); i < f.ActionPoints; i++)
				Ui.R(this, 84 + i * 22, ApY - 7, 14, 14, new Color(1, 0.95f, 0.8f, 0.65f));
		}
		var apAge = S.Clock.Now - S.ApFlash;
		if (apAge is >= 0 and < 250)
			Ui.R(this, 80, ApY - 12, 140, 24, new Color(1, 0.94f, 0.78f, (float)(1 - apAge / 250)));
		Ui.PixText(this, f.ActionPoints.ToString(), 268, ApY, 3, cost > 0 ? Ui.Gold : Ui.Text, Ui.Align.Right, shadow: Ui.Shadow);
		Ui.Label(this, "PM", 44, PmY, Ui.Blue);
		Ui.Pips(this, 84, PmY, f.HeroDef.MovementPoints, f.MovementPoints, Ui.Blue);
		Ui.PixText(this, f.MovementPoints.ToString(), 268, PmY, 3, Ui.Text, Ui.Align.Right, shadow: Ui.Shadow);
	}

	void TurnPanel()
	{
		Ui.Pbox(this, Turn.Position.X, Turn.Position.Y, Turn.Size.X, Turn.Size.Y, Ui.Panel2, Ui.Line, shadow: false);
		Ui.Label(this, "Tour", 48, 592);
		Ui.PixText(this, S.Fight.Turn.ToString(), 48, 622, 4, Ui.Text, Ui.Align.Left, shadow: Ui.Shadow);
		Ui.Label(this, "Ennemis", 266, 594, Ui.Dim, 2, Ui.Align.Right);
		var left = S.AllViews().Where(v => !v.IsHero && !v.Dead).Sum(v => (long)MathF.Round(v.Hpd));
		Ui.PixText(this, Ui.Number(left) + " PV", 266, 622, 2, Ui.Text, Ui.Align.Right, shadow: Ui.Shadow);
	}

	// ---- The right column ----

	void Right()
	{
		// Relics come with the next milestone: their five slots wait, empty.
		for (var i = 0; i < 5; i++)
		{
			var p = RelicPos(i);
			Ui.R(this, p.X + 4, p.Y + 4, 56, 56, new Color(59 / 255f, 51 / 255f, 67 / 255f, 0.55f));
			Ui.R(this, p.X + 8, p.Y + 8, 48, 48, new Color(20 / 255f, 16 / 255f, 23 / 255f, 0.75f));
		}
		Ui.Label(this, "0/5", RcX + RcW - 8, 92, Ui.Dim, 2, Ui.Align.Right);

		Spells();
		QueuePanel();
	}

	/// <summary>The spells: emblem, name, key and cost at a glance; the selected one pulled out and glinting.</summary>
	void Spells()
	{
		var f = S.Fight;
		for (var i = 0; i < f.Bar.Count; i++)
		{
			var sp = f.Bar[i];
			var usable = S.Planning && f.CanCast(i);
			var sel = S.Selected == i;
			var hov = S.HoverUi == "spell" + i;
			var outX = sel ? 16 : hov && usable ? 8 : 0;
			var x = RcX - outX;
			var y = SpellY(i) + MathF.Round(MathF.Sin((float)(S.Clock.Real / 1100) + i * 1.3f) * 1.5f);
			var w = RcW + outX;
			Ui.Alpha = usable || sel ? 1 : 0.45f;
			Ui.Pbox(this, x, y, w, SpellH, sel ? new Color("2e2733") : Ui.Panel, sel ? Ui.Gold : hov ? Ui.Line2 : Ui.Line, floating: sel || hov);
			Ui.Pbox(this, x + 12, y + 8, 52, 50, Ui.Ink, sel ? Ui.Shade(Ui.Gold, 0.7f) : Ui.Line, shadow: false, lip: 0);
			Ui.Alpha *= sel ? 1 : 0.8f;
			Ui.Emblem(this, EmblemOf(sp.Id), new Vector2(x + 38, y + 33), 15, sel ? Ui.Gold : new Color("d8cfe0"));
			Ui.Alpha = usable || sel ? 1 : 0.45f;
			Ui.PixText(this, sp.Name, x + 80, y + 24, 3, sel ? Ui.Text : new Color("d8cfe0"), Ui.Align.Left, shadow: Ui.Shadow);
			Ui.Pbox(this, x + 80, y + 38, 22, 20, Ui.Ink, Ui.Line2, shadow: false, lip: 0, noHi: true);
			Ui.PixText(this, (i + 1).ToString(), x + 91, y + 48, 2, Ui.Dim);
			for (var c = 0; c < sp.Cost; c++)
			{
				var px = x + w - 30 - c * 20;
				var afford = sp.Cost <= f.ActionPoints;
				Ui.R(this, px, y + 42, 14, 14, sel ? Ui.Gold : afford ? new Color("7d6430") : new Color("5a2a2a"));
				Ui.R(this, px, y + 42, 14, 3, new Color(1, 1, 1, 0.35f));
			}
			if (sel)
				Ui.Foil(this, x, y, w, SpellH, (float)(S.Clock.Real / 2600 % 1) * 2.2f - 0.6f, 0.14f);
			Ui.Alpha = 1;
		}
	}

	/// <summary>What comes next: the enemies' actions, in their order. The board shows where; this shows who and when.</summary>
	void QueuePanel()
	{
		var q = Queue;
		Ui.Pbox(this, q.Position.X, q.Position.Y, q.Size.X, q.Size.Y, Ui.Panel, Ui.Line, floating: true, lip: 0);
		Ui.Label(this, "Ensuite", q.Position.X + 20, q.Position.Y + 30);
		var foes = S.QueueViews();
		for (var i = 0; i < foes.Count; i++)
		{
			var (view, damage) = foes[i];
			var y = QueueRow(i, foes.Count);
			var hov = S.HoveredUnit == view.Id;
			Ui.Alpha = view.Dead ? 0.3f : 1;
			if (hov)
				Ui.R(this, q.Position.X + 8, y - 18, q.Size.X - 16, 36, new Color("2f2836"));
			Ui.R(this, q.Position.X + 20, y - 10, 20, 20, Ui.Text);
			Ui.PixText(this, view.Order.ToString(), q.Position.X + 30, y, 2, Ui.Ink);
			Sprites.Draw(this, view.Kind, q.Position.X + 52, y - 16, true, scale: 2);
			Ui.Label(this, view.Name, q.Position.X + 90, y, Ui.Text);
			if (view.Dead)
				Ui.R(this, q.Position.X + 88, y - 1, 120, 2, Ui.Dim);
			else
				Ui.PixText(this, damage.ToString(), q.Position.X + q.Size.X - 24, y, 3, Ui.Red, Ui.Align.Right, shadow: Ui.Shadow);
			Ui.Alpha = 1;
		}
		Ui.R(this, q.Position.X + 16, q.Position.Y + 168, q.Size.X - 32, 2, Ui.Line);
		Ui.Label(this, "Sur toi", q.Position.X + 20, q.Position.Y + 190);
		var incoming = S.IncomingDamage;
		Ui.PixText(this, incoming.ToString(), q.Position.X + 132, q.Position.Y + 190, 3, incoming > 0 ? Ui.Red : Ui.Teal, Ui.Align.Left, shadow: Ui.Shadow);
		if (incoming == 0)
			Ui.Label(this, "À l'abri", q.Position.X + q.Size.X - 20, q.Position.Y + 190, Ui.Teal, 2, Ui.Align.Right);
	}

	void Pops()
	{
		var now = S.Clock.Now;
		foreach (var p in S.Fx.Pops)
		{
			var age = (float)(now - p.T0);
			if (age < 0 || age > p.Life)
				continue;
			var k = age / (float)p.Life;
			var s = age < 110 ? 0.4f + 0.6f * OutBack(age / 110) : 1;
			var y = p.Y - p.Rise * (1 - MathF.Pow(1 - Math.Min(1, age / 400), 3));
			Ui.Alpha = k > 0.72f ? (1 - k) / 0.28f : 1;
			DrawSetTransform(new Vector2(p.X, y) + S.ShakeNow, 0, new Vector2(s, s));
			if (p.K > 0)
				Ui.PixText(this, p.Text, 0, 0, p.K, p.Color, outline: Ui.Ink);
			else
				Ui.PixText(this, p.Text, 0, 0, p.Size >= 18 ? 3 : 2, p.Color, outline: Ui.Ink, ls: 2);
		}
		Ui.Alpha = 1;
		DrawSetTransform(Vector2.Zero);
	}

	static float OutBack(float p)
	{
		const float c1 = 1.70158f, c3 = c1 + 1;
		return 1 + c3 * MathF.Pow(p - 1, 3) + c1 * MathF.Pow(p - 1, 2);
	}
}
