using Godot;

namespace Arena.Game.Fx;

/// <summary>The game's art loaded by name: sprites, icons and emblems, each held for the game's life.</summary>
static class Art
{
	/// <summary>A sprite, held for the game's life: a texture only drawn, never kept, would be freed under the drawing.</summary>
	public static Texture2D Sprite(string kind) => Held($"res://art/sprites/{kind}.png");

	public static bool HasSprite(string kind) => ResourceLoader.Exists($"res://art/sprites/{kind}.png");

	/// <summary>
	/// A figurine's poses, if drawn (tools/art): three frames side by side, each the sprite's size: rest, breath, lunge.
	/// </summary>
	public static Texture2D? Poses(string kind) =>
		ResourceLoader.Exists($"res://art/sprites/anim/{kind}.png") ? Held($"res://art/sprites/anim/{kind}.png") : null;

	/// <summary>The figurine of an enemy or object of the content, by its id.</summary>
	public static string SpriteOf(string id) => HasSprite(id) ? id : "dummy";

	/// <summary>A hero's figurine: its own (the Rôdeur's), or the first hero's, drawn as "hero" (the Bretteur).</summary>
	public static string HeroSprite(string id) => HasSprite(id) ? id : "hero";

	static string PortraitPath(string kind) => $"res://art/portraits/{kind}.png";
	static readonly Dictionary<string, Texture2D> portraits = [];

	/// <summary>One portrait per hero, keyed by the figurine name from <see cref="HeroSprite"/>.</summary>
	public static Texture2D Portrait(string kind)
	{
		if (portraits.TryGetValue(kind, out var portrait))
			return portrait;
		var path = PortraitPath(kind);
		if (!ResourceLoader.Exists(path))
			return Sprite(kind);
		var source = Held(path);
		// Seat the painted shoulder on the name strip. Keep the plume and hair clear of the top.
		var crop = kind switch
		{
			"hero" => new Rect2(10, 0, 1320, 1155),
			"rodeur" => new Rect2(0, 0, 1312, 1148),
			_ => new Rect2(Vector2.Zero, source.GetSize()),
		};
		return portraits[kind] = new AtlasTexture { Atlas = source, Region = crop, FilterClip = true };
	}

	public static Texture2D Icon(string kind) => Held($"res://art/icons/{kind}.png");

	/// <summary>An archetype's sign, or <c>lock</c> (game/art/signs, 9×9, white: tinted where drawn).</summary>
	public static Texture2D Sign(string id) => Held($"res://art/signs/{id}.png");

	/// <summary>
	/// Textures loaded once and kept: a plate draws its icons by code, and a texture nothing else holds would be freed
	/// after the draw call, leaving a white square where it was drawn.
	/// </summary>
	static readonly Dictionary<string, Texture2D> held = [];

	static Texture2D Held(string path)
	{
		if (!held.TryGetValue(path, out var texture))
			held[path] = texture = GD.Load<Texture2D>(path);
		return texture;
	}

	/// <summary>
	/// A spell's emblem in colour (game/art/emblems/spells, docs/art/style.md): 18×18 with its ink outline, drawn at a
	/// whole scale (×2 on a plate, ×1 in small places) and not tinted. The gem if the spell has none.
	/// </summary>
	public static Texture2D SpellEmblem(string spellId) => Emblem("spells", spellId);

	/// <summary>A relic's emblem in colour (game/art/emblems/relics), as <see cref="SpellEmblem"/>.</summary>
	public static Texture2D RelicEmblem(Arena.Core.Content.RelicDef relic) => Emblem("relics", relic.Id);

	/// <summary>
	/// A pack's emblem by what it holds (game/art/emblems/things): a grimoire for spells, a chest for relics or both.
	/// </summary>
	public static Texture2D PackEmblem(Arena.Core.Content.PackDef pack) =>
		ThingEmblem(pack.Kind == Arena.Core.Content.PackKind.Spell ? "pack_spell" : "pack_relic");

	/// <summary>The shop's other things in colour (game/art/emblems/things): <c>reroll</c> a die, <c>rest</c> a campfire.</summary>
	public static Texture2D ThingEmblem(string id) => Emblem("things", id);

	static string EmblemPath(string kind, string id) => $"res://art/emblems/{kind}/{id}.png";

	static bool HasEmblem(string kind, string id) => ResourceLoader.Exists(EmblemPath(kind, id));

	static Texture2D Emblem(string kind, string id) => HasEmblem(kind, id) ? Held(EmblemPath(kind, id)) : Icon("gem");

	/// <summary>A wrongly sized strip leaks its neighbouring frame into the figure on the board.</summary>
	static IEnumerable<string> MissingCast(Arena.Core.Content.GameContent content)
	{
		var heroes = content.Heroes.Select(h => h.Id == "bretteur" ? "hero" : h.Id).ToArray();
		var animated = content.Enemies.Keys.Concat(heroes).Append("dummy").ToArray();
		foreach (var kind in animated.Concat(["rock", "crate"]))
		{
			if (!HasSprite(kind) || Sprite(kind).GetSize() != new Vector2(32, 32))
				yield return $"sprite {kind}";
		}
		foreach (var kind in animated)
		{
			if (Poses(kind)?.GetSize() != new Vector2(96, 32))
				yield return $"poses {kind}";
		}
		foreach (var kind in heroes)
		{
			if (Portrait(kind) is not AtlasTexture portrait ||
				!new Rect2(Vector2.Zero, portrait.Atlas.GetSize()).Encloses(portrait.Region) ||
				!portrait.Region.HasArea())
				yield return $"portrait {kind}";
		}
	}

	/// <summary>
	/// Prints each spell, relic, shop thing, enemy and keyword of the content that has no art of its own (it would show the gem
	/// or the dummy) and returns how many. The smoke check fails on any.
	/// </summary>
	public static int Missing(Arena.Core.Content.GameContent content)
	{
		string[] things = ["pack_spell", "pack_relic", "reroll", "rest"];
		var missing = content.Spells.Keys.Where(id => !HasEmblem("spells", id)).Select(id => $"spell {id}")
			.Concat(content.Relics.Keys.Where(id => !HasEmblem("relics", id)).Select(id => $"relic {id}"))
			.Concat(things.Where(id => !HasEmblem("things", id)).Select(id => $"thing {id}"))
			.Concat(MissingCast(content))
			.Concat(content.Heroes.Where(h => h.Trait is { } t && !HasEmblem("relics", t.Id)).Select(h => $"trait {h.Id}"))
			.Concat(Arena.Game.View.Keywords.Lacking(content.Rules).Select(id => $"keyword {id}"))
			.ToList();
		Plate.Survey(content);
		missing.AddRange(Plate.Unknown.Select(word => $"plate {word}"));
		foreach (var m in missing)
			GD.Print($"art missing: {m}");
		return missing.Count;
	}
}
