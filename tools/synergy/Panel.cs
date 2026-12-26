using System.Text.RegularExpressions;
using Arena.Core.Content;

namespace Arena.Synergy;

// A study assigns its contexts up front. Neither the bot nor the results select the denominator.
internal sealed record Panel(Probe[] Cases, int Turns = 2, int Width = 4);
internal sealed record Probe(string Title, string A, string B, string Catalogue = "reference", string Hero = "rodeur",
	ulong[]? Seeds = null, int[]? Rooms = null, int Door = 1, string[]? Kit = null, string[]? Setup = null,
	string[]? Actions = null, string? With = null);

internal sealed record Item(string Id, string Name, string Text, string Kind, IReadOnlyList<string> Zones);
internal sealed record Map(string Catalogue, Item[] Items, Link[] Links)
{
	public static Map Of(string catalogue, GameContent content)
	{
		var spells = content.Spells.Values.Select(s => new Item(s.Id, s.Name, s.Text, "Sort", s.Zones));
		var relics = content.Relics.Values.Select(r => new Item(r.Id, r.Name, r.Text, "Relique", r.Zones));
		return new(catalogue, spells.Concat(relics).OrderBy(i => i.Id, StringComparer.Ordinal).ToArray(), Mechanisms.Build(content));
	}

	// Bounded directed paths reveal a third piece without a catalogue-wide combinatorial search.
	public IEnumerable<Link[]> Paths(string from, string to)
	{
		var outgoing = Links.ToLookup(l => l.From);
		IEnumerable<Link[]> Visit(string current, Link[] path)
		{
			foreach (var next in outgoing[current])
			{
				if (next.To == from || path.Any(l => l.To == next.To)) continue;
				if (next.To == to) yield return [.. path, next];
				else if (path.Length < 2)
					foreach (var result in Visit(next.To, [.. path, next])) yield return result;
			}
		}
		return Visit(from, []).OrderBy(p => p.Length);
	}

	// A direct hypothesis in either direction qualifies. Keep structural absence out of the scan.
	public IEnumerable<Probe> Expand(Probe p)
	{
		bool Known(string id) => Items.Count(i => i.Id == id) == 1 && Regex.IsMatch(id, @"\A[a-z][a-z0-9_]*\z");
		var kit = p.Kit ?? [];
		var seeds = p.Seeds ?? [1UL];
		var rooms = p.Rooms ?? [1];
		if (string.IsNullOrWhiteSpace(p.Title) || !Known(p.A) || p.Door < 1 ||
			kit.Any(id => !Known(id)) || kit.Contains(p.A) || kit.Distinct().Count() != kit.Length ||
			p.With != null && (!Known(p.With) || p.With == p.A || kit.Contains(p.With)) ||
			seeds.Length == 0 || seeds.Distinct().Count() != seeds.Length ||
			rooms.Length == 0 || rooms.Distinct().Count() != rooms.Length ||
			(p.Actions ?? []).Concat(p.Setup ?? []).Any(string.IsNullOrWhiteSpace))
			throw new InvalidDataException($"Invalid panel entry '{p.Title}'.");

		string[] partners = p.B == "*"
			? Links.Where(l => l.From == p.A || l.To == p.A)
				.Select(l => l.From == p.A ? l.To : l.From).Where(x => !kit.Contains(x) && x != p.With)
				.Distinct().Order(StringComparer.Ordinal).ToArray()
			: [p.B];
		if (partners.Length == 0 || partners.Any(b => b == p.A || b == p.With || kit.Contains(b) || !Known(b)))
			throw new InvalidDataException($"Missing or invalid partner for {p.A}.");
		foreach (var b in partners)
			yield return p with { B = b, Kit = kit, Seeds = seeds, Rooms = rooms };
	}
}

internal sealed record Arm(string Label, string Start, Line? Fixed, Line Free, string PlannedFor);
internal sealed record Trial(string Id, string Title, string Catalogue, string Hero, string Seed, int Room, int Door, string Position,
	string Board, string A, string B, string[] Kit, string[] Setup, string[] Actions, Arm[] Arms, Effect? Fixed, Effect Free,
	string? Counterpart = null);
internal sealed record Report(int Format, string Version, int Width, int Turns, Map[] Maps, Trial[] Cases, Summary[] Summary);

internal sealed record Counts(int Positive, int Negative, int Neutral, int Mixed, int Unknown)
{
	public static Counts Of(IEnumerable<Grade> grades)
	{
		var all = grades.ToArray();
		return new(all.Count(g => g.Score > 0), all.Count(g => g.Score < 0), all.Count(g => g.Score == 0),
			all.Count(g => g.Mixed), all.Count(g => g.Score == null && !g.Mixed));
	}
}

internal sealed record Tally(Counts Power, Counts Access, Counts Efficiency, Counts Tactics)
{
	public static Tally Of(Effect[] all) => new(Counts.Of(all.Select(x => x.Power)), Counts.Of(all.Select(x => x.Access)),
		Counts.Of(all.Select(x => x.Efficiency)), Counts.Of(all.Select(x => x.Tactics)));
}

internal sealed record Summary(string Catalogue, string A, string B, int Count, Tally? Fixed, Tally Free)
{
	public static Summary[] Group(Trial[] trials) => trials.GroupBy(t => (t.Catalogue, t.A, t.B)).Select(group =>
	{
		var (catalogue, a, b) = group.Key;
		var lines = group.Select(x => x.Fixed).OfType<Effect>().ToArray();
		// Different imposed scripts often probe the very same position.
		var distinct = group.DistinctBy(t => t.Position);
		return new Summary(catalogue, a, b, group.Count(), lines.Length == 0 ? null : Tally.Of(lines),
			Tally.Of(distinct.Select(t => t.Free).ToArray()));
	}).ToArray();
}
