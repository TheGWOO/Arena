namespace Arena.Game.Sound;

/// <summary>What a figurine is made of, which sets how it knocks.</summary>
enum Material { Wood, Resin, Metal, Stone, Clay, Straw }

/// <summary>
/// The toy foley's materials (sound design, Rules): each knock is a few decaying partials (modal synthesis) and a
/// click. Presentation only: the core never reads it. All numbers are prototype defaults.
/// </summary>
static class Foley
{
	/// <summary>The material and size of a figurine, by its sprite (<c>UnitView.Kind</c>), or of "wall" and "rock".</summary>
	public static (Material Material, double Size) Of(string? who) => who switch
	{
		null or "hero" or "rodeur" or "arbaletrier" => (Material.Wood, 1),
		"chien" => (Material.Wood, 0.8),
		"brute" => (Material.Resin, 1.15),
		"lanceur" => (Material.Resin, 1),
		"garde" => (Material.Metal, 1.1),
		"bomb" => (Material.Metal, 0.75),
		"colosse" => (Material.Stone, 1.7),
		"rock" or "wall" => (Material.Stone, 1.2),
		"poudrier" => (Material.Clay, 1),
		"tonneau" => (Material.Clay, 1.3),
		"dummy" => (Material.Straw, 1),
		"caisse" => (Material.Wood, 1.1),
		"taureau" => (Material.Clay, 1.2),
		"corbeau" => (Material.Straw, 0.7),
		"golem" => (Material.Stone, 1.4),
		"scarabee" => (Material.Metal, 1.6),
		"behemoth" => (Material.Stone, 2),
		_ => (Material.Resin, 1),
	};

	/// <summary>The lowest partial, in Hz, at size 1.</summary>
	public static double Pitch(Material m) => m switch
	{
		Material.Wood => 820,
		Material.Resin => 1250,
		Material.Metal => 620,
		Material.Stone => 330,
		Material.Clay => 240,
		_ => 0,
	};

	/// <summary>The partials: a ratio to the lowest, a time to silence in seconds, a level.</summary>
	public static (double Ratio, double Decay, double Level)[] Modes(Material m) => m switch
	{
		Material.Wood => [(1, 0.12, 1), (2.57, 0.07, 0.45), (4.21, 0.04, 0.25)],
		Material.Resin => [(1, 0.09, 1), (2.24, 0.06, 0.5), (3.86, 0.035, 0.3)],
		Material.Metal => [(1, 0.9, 1), (2.76, 0.55, 0.55), (5.4, 0.3, 0.35), (8.93, 0.16, 0.2)],
		Material.Stone => [(1, 0.1, 1), (1.58, 0.08, 0.7), (2.32, 0.06, 0.5)],
		Material.Clay => [(1, 0.18, 1), (1.48, 0.1, 0.35), (2.9, 0.05, 0.15)],
		_ => [],
	};

	/// <summary>The click's centre in Hz and its level: the contact itself.</summary>
	public static (double Frequency, double Level) Click(Material m) => m switch
	{
		Material.Wood => (3000, 0.5),
		Material.Resin => (5000, 0.45),
		Material.Metal => (6500, 0.3),
		Material.Stone => (1800, 0.9),
		Material.Clay => (1100, 0.7),
		_ => (900, 1),
	};
}
