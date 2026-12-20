namespace Arena.Core.Random;

/// <summary>
/// PCG32 (XSH-RR, 64-bit state). The core's only source of randomness: always created from an explicit seed and
/// passed in, never a hidden static, so a round can be replayed from its seed.
/// </summary>
public sealed class Pcg32
{
	const ulong Multiplier = 6364136223846793005UL;

	ulong state;
	readonly ulong increment;

	Pcg32(ulong state, ulong increment, bool _)
	{
		this.state = state;
		this.increment = increment;
	}

	/// <summary>A copy at the same position: it draws the same numbers from here on.</summary>
	public Pcg32 Clone() => new(state, increment, true);

	public Pcg32(ulong seed, ulong stream = 0)
	{
		increment = (stream << 1) | 1UL;
		state = 0;
		NextUInt();
		state += seed;
		NextUInt();
	}

	public uint NextUInt()
	{
		var old = state;
		state = unchecked(old * Multiplier + increment);
		var xorShifted = (uint)(((old >> 18) ^ old) >> 27);
		var rot = (int)(old >> 59);
		return (xorShifted >> rot) | (xorShifted << ((-rot) & 31));
	}

	/// <summary>A uniform integer in [0, bound), without modulo bias.</summary>
	public int NextBelow(int bound)
	{
		if (bound <= 0)
			throw new ArgumentOutOfRangeException(nameof(bound));
		var b = (uint)bound;
		var threshold = unchecked((uint)(-b)) % b;
		while (true)
		{
			var r = NextUInt();
			if (r >= threshold)
				return (int)(r % b);
		}
	}
}
