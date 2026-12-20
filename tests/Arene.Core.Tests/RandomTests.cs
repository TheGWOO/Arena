using Arene.Core.Random;

namespace Arene.Core.Tests;

public class RandomTests
{
	[Fact]
	public void The_same_seed_draws_the_same_sequence()
	{
		var a = new Pcg32(seed: 42);
		var b = new Pcg32(seed: 42);

		var first = Enumerable.Range(0, 20).Select(_ => a.NextBelow(100)).ToList();
		var second = Enumerable.Range(0, 20).Select(_ => b.NextBelow(100)).ToList();

		Assert.Equal(first, second);
		Assert.All(first, n => Assert.InRange(n, 0, 99));
	}
}
