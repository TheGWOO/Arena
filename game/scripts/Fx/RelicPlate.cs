using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>A round impression for a relic, a hanging banner for a pact, a fan for a pack.</summary>
[GlobalClass]
public sealed partial class RelicPlate : Plate
{
	enum Shown { None, Relic, Pact, Pack }

	Shown shown;
	RelicDef? relic;
	Texture2D? print;
	PactDef? pact;
	PackDef? pack;
	int stacks;

	static readonly Color Coral = new("ff8974"), Ruby = new("e8322b"), Paper = new("fff1c1");
	static readonly Color Mount = new("170f22"), Bronze = new("b76a65");

	internal override Vector2 PictureBand => new(0, shown switch
	{
		Shown.Pack => FanY + 22,
		Shown.Pact => 46,
		_ => Disc.Y + Radius,
	});

	public void Setup(RelicDef r, int stacks = 0)
	{
		print = Prints.Get(r.Id);
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		(relic, this.stacks, shown) = (r, stacks, Shown.Relic);
		Changed();
	}

	public void SetupPact(PactDef p)
	{
		(pact, shown) = (p, Shown.Pact);
		Changed();
	}

	public void SetupPack(PackDef p)
	{
		(pack, shown) = (p, Shown.Pack);
		Changed();
	}

	public override void _Draw()
	{
		switch (shown)
		{
			case Shown.Relic when relic is { } r:
				Medallion(r);
				break;
			case Shown.Pact when pact is { } p:
				Banner(p);
				break;
			case Shown.Pack when pack is { } k:
				Fan(k);
				break;
		}
	}

	static Color Metal(Tactile.Tier tier) => tier switch
	{
		Tactile.Tier.Common => Bronze,
		Tactile.Tier.Uncommon => Tactile.TierColour(tier),
		_ => Gold,
	};

	// The medal breaks the top edge. Keep its silhouette plain enough to read at 18 px on the bar.
	float Radius => Wide ? MathF.Min(40, MathF.Floor((Height - 104) / 2)) : MathF.Min(24, MathF.Floor((Height - 72) / 2));
	Vector2 Disc => new(Width / 2, Radius + 2);

	void Sheet(float top, float w, Tactile.Tier tier)
	{
		var rim = Metal(tier);
		var h = Height - top;
		if (Shadow)
			Hud.RoundBox(this, 0, top + 2, w, h, new Color(0, 0, 0, .45f));
		Hud.RoundBox(this, 0, top, w, h, rim);
		Hud.RoundBox(this, 1, top + 1, w - 2, h - 2, SpellFace, 2);
		if (tier >= Tactile.Tier.Rare)
		{
			Hud.RoundBox(this, 2, top + 2, w - 4, h - 4, rim.Darkened(.45f), 1);
			Hud.RoundBox(this, 3, top + 3, w - 6, h - 6, SpellFace, 1);
		}
	}

	void Medallion(RelicDef r)
	{
		var tier = TierOf(r.Rarity);
		var rim = Metal(tier);
		Sheet(MathF.Round(Radius * .62f), Width, tier);
		var c = Disc;
		DrawCircle(c, Radius + 1, rim, true, -1, true);
		DrawCircle(c, Radius, Mount, true, -1, true);
		if (print is not null)
			DrawPrint(this, r.Id, print, c, Radius - 1);
		else
			Emblem(this, Art.RelicEmblem(r), c - new Vector2(9, 9), 1);

		var bottom = c.Y + Radius;
		var rule = bottom + (Wide ? 29 : 18);
		var pad = Wide ? 9 : 5;
		var room = Width - 2 * pad;
		var valueY = rule + (Wide ? 17 : 10);
		var y = valueY + (Wide ? 18 : 12);
		Letter(r.Name, 4, bottom + (Wide ? 14 : r.Grows ? 8 : 9), Width - 8, Wide ? 16 : 11, Text, true);
		Divider(r, pad, rule, room);

		var effect = Read(r, Rules, stacks);
		Letter(effect.Value, pad, valueY, room, Wide ? 19 : 13, Teal, true);
		Letter(effect.First, pad, y, room, Wide ? 13 : 10, effect.Cost ? Coral : Text, true, Hud.Detail);
		Letter(effect.Second, pad, y + (Wide ? 15 : 10), room, Wide ? 13 : 10, Text, true, Hud.Detail);
		Tactile.Seal(this, Width / 2, Height, tier);
	}

	void Divider(RelicDef r, float x, float y, float room)
	{
		// Inlay the tally in the rule, leaving both the name and the drawing clear.
		var gap = 0f;
		if (r.Effects.FirstOrDefault(e => e.Grow is not null) is { } growth)
		{
			var label = growth.Kind == EffectKind.Times
				? "Cumul de run"
				: $"Cumul · {Hud.GrownLabel(r, stacks) ?? "0"}";
			var size = Wide ? 11 : 8;
			gap = MathF.Min(room, MathF.Ceiling(Hud.Detail.GetStringSize(label, fontSize: size).X) + 6);
			Letter(label, x, y, room, size, Gold, true, Hud.Detail);
		}
		var side = MathF.Floor((room - gap) / 2);
		var ink = new Color("473044");
		R(x, y, side, 1, ink);
		R(x + room - side, y, side, 1, ink);
		var left = gap == 0 ? r.Zones.Count : (r.Zones.Count + 1) / 2;
		var step = MathF.Min(7, MathF.Floor((gap == 0 ? room : side) / Math.Max(1, left)));
		for (var i = 0; i < r.Zones.Count && step >= 2; i++)
		{
			var offset = i < left ? i * step : room - (r.Zones.Count - i) * step;
			R(x + offset, y, step - 1, 1, Archetypes.Colour(r.Zones[i]));
		}
	}

	internal static void DrawPrint(CanvasItem canvas, string id, Texture2D print, Vector2 centre, float radius)
	{
		// Diagonal blades and square silhouettes need more air at the corners of a round mount.
		var fit = id switch
		{
			"quilles" or "dague" or "execution" or "frenesie" or "pas_leger" or "tellurique"
				or "ossuaire" or "affutage" => .77f,
			"elan" or "curee" or "crescendo" or "lame_lourde" or "meche_courte" or "detonateur"
				or "sol_vivant" or "patience" or "sablier" or "tableau_de_chasse" or "colosse" => .83f,
			_ => .90f,
		};
		var edge = Vector2.One * (radius * fit);
		Prints.Draw(canvas, print, new Rect2(centre - edge, edge * 2));
	}

	void Banner(PactDef p)
	{
		var w = Width;
		var h = Height;
		Vector2[] Edge(float i) => [new(2 + i, 1), new(w - 2 - i, 1), new(w - 2 - i, h - i),
			new(w / 2, h - 6 - i), new(2 + i, h - i)];
		DrawColoredPolygon(Edge(0), new Color("b44944"));
		DrawColoredPolygon(Edge(1), PactFace);
		Hud.RoundBox(this, 0, 0, w, 3, Gold, 1);
		// A single cut ruby with a watching eye.
		DrawSetTransform(new Vector2(w / 2, 26));
		DrawColoredPolygon([new(0, -18), new(17, 0), new(0, 18), new(-17, 0)], Ruby);
		DrawColoredPolygon([new(-17, 0), new(0, -18), new(-4, -5)], Gold);
		DrawColoredPolygon([new(17, 0), new(0, 18), new(4, 5)], new Color("a11937"));
		DrawColoredPolygon([new(-13, 0), new(-4, -5), new(4, -5), new(13, 0), new(4, 5), new(-4, 5)], Paper);
		DrawColoredPolygon([new(0, -7), new(4, 0), new(0, 7), new(-4, 0)], Ink);
		DrawSetTransform(Vector2.Zero);
		var cost = p.Hp > 0 ? $"-{p.Hp} PV" : p.MaxHp > 0 ? $"-{p.MaxHp} PV max" : $"+{p.EnemyHp}% PV";
		var gift = p.Gold > 0 ? $"+{p.Gold} or" : p.Gain == Reward.Relic ? "Relique" : "Forge";
		var y = 44 + (h - 50) * .28f;
		Letter(cost, 6, p.EnemyHp > 0 ? y - 5 : y, w - 12, 12, Coral, true);
		if (p.EnemyHp > 0)
			Letter("aux ennemis", 6, y + 6, w - 12, 10, Coral, true, Hud.Detail);
		R(12, MathF.Round(44 + (h - 50) * .54f), w - 24, 1, Rim);
		Letter(gift, 6, 44 + (h - 50) * .76f, w - 12, 15, Gold, true);
	}

	float FanY => Short ? 29 : 37;

	void Fan(PackDef k)
	{
		var tier = TierOf(k.Rarity);
		var metal = k.Rare ? Gold : k.Zone == "" ? Text : Archetypes.Colour(k.Zone).Lerp(Text, .35f);
		var w = Width - 4;
		for (var i = 2; i > 0; i--)
		{
			var x = 2 * i;
			Hud.RoundBox(this, x, 4 - x, w, Height - 4, Rim);
			Hud.RoundBox(this, x + 1, 5 - x, w - 2, Height - 6, Mount, 2);
		}
		Sheet(4, w, tier);
		var n = Math.Max(1, k.Size);
		var mid = (n - 1) / 2f;
		foreach (var i in Enumerable.Range(0, n).OrderByDescending(i => MathF.Abs(i - mid)))
		{
			var side = (i - mid) / MathF.Max(.7f, mid);
			var y = FanY + 4 * MathF.Abs(side);
			DrawSetTransform(new Vector2(w / 2 + side * 13, y), side * .32f);
			R(-12, -18, 24, 37, Ink);
			R(-11, -17, 22, 34, metal);
			R(-10, -16, 20, 32, i == n / 2 ? new Color("ac2037") : new Color("63203b"));
			DrawCircle(new Vector2(0, -3), 8, Gold);
			R(-8, -1, 16, 1, Ink);
			R(-8, 2, 16, 1, Ink);
			DrawColoredPolygon([new(-8, 13), new(-3, 0), new(-9, -11), new(-3, -7), new(0, -2),
				new(9, -13), new(7, -5), new(2, 1), new(6, 1), new(0, 4)], Ink);
		}
		DrawSetTransform(Vector2.Zero);
		var kind = k.Kind switch
		{
			PackKind.Spell => "Sorts",
			PackKind.Relic => "Reliques",
			_ => k.Zone == "" ? "Mixte" : Archetypes.Name(k.Zone),
		};
		Letter(kind, 4, FanY + 35, w - 8, 13, metal, true);
		Letter($"1 sur {n}", 4, FanY + 50, w - 8, 11, Text, true, Hud.Detail);
		Tactile.Seal(this, w / 2, Height, tier);
	}


	readonly record struct Reading(string Value, string First = "", string Second = "", bool Cost = false);

	/// <summary>Exercise the grammar and the line widths in the smallest shop slot.</summary>
	public static void Measure(RelicDef r, Rules rules)
	{
		var effect = Read(r, rules);
		if (Heading.GetStringSize(r.Name, fontSize: 8).X > PlateSize.X - 8 ||
			Heading.GetStringSize(effect.Value, fontSize: 8).X > PlateSize.X - 10 ||
			Hud.Detail.GetStringSize(effect.First, fontSize: 8).X > PlateSize.X - 10 ||
			Hud.Detail.GetStringSize(effect.Second, fontSize: 8).X > PlateSize.X - 10)
			Missed($"relic line too long on {r.Id}", false);
	}

	static Reading Read(RelicDef r, Rules rules, int stacks = 0)
	{
		// Two consequences of one event stay together. Sacrifices get their own line.
		if (r.Effects is [{ Kind: EffectKind.Stat } gain, { Kind: EffectKind.Stat, Stat: Stat.MaxHp } cost])
			return new(Attribute(gain).Value, $"{cost.Amount} PV max", Cost: true);
		if (r.Effects is [{ Kind: EffectKind.On, Do: TriggerAction.GainAp } ap,
			{ Kind: EffectKind.On } extra] && ap.Event == extra.Event)
		{
			if (ap.Event == TriggerEvent.KilledFromBehind && extra.Do == TriggerAction.GainMp)
				return new($"+{ap.Amount} PA · +{extra.Amount} PM", "par ennemi tué", "de dos");
			if (ap.Event == TriggerEvent.Killed && extra.Do == TriggerAction.AddMult)
				return new($"+{ap.Amount} PA · +{extra.Amount} Mult", "du tour", "par ennemi tué");
		}
		if (r.Effects is not [var e])
			return Missed($"compound relic {r.Id}", new Reading("?"));

		return e.Kind switch
		{
			EffectKind.Stat => Attribute(e),
			EffectKind.On => Trigger(e),
			EffectKind.Base or EffectKind.Mult or EffectKind.Times => Bonus(e, rules, stacks),
			EffectKind.CollisionFigure => new($"{e.Amount} Base / case", "perdue en collision", $"de +{rules.FigureMult} à +{rules.FigureMult * 2} Mult"),
			EffectKind.Runes => new($"{e.Amount} Base", "runes laissées", "par tes zones"),
			EffectKind.PushTurns => new("Dos offert", "par toute cible", "que tu pousses"),
			EffectKind.BlastPush => new($"Pousse de {e.Amount}", "à l’explosion", "hors diagonales"),
			EffectKind.BlastSafe => new("Immunité", "aux explosions"),
			EffectKind.RangedPush => new($"Pousse de {e.Amount}", "à distance hors", "poussée/attraction"),
			EffectKind.Crossing => new("Traverse", "vise au-delà", "1 fois par tour"),
			EffectKind.Ricochet => new("1 rebond", "par tour, de loin", "ou sur la proie"),
			EffectKind.ImpactBlast => new("Explosion", "rocher ou caisse", "percuté"),
			EffectKind.ImpactMark => new("Proie", "à la collision", "avant les dégâts"),
			EffectKind.PreyBlast => new("Explosion", "à la mort", "de la proie"),
			EffectKind.PreyPasses => new("Proie tuée", "marque l’ennemi", "le plus proche"),
			EffectKind.PreyExposed => new("Proie de dos", "de tous les côtés"),
			EffectKind.ApCarry => new($"{e.Amount} PA max", "inutilisés gardés", "au tour suivant"),
			EffectKind.MultCarry => new($"{e.Amount}% du Mult", "du tour gardés", "au tour suivant"),
			_ => Missed($"relic effect {e.Kind}", new Reading("?")),
		};
	}

	static Reading Attribute(RelicEffect e) => e.Stat switch
	{
		Stat.ActionPoints => new($"+{e.Amount} PA", "par tour"),
		Stat.MovementPoints => new($"+{e.Amount} PM", "par tour"),
		Stat.MaxHp => new($"+{e.Amount} PV max"),
		Stat.Push => new($"+{e.Amount} case", "en poussée ou", "en attraction"),
		Stat.Range => new($"+{e.Amount} portée", "pour les sorts", "à distance"),
		_ => Missed($"relic stat {e.Stat}", new Reading("?")),
	};

	static Reading Trigger(RelicEffect e)
	{
		var gain = e.Do switch
		{
			TriggerAction.GainAp => $"+{e.Amount} PA",
			TriggerAction.GainMp => $"+{e.Amount} PM",
			TriggerAction.AddMult => $"+{e.Amount} Mult du tour",
			TriggerAction.Heal => $"+{e.Amount} PV",
			TriggerAction.PushOn => $"Pousse de {e.Amount}",
			TriggerAction.PlaceRock => "Un rocher",
			_ => Missed($"relic action {e.Do}", "?"),
		};
		return e.Event switch
		{
			TriggerEvent.Killed when e.Do == TriggerAction.PlaceRock => new(gain, "à la place de", "l’ennemi tué"),
			TriggerEvent.Killed => new(gain, "par ennemi tué"),
			TriggerEvent.KilledFromBehind => new(gain, "par ennemi tué", "de dos"),
			TriggerEvent.Teleported => new(gain, "après chaque", "téléport"),
			TriggerEvent.Collided => new(gain, "la cible heurtée", "en collision"),
			TriggerEvent.Exploded => new(gain, "par explosion", "si ennemi touché"),
			TriggerEvent.Cast => new(gain, "par sort lancé"),
			TriggerEvent.Rune => new(gain, "par frappe", "de rune"),
			TriggerEvent.KilledPrey => new(gain, "par proie tuée"),
			_ => Missed($"relic trigger {e.Event}", new Reading("?")),
		};
	}

	static Reading Bonus(RelicEffect e, Rules rules, int stacks)
	{
		var n = e.Grow?.By ?? e.Amount;
		var gain = e.Kind switch
		{
			EffectKind.Base => $"+{n} Base",
			EffectKind.Mult => $"+{n} Mult",
			_ => $"×{e.Grown(stacks)} Mult",
		};
		if (e.Grow is { } growth)
		{
			if (growth.On == GrowOn.Boss)
				return e.Kind == EffectKind.Times
					? new(gain, $"+{n} par boss", "vaincu")
					: new(gain, "par boss vaincu", "pour la run");
			if (growth.On == GrowOn.Fight)
				return new(gain, "par combat", "pour la run");
			return (growth.Event, e.Tags) switch
			{
				(TriggerEvent.Killed, HitTag.None) => new(gain, "par ennemi tué", "pour la run"),
				(TriggerEvent.Collided, HitTag.Collision) => new(gain, "aux collisions", "par choc d’unités"),
				(TriggerEvent.Exploded, HitTag.Explosion) => new($"{gain} explosive", "par explosion", "si ennemi touché"),
				(TriggerEvent.KilledPrey, HitTag.Prey) => new(gain, "sur la proie", "par proie tuée"),
				(TriggerEvent.Cast, HitTag.Melee) => new(gain, "au corps à corps", "par sort lancé"),
				_ => Missed($"relic growth {growth.Event}", new Reading("?")),
			};
		}

		return (e.Per, e.Tags) switch
		{
			(Per.Distance, HitTag.Ranged) => new($"{gain} / case", "dès la première", "sur sort à distance"),
			(Per.MissingHp, HitTag.None) => new(gain, $"par {rules.MissingHpStep} PV", "manquants"),
			(Per.MpLeft, HitTag.None) => new(gain, "par PM restant"),
			(Per.AdjacentEnemies, HitTag.None) => new(gain, "par ennemi", "à ton contact"),
			(Per.None, HitTag.Far) => new(gain, $"à {rules.FarDistance} cases", "ou plus"),
			(Per.None, HitTag.Back) => new(gain, "de dos"),
			(Per.None, HitTag.Melee) => new(gain, "au corps à corps"),
			(Per.None, HitTag.Ranged) => new(gain, "à distance"),
			(Per.None, HitTag.Rune) => new(gain, "sur les runes"),
			(Per.None, HitTag.Prey) => new(gain, "sur la proie"),
			(Per.None, HitTag.Slowed) => new(gain, "sur cible", "entravée"),
			(Per.None, HitTag.Delayed) => new(gain, "sur les coups", "différés"),
			(Per.None, HitTag.Explosion) => new(gain, "sur explosion"),
			(Per.None, HitTag.Collision) => new(gain, "sur collision"),
			(Per.None, HitTag.None) => new(gain),
			_ => Missed($"relic bonus {e.Per} {e.Tags}", new Reading("?")),
		};
	}
}
