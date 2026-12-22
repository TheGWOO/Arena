using Godot;

namespace Arena.Game.Fx;

/// <summary>Local casting build only. A candidate is a crop of one of six independent sheets.</summary>
static class PortraitCast
{
	readonly record struct Print(string Sheet, Rect2 Region);

	// Each row of the selector ends with the original Mordant portrait.
	public const int Count = 13;
	public static readonly (int Hero, int Hunter)[] Pairs =
	[
		(4, 4), (1, 6), (2, 8), (11, 11), (10, 10), (8, 9),
		(7, 0), (6, 2), (0, 7), (3, 5), (5, 3), (9, 1),
	];

	static readonly Print[] Heroes =
	[
		new("casting/Masques", new Rect2(0, 0, 604, 616)),
		new("casting/Masques", new Rect2(624, 0, 630, 616)),
		new("casting/Geste", new Rect2(5, 3, 621, 609)),
		new("casting/Geste", new Rect2(630, 3, 617, 609)),
		new("casting/Bestiaire", new Rect2(4, 0, 578, 615)),
		new("casting/Bestiaire", new Rect2(587, 32, 662, 581)),
		new("casting/Eclat", new Rect2(0, 0, 615, 600)),
		new("casting/Eclat", new Rect2(624, 0, 645, 600)),
		new("casting/Parade", new Rect2(5, 3, 610, 609)),
		new("casting/Parade", new Rect2(629, 3, 626, 609)),
		new("casting/Contre", new Rect2(0, 3, 611, 609)),
		new("casting/Contre", new Rect2(623, 3, 619, 609)),
		new("hero", new Rect2(10, 0, 1320, 1155)),
	];

	static readonly Print[] Hunters =
	[
		new("casting/Masques", new Rect2(0, 637, 613, 602)),
		new("casting/Masques", new Rect2(619, 637, 632, 602)),
		new("casting/Geste", new Rect2(5, 629, 618, 609)),
		new("casting/Geste", new Rect2(626, 629, 624, 609)),
		new("casting/Bestiaire", new Rect2(4, 637, 548, 602)),
		new("casting/Bestiaire", new Rect2(556, 630, 693, 609)),
		new("casting/Eclat", new Rect2(5, 638, 600, 588)),
		new("casting/Eclat", new Rect2(625, 638, 641, 588)),
		new("casting/Parade", new Rect2(5, 643, 616, 581)),
		new("casting/Parade", new Rect2(628, 643, 630, 581)),
		new("casting/Contre", new Rect2(0, 666, 605, 567)),
		new("casting/Contre", new Rect2(620, 631, 629, 602)),
		new("rodeur", new Rect2(0, 0, 1312, 1148)),
	];

	public static IEnumerable<string> Problems()
	{
		if (Heroes.Length != Count || Hunters.Length != Count)
			yield return "portrait count";
		foreach (var pair in Pairs)
			if (pair.Hero is < 0 or >= Count || pair.Hunter is < 0 or >= Count)
				yield return $"portrait pair {pair}";

		foreach (var print in Heroes.Concat(Hunters))
		{
			var sheet = GD.Load<Texture2D>($"res://art/portraits/{print.Sheet}.png");
			if (sheet is null || !new Rect2(Vector2.Zero, sheet.GetSize()).Encloses(print.Region) ||
				!print.Region.HasArea() || print.Region.Size.X * 7 > print.Region.Size.Y * 8)
				yield return $"portrait {print.Sheet} {print.Region}";
		}
	}

	// Add transparent side margins to seat every bust at the same height without stretching it.
	public static void Apply(AtlasTexture target, bool hunter, int index)
	{
		var print = (hunter ? Hunters : Heroes)[index];
		var size = print.Region.Size;
		float padding = (size.Y * 8 / 7 - size.X) / 2;
		target.Atlas = GD.Load<Texture2D>($"res://art/portraits/{print.Sheet}.png");
		target.Region = print.Region;
		target.Margin = new Rect2(padding, 0, padding * 2, 0);
		target.FilterClip = true;
		target.EmitChanged();
	}
}
