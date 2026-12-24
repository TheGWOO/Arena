using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Simulation;

// Matched draws from the catalogue study. Two immediate wins isolate access before boss one.
static class Offers
{
	public static void Measure()
	{
		var c = GameContent.Load(DirectorySource.FindRepositoryContent());
		if (c.Problems.Count != 0 || c.Heroes[0].Id != "bretteur")
			throw new InvalidDataException("Expected the classic catalogue with Le Masque first.");
		GameContent Variant(bool copies, int clean) => new()
		{
			Rules = c.Rules, Heroes = c.Heroes, Enemies = c.Enemies, Run = c.Run, Tableaux = c.Tableaux,
			Archetypes = c.Archetypes, Shop = c.Shop with { GoldClean = clean },
			Relics = !copies ? c.Relics : c.Relics.Values
				.SelectMany(r => new[] { r, r with { Id = "extra_" + r.Id } }).ToDictionary(r => r.Id),
			Spells = !copies ? c.Spells : c.Spells.Values.SelectMany(s => c.Heroes[0].Bar.Contains(s.Id)
				? new[] { s } : new[] { s, s with { Id = "extra_" + s.Id } }).ToDictionary(s => s.Id),
		};
		var doubled = Variant(true, c.Shop.GoldClean);
		var lower = Variant(false, 0);
		var lowerDoubled = Variant(true, 0);
		Console.WriteLine("panel seed regular copies regularNoBonus copiesNoBonus");
		foreach (var panel in new[] { "original", "fresh" })
		{
			var draws = Enumerable.Range(1, panel == "original" ? 1000 : 20000)
				.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Min(4, Environment.ProcessorCount))
				.Select(i =>
				{
					var seed = panel == "original" ? (ulong)i : BinaryPrimitives.ReadUInt64LittleEndian(
						SHA256.HashData(Encoding.ASCII.GetBytes($"arena-offers-20261224-{i}")));
					return $"{panel} {seed} {Find(c, seed)} {Find(doubled, seed)} {Find(lower, seed)} {Find(lowerDoubled, seed)}";
				});
			foreach (var row in draws)
				Console.WriteLine(row);
		}
	}

	static int Find(GameContent content, ulong seed)
	{
		var run = Run.Start(content, seed);
		bool Acquire(Func<string, bool> accepts)
		{
			bool Match(Offer? o) => o != null && accepts(o.Id.StartsWith("extra_") ? o.Id[6..] : o.Id);
			var free = run.Offers.ToList().FindIndex(Match);
			if (free >= 0)
			{
				run.Choose(free);
				return true;
			}
			run.Skip();
			for (var i = 0; i < run.Cards.Count; i++)
			{
				if (!Match(run.Cards[i]) || !run.CanBuy(i)) continue;
				run.Buy(i);
				return true;
			}
			return false;
		}

		run.Win();
		if (!Acquire(id => id is "flair" or "harpon")) return 0;
		run.Leave();
		run.ChooseDoor(1);
		run.Win();
		return Acquire(id => id is "fauve" or "piste" or "mise_a_nu" or "trophee" or "meute" or "tableau_de_chasse") ? 1 : 0;
	}
}
