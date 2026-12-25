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
		"fourgon" => (Material.Metal, 1.75),
		"corbeau" => (Material.Straw, 0.7),
		"golem" => (Material.Stone, 1.4),
		"scarabee" => (Material.Metal, 1.6),
		"behemoth" => (Material.Stone, 2),
		_ => (Material.Resin, 1),
	};

	/// <summary>The lowest partial, in Hz, at size 1.</summary>
	public static double Pitch(Material m) => m switch
	{
		Material.Wood => 485,
		Material.Resin => 640,
		Material.Metal => 530,
		Material.Stone => 287,
		Material.Clay => 226,
		_ => 0,
	};

	/// <summary>The partials: a ratio to the lowest, a time to silence in seconds, a level.</summary>
	public static (double Ratio, double Decay, double Level)[] Modes(Material m) => m switch
	{
		Material.Wood => [(1, 0.091, 0.77), (2.43, 0.046, 0.42), (4.11, 0.029, 0.29)],
		Material.Resin => [(1, 0.068, 0.72), (1.84, 0.052, 0.46), (3.57, 0.029, 0.29)],
		Material.Metal => [(1, 0.21, 0.53), (2.71, 0.106, 0.43), (5.31, 0.075, 0.32), (8.93, 0.041, 0.16)],
		Material.Stone => [(1, 0.118, 0.68), (1.58, 0.082, 0.5), (2.32, 0.055, 0.42), (5.19, 0.031, 0.21)],
		Material.Clay => [(1, 0.157, 0.77), (1.48, 0.1, 0.38), (2.9, 0.05, 0.24)],
		_ => [],
	};

	/// <summary>The click's centre in Hz and its level: the contact itself.</summary>
	public static (double Frequency, double Level) Click(Material m) => m switch
	{
		Material.Wood => (2800, 0.91),
		Material.Resin => (3500, 0.78),
		Material.Metal => (4900, 0.61),
		Material.Stone => (1800, 0.9),
		Material.Clay => (1100, 0.7),
		_ => (900, 1),
	};
}
