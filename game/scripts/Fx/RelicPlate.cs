using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A relic's plate, the twin of <see cref="SpellPlate"/> (82×122): the round medallion (gold rim if rare), name and effect
/// in plain language, with a shorthand for long effects and the plate's frame in enamel. Also the shop's pact (a banner on
/// its rod, a cut ruby, cost over gain) and pack (stacked plates, "1/3"). The full sentence stays in the hover. The shop's
/// plates are shorter, their code lines closer.
/// </summary>
[GlobalClass]
public sealed partial class RelicPlate : Plate
{
	enum Shown { None, Relic, Pact, Pack }

	Shown shown;
	RelicDef? relic;
	Texture2D? print;

	public static string PrintPath(string id) => $"res://art/prints/relics/{id}.png";
	PactDef? pact;
	PackDef? pack;
	internal override Vector2 PictureBand => new(0, shown == Shown.Pack ? FanY + 27 : Disc.Centre.Y + Disc.Radius);

	/// <summary>A relic; a growing one shows its amount after <paramref name="stacks"/> growths (0 in an offer).</summary>
	public void Setup(RelicDef r, int stacks = 0)
	{
		var path = PrintPath(r.Id);
		print = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		Show(Shown.Relic, () => (relic, this.stacks) = (r, stacks));
	}

	int stacks;

	/// <summary>A pact: what it costs (HP, max HP, a harder next fight) › what it gives (gold, a relic, an upgrade).</summary>
	public void SetupPact(PactDef p) => Show(Shown.Pact, () => pact = p);

	/// <summary>A pack: pick one of its size, spells or relics, of one archetype or any.</summary>
	public void SetupPack(PackDef p) => Show(Shown.Pack, () => pack = p);

	void Show(Shown what, Action set)
	{
		shown = what;
		set();
		Changed();
	}

	static readonly Color MultFill = new("3a2c0e"), Blue = new("79aee8");

	// ---- a code: pieces laid on a line ----

	abstract record Piece;
	sealed record G(string Name, Color C) : Piece;
	sealed record Icon(string Name) : Piece;
	sealed record Chip(string Kind, int Amount) : Piece;
	sealed record Per(string What) : Piece;
	sealed record Note(string Text) : Piece;

	public override void _Draw()
	{
		var (w, h) = (Width, Height);
		switch (shown)
		{
			case Shown.Relic when relic is { } r:
				// a medal: the plate's corners cut, the medallion and its emblem in colour
				var tier = TierOf(r.Rarity);
				var rare = tier >= Tactile.Tier.Rare;
				Body(Medal, r.Zones, rare: rare, face: rare ? RareFace : RelicFace, fillet: tier == Tactile.Tier.Uncommon ? Steel : null);
				Medallion(rare ? Gold : tier == Tactile.Tier.Uncommon ? Silver : Ring, MedalFace, rare);
				if (print is null)
					Emblem(Art.RelicEmblem(r));
				Caption(r.Name, Disc.Centre.Y + Disc.Radius + (Wide ? 15 : 7), rare ? Gold : Text, title: true);
				if (!Sentence(r))
					Code(Lines(r, Rules, stacks));
				Tactile.Corners(this, new Rect2(0, Shoulder, w, h - Shoulder), tier);
				Tactile.Seal(this, w / 2, h, tier);
				break;
			case Shown.Pact when pact is { } p:
				// a contract: a banner, its foot cut in a V
				Body(Banner, [], PactRim, face: PactFace);
				Rod();
				PactRuby();
				var cost = p.Hp > 0 ? $"-{p.Hp} PV" : p.MaxHp > 0 ? $"-{p.MaxHp} PV MAX" : $"+{p.EnemyHp}% PV";
				var gift = p.Gold > 0 ? $"+{p.Gold} OR" : p.Gain == Reward.Relic ? "RELIQUE" : "FORGE";
				var penalty = new Color("ff8974");
				Letter(cost, 6, p.EnemyHp > 0 ? 56 : 61, w - 12, 12, penalty, true);
				if (p.EnemyHp > 0)
					Letter("ennemis", 6, 67, w - 12, 10, penalty, true, Hud.Detail);
				Letter(gift, 6, 83, w - 12, 15, Gold, true);
				break;
			case Shown.Pack when pack is { } k:
				// a stack: two sheets behind the front one
				var kt = TierOf(k.Rarity);
				Body(Stack, k.Zone == "" ? [] : [k.Zone], rare: kt >= Tactile.Tier.Rare, fillet: kt == Tactile.Tier.Uncommon ? Steel : null, face: k.Kind switch
				{
					PackKind.Spell => SpellFace,
					PackKind.Relic => RelicFace,
					_ => Panel2,
				});
				Pack(k);
				Tactile.Corners(this, new Rect2(0, StackStep * 2, w - StackStep * 2, h - StackStep * 2), kt);
				Tactile.Seal(this, (w - StackStep * 2) / 2, h, kt);
				break;
		}
	}

	const float Notch = 9, StackStep = 3, RodH = 4;

	static readonly Color MedalFace = new("321829"), RareFace = new("341425"), RareGlow = new("602e29"), Ring = new("d27d50"), Silver = new("6fb4d0"), Steel = new("9cdcf0"),
		PactRim = new("f0573f");

	/// <summary>A silhouette, inset by <c>i</c> pixels.</summary>
	delegate Vector2[] Outline(float w, float h, float i);

	/// <summary>Where a relic's body begins: its round head rises above it.</summary>
	float Shoulder => Wide ? 23 : Short ? 12 : 14;

	/// <summary>
	/// A relic: a sheet whose round head (the medallion's rim) rises above its top edge, so it reads apart from a
	/// spell's straight sheet in grey and as a thumbnail (pixel's silhouette).
	/// </summary>
	Vector2[] Medal(float w, float h, float i)
	{
		var (c, r, _) = Disc;
		var head = r + 3 - i;
		var top = Shoulder + i;
		var dy = c.Y - top;
		var dx = MathF.Sqrt(MathF.Max(0, head * head - dy * dy));
		var from = MathF.Atan2(-dy, -dx);
		var to = MathF.Atan2(-dy, dx);
		var points = new List<Vector2> { new(i, h - i), new(i, top) };
		const int steps = 24;
		for (var k = 0; k <= steps; k++)
		{
			var t = from + (to - from) * k / steps;
			points.Add(new Vector2(c.X + head * MathF.Cos(t), c.Y + head * MathF.Sin(t)));
		}
		points.Add(new Vector2(w - i, top));
		points.Add(new Vector2(w - i, h - i));
		return [.. points];
	}

	/// <summary>A pact: a banner hanging from its rod, its foot cut in a V.</summary>
	static Vector2[] Banner(float w, float h, float i) =>
		[new(3 + i, 2 + i), new(w - 3 - i, 2 + i), new(w - 3 - i, h - i), new(w / 2, h - Notch - i), new(3 + i, h - i)];

	/// <summary>The banner's rod across the top, its two gold knobs.</summary>
	void Rod()
	{
		var w = Width;
		R(0, 0, w, RodH, Ring);
		R(3, 0, w - 6, 1, Gold);
		R(3, RodH - 1, w - 6, 1, Rim);
		R(0, 0, 3, RodH + 2, Gold);
		R(w - 3, 0, 3, RodH + 2, Gold);
	}

	// A watchful eye carved into the blood ruby. Separate strokes leave strips of unprinted cloth.
	void PactRuby()
	{
		var centre = new Vector2(Width / 2, 29);
		var scarlet = new Color("e62633");
		var ember = new Color("ff672e");
		var wine = new Color("8c1834");
		for (int side = -1; side <= 1; side += 2)
		{
			DrawSetTransform(centre, 0, new Vector2(side, 1));
			Poly([new(8, -8), new(22, -11), new(33, -18), new(29, -9), new(14, -3)], scarlet);
			Poly([new(12, -8), new(24, -12), new(33, -18), new(28, -12)], Gold);
			Poly([new(14, -2), new(32, -9), new(27, -2), new(15, 2)], ember);
			Poly([new(13, 4), new(29, -1), new(23, 5), new(10, 8)], scarlet);
			Poly([new(9, 10), new(23, 7), new(15, 13), new(6, 14)], wine);
			Poly([new(8, 12), new(20, 8), new(14, 11)], Gold);
		}
		DrawSetTransform(centre);
		Poly([new(0, -20), new(15, 0), new(0, 20), new(-15, 0)], Gold);
		Poly([new(0, -18), new(13, 0), new(0, 18), new(-13, 0)], scarlet);
		Poly([new(-13, 0), new(0, -18), new(-1, -6)], ember);
		Poly([new(0, 18), new(-3, 5), new(13, 0)], wine);
		Poly([new(-12, 0), new(-3, -6), new(4, -5), new(12, 0), new(3, 6), new(-4, 5)], Ink);
		Poly([new(-10, 0), new(-2, -4), new(3, -4), new(10, 0), new(2, 4), new(-3, 4)], Gold);
		Poly([new(0, -6), new(3, 0), new(0, 6), new(-3, 0)], Ink);
		R(-3, -3, 2, 2, Text);
		Poly([new(-10, -5), new(-1, -17), new(-4, -10)], Text);
		DrawSetTransform(Vector2.Zero);
	}

	/// <summary>The front sheet of a stack, down and left; the two behind peek out up and right.</summary>
	static Vector2[] Stack(float w, float h, float i)
	{
		var d = StackStep * 2;
		return [new(i, d + i), new(w - d - i, d + i), new(w - d - i, h - i), new(i, h - i)];
	}

	/// <summary>
	/// The plate's body in its silhouette: the shadow (when not held), the rim, the enamel (one archetype all round,
	/// two split left and right), the face, flat. A rare one has a gold fillet inside the enamel and a warmer
	/// face, so it draws the eye before the hand comes.
	/// </summary>
	void Body(Outline shape, IReadOnlyList<string> zones, Color? rim = null, bool rare = false, Color? face = null, Color? fillet = null)
	{
		var front = face ?? Panel2;
		var (w, h) = (Width, Height);
		if (shape == Stack)
		{
			for (var k = 2; k >= 1; k--)
			{
				var by = new Vector2(StackStep * k, -StackStep * k);
				Poly(Shift(Stack(w, h, 0), by), Rim);
				Poly(Shift(Stack(w, h, 1), by), Ui.Shade(front, 0.8f + 0.1f * (2 - k)));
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
		if (rare || fillet is not null)
		{
			Poly(shape(w, h, inner), fillet ?? Gold);
			inner += 2;
		}
		Poly(shape(w, h, inner), front);
	}

	static Vector2[] Shift(Vector2[] pts, Vector2 by) => pts.Select(p => p + by).ToArray();

	void Poly(Vector2[] pts, Color c) => DrawColoredPolygon(pts, c);

	/// <summary>Keep the small shop medallion clear of the name and the largest seal.</summary>
	(Vector2 Centre, int Radius, int Zoom) Disc => Wide && Width >= 120 ? (new(Width / 2, 48), 45, 4)
		: Wide ? (new(Width / 2, 44), 40, 4)
		: Short ? (new(Width / 2, 24), 22, 2)
		: (new(Width / 2, 32), 29, 3);

	/// <summary>An emblem in colour, 18×18 at the medallion's zoom, centred on it, over its shadow.</summary>
	void Emblem(Texture2D tex)
	{
		var (c, _, z) = Disc;
		Emblem(this, tex, c - new Vector2(9, 9) * z, z);
	}

	internal static void DrawPrint(CanvasItem canvas, Texture2D print, Vector2 centre, float radius)
	{
		// A circular UV crop leaves the round metal lip visible at every scale.
		const int steps = 64;
		var points = new Vector2[steps];
		var uv = new Vector2[steps];
		for (var i = 0; i < steps; i++)
		{
			var axis = Vector2.Right.Rotated(MathF.Tau * i / steps);
			points[i] = centre + axis * radius;
			uv[i] = (Vector2.One + axis) / 2;
		}
		canvas.DrawColoredPolygon(points, Colors.White, uv, print);
	}

	/// <summary>A struck metal lip and paired cuts, with a dark margin around the printed image.</summary>
	void Medallion(Color rim, Color fill, bool rare = false)
	{
		var (c, r, _) = Disc;
		var wing = Width / 2 - r - 6;
		var light = rim.Lerp(Text, 0.6f);
		for (int side = -1; side <= 1; side += 2)
		{
			DrawSetTransform(c, 0, new Vector2(side, 1));
			Poly([new(r - 1, -3), new(r + wing, -7), new(r + wing - 3, -2), new(r - 1, 0)], rim);
			Poly([new(r - 1, 1), new(r + wing - 2, 0), new(r + wing - 6, 4), new(r - 1, 4)], rim.Darkened(0.25f));
			Poly([new(r - 1, 6), new(r + wing - 5, 6), new(r - 1, 9)], rim);
		}
		DrawSetTransform(Vector2.Zero);
		DrawCircle(c, r + 1, Ink);
		DrawCircle(c, r, rim);
		DrawCircle(c, r - 1, fill);
		if (shown == Shown.Relic && print is not null)
			DrawPrint(this, print, c, r - 1);
		else
			DrawCircle(c, r - 5, rare ? RareGlow : fill.Lerp(Text, 0.06f));
		DrawArc(c, r - 0.5f, 3.5f, 4.65f, 24, light, 1.5f, true);
		DrawArc(c, r - 0.5f, 0.5f, 1.4f, 24, rim.Darkened(0.4f), 1.5f, true);
		if (Wide)
			DrawCircle(c, r - 3, Ui.A(rim, 0.55f), false, 1);
	}

	float FanY => Short ? 33 : 42;

	/// <summary>One fan of sealed backs. Count the choices without suggesting any particular item is inside.</summary>
	void Pack(PackDef k)
	{
		var n = Math.Max(1, k.Size);
		var metal = k.Rare ? Gold : k.Zone == "" ? Text : Archetypes.Colour(k.Zone).Lerp(Text, 0.35f);
		var centre = (Width - StackStep * 2) / 2;
		var mid = (n - 1) / 2f;
		var spread = MathF.Max(1, mid);
		foreach (var i in Enumerable.Range(0, n).OrderByDescending(i => MathF.Abs(i - mid)))
		{
			var side = (i - mid) / spread;
			if (n == 2)
				side *= 1.5f;
			var y = FanY + 5 * MathF.Abs(side);
			DrawSetTransform(new Vector2(centre + side * 13, y), side * 0.32f);
			PrintBack(metal, i == n / 2);
		}
		DrawSetTransform(Vector2.Zero);
		var kind = k.Kind switch
		{
			PackKind.Spell => "Sorts",
			PackKind.Relic => "Reliques",
			_ => k.Zone == "" ? "Mixte" : Archetypes.Name(k.Zone),
		};
		Letter(kind, 4, FanY + 37, centre * 2 - 8, 13, metal, true);
		Letter($"1 sur {n}", 4, FanY + 51, centre * 2 - 8, 11, Text, true, Hud.Detail);
	}

	// A swallow cuts across a setting sun on the sealed backs. Directional cuts stay distinct at shop size.
	void PrintBack(Color metal, bool front)
	{
		var sky = front ? new Color("ad2430") : new Color("55203c");
		var sun = front ? Gold : new Color("ed7043");
		R(-14, -20, 28, 41, Ink);
		R(-13, -19, 26, 38, metal);
		R(-12, -18, 24, 36, sky);
		DrawCircle(new Vector2(1, -3), 9, sun);
		for (int i = 0; i < 4; i++)
			R(-9 + i, -3 + 2 * i, 19 - i, 1, sky);
		DrawColoredPolygon([new(-12, 14), new(-4, 2), new(-10, -11), new(-4, -7),
			new(0, -2), new(10, -15), new(7, -6), new(2, 0), new(6, -1), new(0, 4),
			new(-7, 16), new(-5, 6)], Ink);
		DrawColoredPolygon([new(-9, 10), new(2, -2), new(7, -2), new(2, 0), new(-3, 5)], Text);
		R(-10, 14, 4, 1, metal);
		R(3, 12, 7, 1, metal);
		R(1, 14, 9, 1, metal);
	}

	/// <summary>Show a whole thought. Long conditions and accumulated bonuses keep their shorthand and full hover.</summary>
	bool Sentence(RelicDef r)
	{
		if (stacks > 0)
			return false;
		var words = KeywordText.Plain(CardText.Relic(r)).TrimEnd('.').Replace(" : ", " · ")
			.Replace(", pour toute la run", " (cumul)").Split(' ');
		var font = Hud.Detail;
		var top = Disc.Centre.Y + Disc.Radius + (Wide ? 28 : 14);
		var room = Height - top - (TierOf(r.Rarity) == Tactile.Tier.Legendary ? 14 : 7);
		for (var size = Wide ? 13 : 10; size >= 8; size--)
		{
			var lines = new List<string>();
			var line = "";
			foreach (var word in words)
			{
				var next = line == "" ? word : $"{line} {word}";
				if (line != "" && font.GetStringSize(next, fontSize: size).X > Width - 10)
				{
					lines.Add(line);
					line = word;
				}
				else
					line = next;
			}
			lines.Add(line);
			var pitch = size + (Wide ? 2 : 1);
			if (lines.Count * pitch > room || lines.Any(l => font.GetStringSize(l, fontSize: size).X > Width - 10))
				continue;
			var y = MathF.Round(top + (room - lines.Count * pitch) / 2 + font.GetAscent(size));
			foreach (var text in lines)
			{
				DrawString(font, new Vector2(5, y), text, HorizontalAlignment.Center, Width - 10, size, Text);
				y += pitch;
			}
			return true;
		}
		return false;
	}

	// ---- the effects as lines of pieces ----

	/// <summary>Codes <paramref name="r"/>'s effects without drawing them (<see cref="Plate.Survey"/>).</summary>
	public static void Measure(RelicDef r, Rules rules) => _ = Lines(r, rules, 0);

	static List<List<Piece>> Lines(RelicDef r, Rules rules, int stacks)
	{
		var lines = new List<List<Piece>>();
		List<Piece>? last = null;
		string? lastTrigger = null;
		foreach (var e in r.Effects)
		{
			// a growing effect: what it gives now; not grown yet and starting at nothing, its step
			var amount = e.Grow is null ? e.Amount : stacks > 0 || e.Amount != 0 ? e.Grown(stacks) : e.Grow.By;
			var (trigger, result) = Code(e with { Amount = amount }, rules);
			// it grows: the grammar's mark, gold, then what makes it grow: "/" a boss, a fight, an event
			if (e.Grow is { } grow)
			{
				result.Add(new G("grandit", Gold));
				result.Add(new Per(grow.On switch
				{
					GrowOn.Boss => "boss",
					GrowOn.Fight => "flag",
					_ => grow.Event switch
					{
						TriggerEvent.Cast => "cast",
						TriggerEvent.Collided => "collision",
						TriggerEvent.Exploded => "explosion",
						TriggerEvent.Killed => "skull",
						TriggerEvent.KilledPrey => "proie",
						TriggerEvent.KilledFromBehind => "dos",
						TriggerEvent.Teleported => "teleport",
						TriggerEvent.Rune => "runes",
						var ev => Missed($"growth {ev}", "skull"),
					},
				}));
			}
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

	static (List<Piece> Trigger, List<Piece> Result) Code(RelicEffect e, Rules rules)
	{
		var trigger = new List<Piece>();
		foreach (var tag in e.Tags)
		{
			trigger.Add(tag switch
			{
				"dos" => new G("dos", Gold),
				"explosion" => new G("explosion", Dim),
				"collision" => new G("collision", Dim),
				"melee" => new G("contact", Text),
				"ranged" or "far" => new G("range", Text),
				"rune" => new G("rune", Dim),
				"proie" => new G("proie", Gold),
				"slowed" => new G("entrave", Dim),
				"delayed" => new G("differe", Dim),
				_ => Missed<Piece>($"relic tag {tag}", new Note(tag)),
			});
			if (tag == "far")
				trigger.Add(new Note($"{rules.FarDistance}+"));
		}
		var result = new List<Piece>();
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
					Stat.Range => "range",
					var s => Missed($"stat {s}", "range"),
				}, e.Amount));
				break;
			case EffectKind.CollisionFigure:
				trigger.Add(new G("collision", Dim));
				result.Add(new Chip("base", e.Amount));
				break;
			case EffectKind.Runes:
				trigger.Add(new G("runes", Text));
				result.Add(new Chip("base", e.Amount));
				break;
			case EffectKind.PushTurns:
				trigger.Add(new G("poussee", Dim));
				result.Add(new G("tourner", Gold));
				break;
			case EffectKind.On:
				trigger.AddRange(e.Event switch
				{
					TriggerEvent.Killed => [new G("skull", Text)],
					TriggerEvent.KilledFromBehind => [new G("skull", Text), new G("dos", Gold)],
					TriggerEvent.Teleported => [new G("teleport", Dim)],
					TriggerEvent.Collided => [new G("collision", Dim)],
					TriggerEvent.Exploded => [new G("explosion", Dim)],
					TriggerEvent.Cast => [new G("cast", Text)],
					TriggerEvent.Rune => [new G("runes", Text)],
					TriggerEvent.KilledPrey => [new G("skull", Text), new G("proie", Gold)],
					var ev => Missed<Piece[]>($"trigger {ev}", [new G("runes", Text)]),
				});
				result.Add(e.Do switch
				{
					TriggerAction.GainAp => new Chip("ap", e.Amount),
					TriggerAction.GainMp => new Chip("mp", e.Amount),
					TriggerAction.AddMult => new Chip("mult", e.Amount),
					TriggerAction.Heal => new Chip("heal", e.Amount),
					TriggerAction.PushOn => new Chip("push", e.Amount),
					TriggerAction.PlaceRock => new Icon("wall"),
					var a => Missed<Piece>($"action {a}", new Icon("wall")),
				});
				break;
			case EffectKind.BlastPush:
				// explosions push: explosion › push N
				trigger.Add(new G("explosion", Dim));
				result.Add(new Chip("push", e.Amount));
				break;
			case EffectKind.BlastSafe:
				// explosions spare you: explosion › the safe shield
				trigger.Add(new G("explosion", Dim));
				result.Add(new G("safe", Teal));
				break;
			case EffectKind.RangedPush:
				// a ranged strike pushes: range › push N
				trigger.Add(new G("range", Text));
				result.Add(new Chip("push", e.Amount));
				break;
			case EffectKind.PreyPasses:
				// the prey dies › the mark passes on
				trigger.AddRange([new G("skull", Text), new G("proie", Gold)]);
				result.AddRange([new G("arrow", Text), new G("proie", Gold)]);
				break;
			case EffectKind.PreyExposed:
				// the prey › struck as from behind
				trigger.Add(new G("proie", Gold));
				result.Add(new G("dos", Gold));
				break;
			case EffectKind.MultCarry:
				// at the next turn (the hourglass) › the Mult kept, N %
				trigger.Add(new G("differe", Dim));
				result.Add(new Chip("carry", e.Amount));
				break;
			case EffectKind.ApCarry:
				// at the next turn › the AP left, up to N
				trigger.Add(new G("differe", Dim));
				result.Add(new Chip("ap", e.Amount));
				break;
			default:
				Missed($"relic effect {e.Kind}", 0);
				break;
		}
		if (e.Per == Core.Content.Per.Distance)
			result.Add(new Per("range"));
		else if (e.Per == Core.Content.Per.MissingHp)
			result.Add(new Per("heart"));
		else if (e.Per == Core.Content.Per.MpLeft)
			result.Add(new Per("boot"));
		else if (e.Per == Core.Content.Per.AdjacentEnemies)
			result.Add(new Per("contact"));
		else if (e.Per != Core.Content.Per.None)
			Missed($"per {e.Per}", 0);
		return (trigger, result);
	}

	// ---- laying the code out ----

	/// <summary>Each line centred under the medallion; a line too wide breaks after its "›".</summary>
	void Code(List<List<Piece>> lines)
	{
		var rows = new List<List<Piece>>();
		foreach (var line in lines)
		{
			if (Lay(line, 0, 0, false) <= Width - 14)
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
		var tight = Short;
		// the lines centred in what the medallion leaves, so the plate's lower half is not a hole; twice the size when
		// they all fit, so the payoff reads from afar (the face's one big number)
		var (c, radius, _) = Disc;
		var top = c.Y + radius + (shown == Shown.Relic ? (Wide ? 28 : 16) : 4);
		// each row twice the size when it fits the width; all at 1 when they would not fit the height
		var scales = rows.Select(row =>
		{
			big = 2;
			var fits = Lay(row, 0, 0, false) <= Width - 8;
			big = 1;
			return fits ? 2 : 1;
		}).ToList();
		float RowH(int i) => (scales[i] == 2 ? 26 : rows[i].Any(t => t is Chip { Kind: "times" }) ? 24 : 19) - (tight ? 3 : 0);
		if (Enumerable.Range(0, rows.Count).Sum(RowH) - 4 > Height - 6 - top)
			scales = scales.Select(_ => 1).ToList();
		var total = Enumerable.Range(0, rows.Count).Sum(RowH) - 4;
		// A complicated effect belongs in the complete reading on hover. Never clip a condition.
		if (shown == Shown.Relic && total > Height - (relic is not null && TierOf(relic.Rarity) == Tactile.Tier.Legendary ? 14 : 5) - top)
		{
			Caption("Voir l’effet", top + 11, Dim);
			return;
		}
		var y = MathF.Round(Math.Max(top, top + (Height - 6 - top - total) / 2));
		for (var i = 0; i < rows.Count; i++)
		{
			big = scales[i];
			var width = Lay(rows[i], 0, 0, false);
			var tall = big == 2 || rows[i].Any(t => t is Chip { Kind: "times" });
			Lay(rows[i], MathF.Round((Width - width) / 2), y + (tall ? 0 : 3), true);
			y += RowH(i);
		}
		big = 1;
	}

	/// <summary>The code's scale while it is laid: 1, or 2 when it fits.</summary>
	int big = 1;

	/// <summary>A chip's height at the code's scale.</summary>
	float ChipH => big == 2 ? 24 : 14;

	/// <summary>Lays pieces from (x, y) and returns the width; draws only when <paramref name="draw"/>.</summary>
	float Lay(List<Piece> pieces, float x, float y, bool draw)
	{
		var start = x;
		foreach (var t in pieces)
		{
			x += t switch
			{
				G g => Glyph(g.Name, g.C, x, MathF.Round(y + (ChipH - 7 * big) / 2), draw),
				Icon i => DrawIcon(i.Name, x, y + 2 * big - 1, draw),
				Chip c => ChipAt(c, x, y, draw),
				Per p => PerAt(p.What, x, y, draw),
				Note n => Write(n.Text, x, y + ChipH / 2 - 6, Dim, 10, draw),
				_ => 0,
			} + 2;
		}
		return x - start - (pieces.Count > 0 ? 2 : 0);
	}

	float Glyph(string name, Color c, float x, float y, bool draw)
	{
		// the board's figures and moves are keywords: mots' pictograms, in their family's colour
		if (Core.Content.KeywordText.IsKeyword(name))
			return draw ? Keywords.Chip(this, name, x, y, scale: big) : Keywords.GlyphSize(name, big).X;
		// what a pact gives: its kind's token, as a door shows it
		if (name is "relic" or "upgrade")
		{
			var (tw, th) = (11 * big, 14 * big);
			if (draw)
				KindToken(this, name == "relic" ? Kind.Relic : Kind.Upgrade, new Rect2(x, MathF.Round(y + 3.5f * big - th / 2f), tw, th));
			return tw;
		}
		if (draw)
			Glyphs.Draw(this, name, x, y, c, big);
		return Glyphs.Size(name, big).X;
	}

	float DrawIcon(string name, float x, float y, bool draw)
	{
		if (draw)
			DrawTextureRect(Art.Icon(name), new Rect2(x, y, 10 * big, 10 * big), false, Text);
		return 10 * big;
	}

	float PerAt(string what, float x, float y, bool draw)
	{
		var ty = y + ChipH / 2 - 6;
		var gy = MathF.Round(y + (ChipH - 7 * big) / 2);
		var w = Write("/", x, ty, Dim, 10, draw);
		if (what == "heart")
		{
			w += Write("10", x + w, ty, Dim, 10, draw);
			return w + 1 + Glyph("heart", Red, x + w + 1, gy, draw);
		}
		if (what == "boss")
			return w + 1 + Glyph("skull", Red, x + w + 1, gy, draw);
		return w + 1 + Glyph(what, Text, x + w + 1, gy, draw);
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
			"mult" or "carry" => (Gold, MultFill, "", Gold),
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
		else if (c.Kind == "carry")
			n = $"{c.Amount}%";
		var font = 10 * big;
		var textW = Ui.Pixel.GetStringSize(n, HorizontalAlignment.Left, -1, font).X;
		var gw = glyph == "" ? 0 : Glyphs.Size(glyph, big).X + big;
		var w = textW + gw + 3 + 2 * big;
		if (draw)
		{
			R(x, y, w, ChipH, border);
			R(x + 1, y + 1, w - 2, ChipH - 2, fill);
			Write(n, x + 1 + big, y + 2, c.Kind == "hp" ? Red : Text, font, true);
			if (glyph != "")
				Glyphs.Draw(this, glyph, x + 1 + 2 * big + textW, MathF.Round(y + ChipH / 2 - Glyphs.Size(glyph, big).Y / 2f), gc, big);
		}
		return w;
	}
}
