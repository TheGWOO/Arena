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
		if (Shadow)
			R(0, 3, w, h, new Color(0, 0, 0, 0.45f));
		R(0, 0, w, h, Rim);
		R(1, 1, w - 2, h - 2, Panel2);
		R(1, 1, w - 2, 1, new Color(1, 1, 1, 0.08f));
		switch (shown)
		{
			case Shown.Relic when relic is { } r:
				Medallion(r.Rare ? Gold : Rim2, Box);
				DrawTextureRect(Ui.RelicIcon(r), new Rect2(25, 13, 32, 32), false, Text);
				Code(Lines(r));
				Archetypes.Enamel(this, r.Zones, new Rect2(0, 0, w, h));
				if (r.Rare)
					Tactile.Studs(this, new Rect2(0, 0, w, h));
				break;
			case Shown.Pact when pact is { } p:
				Medallion(Red, RedFill);
				DrawTextureRect(Ui.Icon("drop"), new Rect2(29, 17, 24, 24), false, Red);
				Code([PactLine(p)]);
				break;
			case Shown.Pack when pack is { } k:
				Pack(k);
				if (k.Zone != "")
					Archetypes.Enamel(this, [k.Zone], new Rect2(0, 0, w, h));
				if (k.Rare)
					Tactile.Studs(this, new Rect2(0, 0, w, h));
				break;
		}
	}

	void Medallion(Color rim, Color fill)
	{
		var c = new Vector2(41, 29);
		DrawCircle(c, 20, rim);
		DrawCircle(c, 19, fill);
	}

	void Pack(PackDef k)
	{
		var rim = k.Rare ? Gold : Rim2;
		for (var i = 2; i >= 0; i--)
		{
			var x = 23 + i * 4;
			var y = 10 + i * -2 + 4;
			R(x, y, 30, 36, rim);
			R(x + 1, y + 1, 28, 34, Box);
		}
		// what it holds: a square (spells), a round (relics), both (any)
		var mid = new Vector2(38, 32);
		if (k.Kind != "relic")
			R(mid.X - 8, mid.Y - 5, 8, 8, Text);
		if (k.Kind != "spell")
			DrawCircle(new Vector2(mid.X + 6, mid.Y - 1), 4, Text);
		var label = $"1/{k.Size}";
		var tw = Ui.Pixel.GetStringSize(label, HorizontalAlignment.Left, -1, 20).X;
		Write(label, (SpellPlate.PlateSize.X - tw) / 2, SpellPlate.IsShort(height) ? 54 : 60, Text, 20);
	}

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
					TriggerEvent.Teleported => [new Icon("wind")],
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
		if (p.Gain == "relic")
			line.Add(new G("relic", Text));
		else if (p.Gain == "upgrade")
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
		var y = tight ? 54f : 60f;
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
