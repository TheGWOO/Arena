using Godot;

namespace Arena.Game.Fx;

/// <summary>The game's art loaded by name: sprites, icons and emblems, each held for the game's life.</summary>
static class Art
{
	/// <summary>A sprite, held for the game's life: a texture only drawn, never kept, would be freed under the drawing.</summary>
	public static Texture2D Sprite(string kind) => Held($"res://art/sprites/{kind}.png");

	public static bool HasSprite(string kind) => ResourceLoader.Exists($"res://art/sprites/{kind}.png");

	/// <summary>The figurine of an enemy or object of the content, by its id.</summary>
	public static string SpriteOf(string id) => HasSprite(id) ? id : "dummy";

	public static Texture2D Icon(string kind) => Held($"res://art/icons/{kind}.png");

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
	public static Texture2D SpellEmblem(string spellId) =>
		ResourceLoader.Exists($"res://art/emblems/spells/{spellId}.png") ? Held($"res://art/emblems/spells/{spellId}.png") : Icon("gem");

	/// <summary>A relic's emblem in colour (game/art/emblems/relics), as <see cref="SpellEmblem"/>.</summary>
	public static Texture2D RelicEmblem(Arena.Core.Content.RelicDef relic) =>
		ResourceLoader.Exists($"res://art/emblems/relics/{relic.Id}.png") ? Held($"res://art/emblems/relics/{relic.Id}.png") : Icon("gem");

	/// <summary>
	/// A pack's emblem by what it holds (game/art/emblems/things): a grimoire for spells, a chest for relics or both.
	/// </summary>
	public static Texture2D PackEmblem(Arena.Core.Content.PackDef pack) =>
		ThingEmblem(pack.Kind == Arena.Core.Content.PackKind.Spell ? "pack_spell" : "pack_relic");

	/// <summary>The shop's other things in colour (game/art/emblems/things): <c>reroll</c> a die, <c>rest</c> a campfire.</summary>
	public static Texture2D ThingEmblem(string id) =>
		ResourceLoader.Exists($"res://art/emblems/things/{id}.png") ? Held($"res://art/emblems/things/{id}.png") : Icon("gem");
}
