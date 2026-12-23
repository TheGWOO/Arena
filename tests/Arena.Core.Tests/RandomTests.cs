using Arena.Core.Random;

namespace Arena.Core.Tests;

public class RandomTests
{
	[Fact]
	public void The_same_seed_draws_the_same_sequence()
	{
		static int[] Draw(Pcg32 random) => Enumerable.Range(0, 20).Select(_ => random.NextBelow(100)).ToArray();

		var random = new Pcg32(seed: 42);
		var first = Draw(random);
		Assert.Equal(first, Draw(new Pcg32(seed: 42)));
		Assert.NotEqual(first, Draw(new Pcg32(seed: 43)));
		Assert.NotEqual(first, Draw(new Pcg32(seed: 42, stream: 1)));
		Assert.All(first, n => Assert.InRange(n, 0, 99));

		var copy = random.Clone();
		var next = Draw(random);
		Assert.NotEqual(first, next);
		Assert.Equal(next, Draw(copy));
	}
}
