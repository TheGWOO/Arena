using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A relic's plate, the twin of <see cref="SpellPlate"/> (82×122): the round medallion (gold rim if rare), its effect
/// as a code, trigger › result in glyphs and value chips, and the plate's frame in enamel. Also the shop's pact (a red
/// medallion, cost › gain) and pack (stacked plates, "1/3"). No words: the sentence stays in the hover. The shop's
/// plates are shorter (<see cref="Height"/> 100), their code lines closer.
/// </summary>
[GlobalClass]
public sealed partial class RelicPlate : Control, IHeld
{
	/// <summary>Draws its own shadow; off when held, the hand draws one.</summary>
	public bool Shadow { get; set; } = true;

	enum Shown { None, Relic, Pact, Pack }

	Shown shown;
	RelicDef? relic;
	PactDef? pact;
	PackDef? pack;
	float height = SpellPlate.PlateSize.Y;

	/// <summary>The plate's height: 122, or less in the shop.</summary>
	public float Height
	{
		get => height;
		set
		{
			height = value;
			CustomMinimumSize = Footprint;
			QueueRedraw();
		}
	}

	Vector2 Footprint => new(SpellPlate.PlateSize.X, height);

	public override void _Ready()
	{
		CustomMinimumSize = Footprint;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public void Setup(RelicDef r) => Show(Shown.Relic, () => relic = r);

	/// <summary>A pact: what it costs (HP, max HP, a harder next fight) › what it gives (gold, a relic, an upgrade).</summary>
	public void SetupPact(PactDef p) => Show(Shown.Pact, () => pact = p);

	/// <summary>A pack: pick one of its size, spells or relics, of one archetype or any.</summary>
	public void SetupPack(PackDef p) => Show(Shown.Pack, () => pack = p);

	void Show(Shown what, Action set)
	{
		shown = what;
		set();
		CustomMinimumSize = Footprint;
		QueueRedraw();
	}

	static readonly Color Ink = new("1a1420"), Box = new("1d1922"), Panel2 = new("29232f"), Rim = new("3b3343"),
		Rim2 = new("5a4e64"), Text = new("f4ecdf"), Dim = new("a197a8"), Gold = new("ffb81c"), Teal = new("3ec7c0"),
		TealFill = new("173634"), MultFill = new("3a2c0e"), Blue = new("79aee8"), Red = new("ff4a3d"),
		RedFill = new("3a1416"), Heal = new("6fcf6f");

	// ---- a code: tokens laid on a line ----

	abstract record Token;
	sealed record G(string Name, Color C) : Token;
	sealed record Icon(string Name) : Token;
	sealed record Chip(string Kind, int Amount) : Token;
	sealed record Per(string What) : Token;
	sealed record Note(string Text) : Token;

	public override void _Draw()
	{
		var (w, h) = (SpellPlate.PlateSize.X, height);
		switch (shown)
		{
			case Shown.Relic when relic is { } r:
				// a medal: the plate's corners cut, the medallion and its emblem in colour
				Body(Medal, r.Zones, rare: r.Rare);
				Medallion(r.Rare ? Gold : Rim2, Face, r.Rare);
				Emblem(Ui.RelicEmblem(r));
				Code(Lines(r));
				if (r.Rare)
					Tactile.Studs(this, new Rect2(0, 0, w, h), 3);
				break;
			case Shown.Pact when pact is { } p:
				// a contract: a banner, its foot cut in a V
				Body(Banner, [], new Color("6b2a2e"));
				Medallion(Red, RedFill);
				var (dc, _, dz) = Disc;
				DrawTextureRect(Ui.Icon("drop"), new Rect2(dc - new Vector2(8, 8) * dz, new Vector2(16, 16) * dz), false, Red);
				Code([PactLine(p)]);
				break;
			case Shown.Pack when pack is { } k:
				// a stack: two sheets behind the front one
				Body(Stack, k.Zone == "" ? [] : [k.Zone], rare: k.Rare);
				Pack(k);
				if (k.Rare)
					Tactile.Studs(this, new Rect2(0, StackStep * 2, w - StackStep * 2, h - StackStep * 2));
				break;
		}
	}

	const float Cut = 9, Notch = 9, StackStep = 3;

	static readonly Color Face = new("3b3343"), RareFace = new("2e2528"), RareGlow = new("4a3b35"), RareGlow2 = new("5c4733");

	/// <summary>A silhouette, inset by <c>i</c> pixels.</summary>
	delegate Vector2[] Outline(float w, float h, float i);

	static Vector2[] Medal(float w, float h, float i)
	{
		var c = Cut - i * 0.4f;
		return [new(i + c, i), new(w - i - c, i), new(w - i, i + c), new(w - i, h - i - c), new(w - i - c, h - i), new(i + c, h - i), new(i, h - i - c), new(i, i + c)];
	}

	static Vector2[] Banner(float w, float h, float i) =>
		[new(i, i), new(w - i, i), new(w - i, h - i), new(w / 2, h - Notch - i), new(i, h - i)];

	static Vector2[] Sheet(float w, float h, float i) => [new(i, i), new(w - i, i), new(w - i, h - i), new(i, h - i)];

	/// <summary>The front sheet of a stack, down and left; the two behind peek out up and right.</summary>
	static Vector2[] Stack(float w, float h, float i)
	{
		var d = StackStep * 2;
		return [new(i, d + i), new(w - d - i, d + i), new(w - d - i, h - i), new(i, h - i)];
	}

	/// <summary>
	/// The plate's body in its silhouette: the shadow (when not held), the rim, the enamel (one archetype all round,
	/// two split left and right), the face, a lit top edge. A rare one has a gold fillet inside the enamel and a warmer
	/// face, so it draws the eye before the hand comes.
	/// </summary>
	void Body(Outline shape, IReadOnlyList<string> zones, Color? rim = null, bool rare = false)
	{
		var (w, h) = (SpellPlate.PlateSize.X, height);
		if (shape == Stack)
		{
			for (var k = 2; k >= 1; k--)
			{
				var by = new Vector2(StackStep * k, -StackStep * k);
				Poly(Shift(Stack(w, h, 0), by), Rim);
				Poly(Shift(Stack(w, h, 1), by), Ui.Shade(Panel2, 0.8f + 0.1f * (2 - k)));
			}
		}
		if (Shadow)
			Poly(Shift(shape(w, h, 0), new Vector2(0, 3)), new Color(0, 0, 0, 0.45f));
		Poly(shape(w, h, 0), rim ?? Rim);
		var inner = 1f;
		if (zones.Count > 0)
		{
			var a = Archetypes.Colour(zones[0]);
			var b = zones.Count > 1 ? Archetypes.Colour(zones[1]) : a;
			Poly(shape(w, h, 0), b);
			var half = new[] { new Vector2(-1, -1), new Vector2(MathF.Round(w / 2), -1), new Vector2(MathF.Round(w / 2), h + 1), new Vector2(-1, h + 1) };
			foreach (var left in Geometry2D.IntersectPolygons(shape(w, h, 0), half))
				Poly(left, a);
			inner = 2;
		}
		if (rare)
		{
			Poly(shape(w, h, inner), Gold);
			inner++;
		}
		Poly(shape(w, h, inner), rare ? RareFace : Panel2);
		var top = shape(w, h, inner);
		R(top[0].X, top[0].Y, top[1].X - top[0].X, 1, new Color(1, 1, 1, 0.08f));
	}

	static Vector2[] Shift(Vector2[] pts, Vector2 by) => pts.Select(p => p + by).ToArray();

	void Poly(Vector2[] pts, Color c) => DrawColoredPolygon(pts, c);

	/// <summary>
	/// The medallion's centre, radius and the emblem's zoom: big on a tall plate (the emblem ×3, breaking out of the
	/// medallion a little), as before on the shop's short one.
	/// </summary>
	(Vector2 Centre, int Radius, int Zoom) Disc => SpellPlate.IsShort(height) ? (new(41, 28), 22, 2) : (new(41, 36), 29, 3);

	/// <summary>An emblem in colour, 18×18 at the medallion's zoom, centred on it, over its shadow.</summary>
	void Emblem(Texture2D tex)
	{
		var (c, _, z) = Disc;
		var at = c - new Vector2(9, 9) * z;
		var size = new Vector2(18, 18) * z;
		DrawTextureRect(tex, new Rect2(at + new Vector2(0, z), size), false, new Color(0, 0, 0, 0.5f));
		DrawTextureRect(tex, new Rect2(at, size), false);
	}

	/// <summary>The medallion: a rim, its face, and a glow behind the emblem (dithered rings), warm on a rare.</summary>
	void Medallion(Color rim, Color fill, bool rare = false)
	{
		var (c, r, _) = Disc;
		DrawCircle(c, r, rim);
		DrawCircle(c, r - 1, fill);
		var (glow, glow2) = rare ? (RareGlow, RareGlow2) : (fill.Lerp(Text, 0.06f), fill.Lerp(Text, 0.12f));
		var g2 = r - 2;
		for (var y = -g2; y < g2; y++)
		{
			for (var x = -g2; x < g2; x++)
			{
				var d = ((x + 0.5f) * (x + 0.5f) + (y + 0.5f) * (y + 0.5f)) / (g2 * g2);
				var even = (x + y) % 2 == 0;
				Color? g = d < 0.2f ? glow2 : d < 0.4f ? (even ? glow2 : glow) : d < 0.7f ? glow : d < 0.95f && even ? glow : null;
				if (g is { } col)
					R(c.X + x, c.Y + y, 1, 1, col);
			}
		}
	}

	/// <summary>
	/// A pack: its emblem (art's: a grimoire for spells, a chest otherwise) big at the top of the front sheet, "1/N"
	/// under it, and at the foot a small fan of its sealed cards, as many as it holds, their kind's shape (a sheet for a
	/// spell, a disc for a relic, both in turn for any), in its archetype's colour, gold if rare; the middle one raised.
	/// </summary>
	void Pack(PackDef k)
	{
		var tight = SpellPlate.IsShort(height);
		const float centre = 38;
		var zoom = tight ? 2 : 3;
		var size = 18 * zoom;
		var at = new Vector2(centre - size / 2f, tight ? 10 : 12);
		var emblem = Ui.PackEmblem(k);
		DrawTextureRect(emblem, new Rect2(at + new Vector2(0, zoom), size, size), false, new Color(0, 0, 0, 0.5f));
		DrawTextureRect(emblem, new Rect2(at, size, size), false);

		var n = Math.Max(1, k.Size);
		var label = $"1/{n}";
		var tw = Ui.Pixel.GetStringSize(label, HorizontalAlignment.Left, -1, 20).X;
		Write(label, MathF.Round(centre - tw / 2), at.Y + size + (tight ? 0 : 2), Text, 20);

		var face = k.Rare ? Gold : k.Zone != "" ? Archetypes.Colour(k.Zone) : Sealed;
		const int cw = 11, ch = 15;
		var mid = (n - 1) / 2f;
		var step = n > 1 ? MathF.Min(13, 56f / (n - 1)) : 0;
		var x0 = MathF.Round(centre - (cw + step * (n - 1)) / 2);
		var y0 = height - ch - 8;
		// the outer cards first, the raised middle one on top
		foreach (var i in Enumerable.Range(0, n).OrderByDescending(i => MathF.Abs(i - mid)))
		{
			var lift = MathF.Round(2 - MathF.Abs(i - mid) * 1.5f);
			var x = MathF.Round(x0 + i * step);
			var relic = k.Kind == PackKind.Relic || k.Kind != PackKind.Spell && i % 2 == 1;
			var card = relic
				? new Rect2(x - 1, y0 + 1 - lift, cw + 2, cw + 2)
				: new Rect2(x, y0 - lift, cw, ch);
			Fx.Token.Draw(this, relic ? Fx.Token.Shape.Disc : Fx.Token.Shape.Slab, card, face, shadow: 0.6f);
		}
	}

	static readonly Color Sealed = new("8d7f9c");

	// ---- the effects as lines of tokens ----

	static List<List<Token>> Lines(RelicDef r)
	{
		var lines = new List<List<Token>>();
		List<Token>? last = null;
		string? lastTrigger = null;
		foreach (var e in r.Effects)
		{
			var (trigger, result) = Code(e);
			var key = string.Join(",", trigger);
			if (last != null && key == lastTrigger && trigger.Count > 0)
			{
				last.AddRange(result);
				continue;
			}
			last = [.. trigger];
			if (trigger.Count > 0)
				last.Add(new Note("›"));
			last.AddRange(result);
			lines.Add(last);
			lastTrigger = key;
		}
		return lines;
	}

	static (List<Token> Trigger, List<Token> Result) Code(RelicEffect e)
	{
		var trigger = new List<Token>();
		foreach (var tag in e.Tags)
		{
			trigger.Add(tag switch
			{
				"dos" => new G("dos", Gold),
				"explosion" => new G("explosion", Dim),
				"collision" => new G("collision", Dim),
				"melee" => new G("contact", Dim),
				"ranged" or "far" => new G("range", Dim),
				_ => new Note(tag),
			});
			if (tag == "far")
				trigger.Add(new Note("4+"));
		}
		var result = new List<Token>();
		switch (e.Kind)
		{
			case EffectKind.Base:
				result.Add(new Chip("base", e.Amount));
				break;
			case EffectKind.Mult:
				result.Add(new Chip("mult", e.Amount));
				break;
			case EffectKind.Times:
				result.Add(new Chip("times", e.Amount));
				break;
			case EffectKind.Stat:
				result.Add(new Chip(e.Stat switch
				{
					Stat.ActionPoints => "ap",
					Stat.MovementPoints => "mp",
					Stat.MaxHp => "maxhp",
					Stat.Push => "push",
					_ => "range",
				}, e.Amount));
				break;
			case EffectKind.CollisionFigure:
				trigger.Add(new G("collision", Dim));
				result.Add(new Chip("base", e.Amount));
				break;
			case EffectKind.Runes:
				trigger.Add(new G("s_geomancien", Dim));
				result.Add(new Chip("base", e.Amount));
				break;
			case EffectKind.PushTurns:
				trigger.Add(new G("arrow", Dim));
				result.Add(new G("turn", Gold));
				break;
			case EffectKind.On:
				trigger.AddRange(e.Event switch
				{
					TriggerEvent.Killed => [new G("skull", Dim)],
					TriggerEvent.KilledFromBehind => [new G("skull", Dim), new G("dos", Gold)],
					TriggerEvent.Teleported => [new G("teleport", Dim)],
					TriggerEvent.Collided => [new G("collision", Dim)],
					TriggerEvent.Exploded => [new G("explosion", Dim)],
					TriggerEvent.Cast => [new G("cast", Dim)],
					_ => [new G("s_geomancien", Dim)],
				});
				result.Add(e.Do switch
				{
					TriggerAction.GainAp => new Chip("ap", e.Amount),
					TriggerAction.GainMp => new Chip("mp", e.Amount),
					TriggerAction.AddMult => new Chip("mult", e.Amount),
					TriggerAction.Heal => new Chip("heal", e.Amount),
					TriggerAction.PushOn => new Chip("push", e.Amount),
					_ => new Icon("wall"),
				});
				break;
		}
		if (e.Per == Core.Content.Per.Distance)
			result.Add(new Per("range"));
		else if (e.Per == Core.Content.Per.MissingHp)
			result.Add(new Per("heart"));
		else if (e.Per == Core.Content.Per.MpLeft)
			result.Add(new Per("boot"));
		return (trigger, result);
	}

	static List<Token> PactLine(PactDef p)
	{
		var line = new List<Token>();
		if (p.Hp > 0)
			line.Add(new Chip("hp", -p.Hp));
		if (p.MaxHp > 0)
			line.Add(new Chip("maxhp", -p.MaxHp));
		if (p.EnemyHp > 0)
			line.Add(new Chip("foes", p.EnemyHp));
		line.Add(new Note("›"));
		if (p.Gold > 0)
			line.Add(new Chip("gold", p.Gold));
		if (p.Gain == Reward.Relic)
			line.Add(new G("relic", Text));
		else if (p.Gain == Reward.Upgrade)
			line.Add(new G("chevron", Gold));
		return line;
	}

	// ---- laying the code out ----

	/// <summary>Each line centred under the medallion; a line too wide breaks after its "›".</summary>
	void Code(List<List<Token>> lines)
	{
		var rows = new List<List<Token>>();
		foreach (var line in lines)
		{
			if (Lay(line, 0, 0, false) <= SpellPlate.PlateSize.X - 14)
			{
				rows.Add(line);
				continue;
			}
			var cut = line.FindIndex(t => t is Note { Text: "›" });
			if (cut < 0)
			{
				rows.Add(line);
				continue;
			}
			rows.Add(line[..(cut + 1)]);
			rows.Add(line[(cut + 1)..]);
		}
		var tight = SpellPlate.IsShort(height);
		// the lines centred in what the medallion leaves, so the plate's lower half is not a hole
		var (c, radius, _) = Disc;
		var top = c.Y + radius + 4;
		var total = rows.Sum(row => (row.Any(t => t is Chip { Kind: "times" }) ? 24 : 19) - (tight ? 3 : 0)) - 4;
		var y = MathF.Round(Math.Max(top, top + (height - 6 - top - total) / 2));
		foreach (var row in rows)
		{
			var width = Lay(row, 0, 0, false);
			var tall = row.Any(t => t is Chip { Kind: "times" });
			Lay(row, MathF.Round((SpellPlate.PlateSize.X - width) / 2), y + (tall ? 0 : 3), true);
			y += (tall ? 24 : 19) - (tight ? 3 : 0);
		}
	}

	/// <summary>Lays tokens from (x, y) and returns the width; draws only when <paramref name="draw"/>.</summary>
	float Lay(List<Token> tokens, float x, float y, bool draw)
	{
		var start = x;
		foreach (var t in tokens)
		{
			x += t switch
			{
				G g => Glyph(g.Name, g.C, x, y + 3, draw),
				Icon i => DrawIcon(i.Name, x, y + 1, draw),
				Chip c => ChipAt(c, x, y, draw),
				Per p => PerAt(p.What, x, y, draw),
				Note n => Write(n.Text, x, y + 1, Dim, 10, draw),
				_ => 0,
			} + 2;
		}
		return x - start - (tokens.Count > 0 ? 2 : 0);
	}

	float Glyph(string name, Color c, float x, float y, bool draw)
	{
		// the board's figures and moves are keywords: mots' pictograms, in their family's colour
		var keyword = name switch { "arrow" => "poussee", "turn" => "tourner", _ => name };
		if (Core.Content.KeywordText.IsKeyword(keyword))
			return draw ? Keywords.Chip(this, keyword, x, y) : Keywords.GlyphSize(keyword).X;
		if (name == "relic")
		{
			if (draw)
			{
				DrawCircle(new Vector2(x + 4, y + 4), 4.5f, c);
				DrawCircle(new Vector2(x + 4, y + 4), 3.5f, Panel2);
			}
			return 9;
		}
		if (draw)
			Glyphs.Draw(this, name, x, y, c);
		return Glyphs.Size(name).X;
	}

	float DrawIcon(string name, float x, float y, bool draw)
	{
		if (draw)
			DrawTextureRect(Ui.Icon(name), new Rect2(x, y, 10, 10), false, Dim);
		return 10;
	}

	float PerAt(string what, float x, float y, bool draw)
	{
		var w = Write("/", x, y + 1, Dim, 10, draw);
		if (what == "heart")
		{
			w += Write("10", x + w, y + 1, Dim, 10, draw);
			return w + 1 + Glyph("heart", Red, x + w + 1, y + 4, draw);
		}
		return w + 1 + Glyph(what, Dim, x + w + 1, y + 3, draw);
	}

	/// <summary>A value chip: +Base teal, +Mult gold, ×Mult big solid gold, AP gem, MP boot, push, HP, max HP boxed, gold, foes' HP.</summary>
	float ChipAt(Chip c, float x, float y, bool draw)
	{
		var sign = c.Amount >= 0 ? "+" : "-";
		var n = $"{sign}{Math.Abs(c.Amount)}";
		if (c.Kind == "times")
		{
			var label = $"×{c.Amount}";
			var tw = Ui.Pixel.GetStringSize(label, HorizontalAlignment.Left, -1, 20).X;
			if (draw)
			{
				R(x - 1, y - 1, tw + 8, 22, new Color(Gold, 0.35f));
				R(x, y, tw + 6, 20, Gold);
				Write(label, x + 3, y + 1, Ink, 20, true, shadow: false);
			}
			return tw + 6;
		}
		var (border, fill, glyph, gc) = c.Kind switch
		{
			"base" => (Teal, TealFill, "", Teal),
			"mult" => (Gold, MultFill, "", Gold),
			"ap" => (Gold, Panel2, "gem", Gold),
			"mp" => (Blue, Panel2, "boot", Blue),
			"push" => (Text, Panel2, "arrow", Text),
			"range" => (Gold, Panel2, "range", Gold),
			"hp" => (Panel2, Panel2, "heart", Red),
			"maxhp" => (c.Amount < 0 ? Red : Heal, Panel2, "heart", c.Amount < 0 ? Red : Heal),
			"heal" => (Heal, Panel2, "heart", Heal),
			"gold" => (Gold, Panel2, "coin", Gold),
			_ => (Red, Panel2, "skull", Red),
		};
		if (c.Kind == "foes")
			n = $"+{c.Amount}%";
		var textW = Ui.Pixel.GetStringSize(n, HorizontalAlignment.Left, -1, 10).X;
		var gw = glyph == "" ? 0 : Glyphs.Size(glyph).X + 1;
		var w = textW + gw + 5;
		if (draw)
		{
			R(x, y, w, 14, border);
			R(x + 1, y + 1, w - 2, 12, fill);
			Write(n, x + 2, y + 2, c.Kind == "hp" ? Red : Text, 10, true);
			if (glyph != "")
				Glyphs.Draw(this, glyph, x + 3 + textW, y + 7 - Glyphs.Size(glyph).Y / 2, gc);
		}
		return w;
	}

	float Write(string text, float x, float y, Color c, int size, bool draw = true, bool shadow = true)
	{
		var font = Ui.Pixel;
		var tw = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
		if (!draw)
			return tw;
		var at = new Vector2(MathF.Round(x), MathF.Round(y + size * 0.8f));
		if (shadow)
			DrawString(font, at + new Vector2(1, 1), text, HorizontalAlignment.Left, -1, size, new Color(0, 0, 0, 0.8f));
		DrawString(font, at, text, HorizontalAlignment.Left, -1, size, c);
		return tw;
	}

	void R(float x, float y, float w, float h, Color c) => DrawRect(new Rect2(x, y, w, h), c);
}
