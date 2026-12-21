namespace Arena.Core.Fights;

/// <summary>
/// How a stage grows a fight's enemies (docs/design/board.md, « Titans »): their HP and damage in percent, on top of the
/// tableau's own <c>hp_percent</c>, and the titan mark they wear. Objects keep their numbers. The climb sets the values.
/// </summary>
public sealed record Scale(int HpPercent = 100, int DamagePercent = 100, int Stage = 0)
{
	/// <summary>No growth, no mark: the first stage.</summary>
	public static readonly Scale One = new();
}
