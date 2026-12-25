using Godot;

namespace Arena.Game.Fx;

/// <summary>One unscaled impression per action, shared by every size of the card and the hand.</summary>
static class Prints
{
	readonly record struct Cut(string Sheet, int X, int Y, int Width, int Height)
	{
		public string Path => $"res://art/blocks/{Sheet}.png";
		public Rect2 Region => new(X, Y, Width, Height);
	}

	// In source pixels. The spaces between adjacent silhouettes are deliberately not uniform.
	static readonly Dictionary<string, Cut> cuts = new()
	{
		["poussee"] = new("motion", 14, 35, 609, 356),
		["tourbillon"] = new("strikes", 454, 5, 363, 240),
		["onde"] = new("motion", 89, 422, 524, 381),
		["entaille"] = new("strikes", 20, 281, 403, 213),
		["bourrade"] = new("motion", 635, 59, 605, 336),
		["javelot"] = new("strikes", 823, 260, 416, 235),
		["estoc"] = new("strikes", 12, 532, 414, 178),
		["grappin"] = new("motion", 18, 820, 595, 400),
		["ombre"] = new("motion", 644, 434, 552, 358),
		["echange"] = new("strikes", 39, 751, 334, 240),
		["feinte"] = new("strikes", 433, 749, 359, 248),
		["bombe"] = new("strikes", 918, 746, 303, 253),
		["rempart"] = new("strikes", 31, 1018, 347, 225),
		["fracas"] = new("strikes", 430, 1007, 376, 232),
		["percee"] = new("strikes", 824, 1010, 427, 232),
		["carreau"] = new("tricks", 23, 11, 377, 215),
		["mortier"] = new("tricks", 426, 7, 372, 227),
		["saignee"] = new("tricks", 851, 28, 384, 204),
		["flair"] = new("tricks", 25, 263, 361, 221),
		["harpon"] = new("motion", 630, 836, 607, 336),
		["hallali"] = new("tricks", 875, 256, 367, 245),
		["glas"] = new("tricks", 18, 508, 382, 254),
		["entrave"] = new("tricks", 427, 531, 387, 225),
		["amorce"] = new("tricks", 892, 511, 341, 250),
		["eclat"] = new("tricks", 10, 769, 396, 227),
		["morsure"] = new("tricks", 467, 772, 319, 227),
		["rage"] = new("tricks", 886, 760, 323, 246),
		["moulinet"] = new("tricks", 39, 1009, 345, 236),
		["retour"] = new("tricks", 436, 1016, 343, 232),
		["petard"] = new("tricks", 861, 1010, 375, 232),
		["etau"] = new("crowns", 352, 1001, 215, 228),
		["appat"] = new("crowns", 666, 1011, 205, 219),
		["elan"] = new("charms", 75, 36, 214, 218),
		["mur_porteur"] = new("charms", 366, 85, 229, 163),
		["quilles"] = new("charms", 683, 69, 187, 194),
		["bousculade"] = new("charms", 946, 65, 243, 179),
		["dague"] = new("charms", 69, 304, 214, 196),
		["voile"] = new("charms", 363, 314, 242, 185),
		["execution"] = new("charms", 677, 302, 210, 195),
		["assassin"] = new("charms", 969, 301, 221, 213),
		["curee"] = new("charms", 45, 538, 243, 201),
		["frenesie"] = new("charms", 364, 539, 219, 197),
		["crescendo"] = new("charms", 695, 536, 168, 197),
		["lame_lourde"] = new("charms", 945, 533, 257, 185),
		["meche_courte"] = new("charms", 79, 758, 198, 207),
		["poudre_noire"] = new("charms", 349, 780, 246, 186),
		["detonateur"] = new("charms", 697, 767, 160, 206),
		["runes"] = new("charms", 974, 764, 206, 205),
		["sol_vivant"] = new("charms", 67, 1016, 209, 205),
		["eboulis"] = new("charms", 364, 995, 204, 225),
		["tir_tendu"] = new("charms", 647, 1003, 243, 223),
		["longue_vue"] = new("charms", 946, 1027, 258, 147),
		["oeil_de_faucon"] = new("tokens", 82, 87, 200, 179),
		["sang_chaud"] = new("tokens", 370, 57, 204, 219),
		["vampire"] = new("tokens", 633, 88, 278, 163),
		["fievre"] = new("tokens", 973, 65, 198, 202),
		["pas_leger"] = new("tokens", 61, 297, 235, 206),
		["piste"] = new("tokens", 374, 301, 187, 197),
		["fauve"] = new("tokens", 649, 299, 236, 215),
		["patience"] = new("tokens", 955, 295, 233, 212),
		["engrenage"] = new("tokens", 59, 534, 231, 203),
		["fragmentation"] = new("tokens", 354, 549, 223, 176),
		["pyromane"] = new("tokens", 654, 527, 232, 209),
		["reaction_en_chaine"] = new("tokens", 938, 521, 266, 203),
		["recul"] = new("tokens", 45, 764, 254, 198),
		["encercle"] = new("tokens", 357, 743, 239, 225),
		["masse_critique"] = new("tokens", 671, 771, 197, 188),
		["tellurique"] = new("tokens", 960, 755, 206, 207),
		["trophee"] = new("tokens", 59, 1009, 237, 192),
		["meute"] = new("tokens", 341, 985, 238, 220),
		["mise_a_nu"] = new("tokens", 667, 1001, 199, 204),
		["sablier"] = new("tokens", 988, 990, 162, 214),
		["remanence"] = new("crowns", 102, 72, 184, 194),
		["ossuaire"] = new("crowns", 385, 71, 193, 189),
		["belier"] = new("crowns", 647, 69, 249, 199),
		["poudriere"] = new("crowns", 986, 49, 161, 225),
		["tableau_de_chasse"] = new("crowns", 85, 288, 219, 258),
		["veteran"] = new("crowns", 390, 303, 169, 244),
		["couronne"] = new("crowns", 655, 311, 239, 197),
		["affutage"] = new("crowns", 953, 317, 231, 219),
		["eternite"] = new("crowns", 84, 569, 194, 193),
		["colosse"] = new("crowns", 364, 567, 224, 201),
		["hydre"] = new("crowns", 630, 547, 277, 228),
	};

	static readonly Dictionary<string, Texture2D> loaded = [];

	public static Texture2D? Get(string id)
	{
		if (loaded.TryGetValue(id, out var print))
			return print;
		if (!cuts.TryGetValue(id, out var cut) || !ResourceLoader.Exists(cut.Path))
			return null;
		var sheet = GD.Load<Texture2D>(cut.Path);
		if (sheet is null || !new Rect2(Vector2.Zero, sheet.GetSize()).Encloses(cut.Region))
			return null;
		return loaded[id] = new AtlasTexture { Atlas = sheet, Region = cut.Region, FilterClip = true };
	}

	/// <summary>Preserve the aspect of the original cut. Round after centring so paired cards stay aligned.</summary>
	public static void Draw(CanvasItem canvas, Texture2D print, Rect2 box)
	{
		var source = print.GetSize();
		var size = (source * MathF.Min(box.Size.X / source.X, box.Size.Y / source.Y)).Round();
		canvas.DrawTextureRect(print, new Rect2((box.GetCenter() - size / 2).Round(), size), false);
	}
}
