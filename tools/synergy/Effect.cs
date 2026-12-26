using Arena.Core.Fights;

namespace Arena.Synergy;

internal sealed record Grade(int? Score, bool Mixed, string Reason)
{
	public static Grade Unknown(string reason) => new(null, false, reason);
	public static Grade At(int score, string reason) => new(score, false, reason);

	// Keep both directions. Never turn conflicting evidence into a zero.
	public static Grade Combine(List<Grade> evidence, string neutral)
	{
		var positive = evidence.MaxBy(g => g.Score);
		var negative = evidence.MinBy(g => g.Score);
		if (positive?.Score > 0 && negative?.Score < 0)
			return new(null, true, $"{positive.Reason} · {negative.Reason}");
		return positive?.Score > 0 ? positive : negative?.Score < 0 ? negative : At(0, neutral);
	}
}

internal sealed record Delta(long Damage, long Removed, long Kills, long Hp, long Ap, long Mp, long Turns, long Wins)
{
	public static Delta Between(Line[] lines)
	{
		long D(Func<Line, long> f) => checked(f(lines[3]) - f(lines[1]) - f(lines[2]) + f(lines[0]));
		return new(D(x => x.Damage), D(x => x.Removed), D(x => x.Kills), D(x => x.Hp), D(x => x.Ap),
			D(x => x.Mp), D(x => x.Turns), D(x => x.Status == "Won" ? 1 : 0));
	}
}

// A grade is a reading of one prepared case on one axis. Keep the actual outcomes and scripts alongside it.
internal sealed record Effect(Grade Power, Grade Access, Grade Efficiency, Grade Tactics, Delta? Delta)
{
	public static Effect Assess(Fight[] starts, Line[] lines, string[][] scripts, Line[][] trials, bool imposed)
	{
		var access = AccessTo(scripts, trials);
		if (lines.Any(l => l.Blocked != null))
		{
			var tactics = Options(starts, lines);
			var eligible = Eligible(lines);
			if (eligible.Length == 2 && eligible.All(i => lines[i].Blocked == null))
			{
				var single = lines[eligible[0]];
				string from = eligible[0] == 1 ? "A" : "B";
				Grade Compare(long a, long ab, string unit) =>
					Grade.Unknown($"{from} → AB · {a} → {ab} {unit}. Deux variantes seulement.");
				return new(Compare(single.Damage, lines[3].Damage, "dégâts"), access,
					Compare(single.Removed, lines[3].Removed, "PV retirés"), tactics, null);
			}
			var unknown = Grade.Unknown("Séquence incomplète. Aucun dégât fictif attribué au blocage.");
			return new(unknown, access, unknown, tactics, null);
		}

		var d = Delta.Between(lines);
		var unused = starts[3].Bar.FirstOrDefault(s => !starts[0].Bar.Any(control => control.Id == s.Id) &&
			!lines.Any(l => l.Actions.Any(a => a.StartsWith(s.Id + " ", StringComparison.Ordinal))));
		if (unused != null)
		{
			var unknown = Grade.Unknown($"Aucune action retenue ne lance le sort {unused.Name}.");
			return new(unknown, access.Score == 0 ? unknown : access, unknown,
				imposed ? Options(starts, lines) : unknown, d);
		}
		var peak = lines.Max(l => l.Damage);
		var fraction = peak == 0 ? 0 : Math.Abs((double)d.Damage) / peak;
		var power = peak == 0 ? Grade.Unknown("Aucun impact sur un ennemi.")
			: Grade.At(Math.Sign(d.Damage) * (fraction >= 1.0 / 3 ? 3 : fraction >= 0.1 ? 2 : 1),
				$"Interaction de {d.Damage:+#;-#;0} dégâts bruts" + (imposed ? "." : " avec stratégies adaptées."));

		var useful = new List<Grade>();
		var overlap = false;
		void Add(long delta, int intensity, string unit, Func<Line, long> value)
		{
			// A capped hit or a win already achieved by either piece alone can erase a marginal gain.
			// Report redundancy separately from an actual regression against the better single.
			if (delta < 0 && value(lines[3]) >= Math.Max(value(lines[1]), value(lines[2])) ||
				delta > 0 && value(lines[3]) <= Math.Min(value(lines[1]), value(lines[2])))
			{
				overlap = true;
				return;
			}
			if (delta != 0) useful.Add(Grade.At(Math.Sign(delta) * intensity, $"{unit} {delta:+#;-#;0}"));
		}
		Add(d.Wins, 3, "Interaction sur la victoire", l => l.Status == "Won" ? 1 : 0);
		var alive = lines.Select(l => l.Status != "Lost" ? 1 : 0).ToArray();
		Add(alive[3] - alive[1] - alive[2] + alive[0], 3, "Survie", l => l.Status != "Lost" ? 1 : 0);
		if (lines.All(l => l.Status == "Won"))
			Add(-d.Turns, 2, "Tours économisés", l => -l.Turns);
		Add(d.Kills, 2, "Éliminations", l => l.Kills);
		Add(d.Removed, 1, "PV ennemis retirés", l => l.Removed);
		Add(d.Hp, 1, "PV du héros", l => l.Hp);
		if (imposed && lines.All(l => l.Status == "Playing"))
		{
			Add(d.Ap, 1, "PA restants", l => l.Ap);
			Add(d.Mp, 1, "PM restants", l => l.Mp);
		}
		var efficiency = Grade.Combine(useful, overlap
			? "Effets qui se recouvrent, sans avantage ou recul supplémentaire établi."
			: "Aucun écart utile mesuré au-delà des apports séparés.");

		return new(power, access, efficiency, imposed ? Options(starts, lines) : Plans(lines), d);
	}

	// Do not award synergy for a spell being present. Compare feasibility only among bars containing it.
	static int[] Eligible(Line[] lines) => Enumerable.Range(0, lines.Length).Where(i => lines[i].HasSpells).ToArray();

	// When one piece is required by the script only the contrast A→AB (or B→AB) is observable.
	static int Change(int[] eligible, Func<int, bool> available)
	{
		var together = available(3);
		if (eligible.Length == 2)
			return together == available(eligible[0]) ? 0 : together ? 2 : -2;
		if (eligible.Length != 4) return 0;
		if (together && !available(1) && !available(2)) return available(0) ? 2 : 3;
		if (!together && available(1) && available(2)) return available(0) ? -3 : -2;
		return 0;
	}

	static Grade AccessTo(string[][] scripts, Line[][] trials)
	{
		var evidence = new List<Grade>();
		var measured = false;
		for (var j = 0; j < scripts.Length; j++)
		{
			var script = scripts[j];
			var arms = trials[j];
			var eligible = Eligible(arms);
			if (eligible.Length < 2) continue;
			// A terminal fight did not attempt the remaining orders. Its result belongs to efficacy.
			if (eligible.Any(i => arms[i].Blocked == null && arms[i].Actions.Length < script.Length)) continue;
			measured |= eligible.Any(i => arms[i].Blocked == null);
			var score = Change(eligible, i => arms[i].Blocked == null);
			if (score == 0) continue;
			var blocked = score < 0 ? 3 : eligible.First(i => arms[i].Blocked != null);
			var contrast = eligible.Length == 4 ? "A et B" : eligible[0] == 1 ? "A" : "B";
			var reason = score < 0 ? $"AB bloque une ligne légale avec {contrast}" : $"AB ouvre une ligne bloquée avec {contrast}";
			evidence.Add(Grade.At(score, $"{reason}. {string.Join(" → ", script)}. {arms[blocked].Blocked}"));
		}
		if (!measured) return Grade.Unknown("Aucune ligne testable avec un contrôle doté des sorts requis.");
		return Grade.Combine(evidence, "Pas de changement d’accès détecté sur les séquences testées.");
	}

	static Grade Plans(Line[] lines)
	{
		// Different choices alone do not establish that one strategy is preferable.
		var change = Change([0, 1, 2, 3], i => lines[i].Status == "Won");
		if (change != 0)
			return Grade.At(change, change > 0 ? "Victoire trouvée avec AB, absente avec A et B seuls."
				: "Victoire trouvée avec A et B seuls, absente avec AB.");
		if (lines.All(l => l.Actions.SequenceEqual(lines[0].Actions)))
			return Grade.At(0, "Même séquence retenue dans les quatre essais.");
		return Grade.Unknown("Plans différents. Leur intérêt tactique reste à apprécier en jeu.");
	}

	// After a common prefix, compare immediate legal targets by enemy id, even if they moved.
	// An enemy killed in one variant must not count as a lost opportunity.
	static Grade Options(Fight[] starts, Line[] lines)
	{
		var eligible = Eligible(lines);
		if (eligible.Length < 2 || eligible.Any(i => lines[i].Blocked != null || lines[i].Status != "Playing"))
			return Grade.Unknown("Pas de suite commune en combat pour comparer les cibles.");
		var after = starts.Select(x => x.Clone()).ToArray();
		foreach (var i in eligible)
			foreach (var command in lines[i].Commands)
				Synergy.Tactics.Apply(after[i], command);
		var evidence = new List<Grade>();
		var tested = false;
		foreach (var unit in after[3].Enemies.Where(u => eligible.All(i => after[i].UnitById(u.Id) != null)))
		foreach (var spell in after[3].Bar)
		{
			var holders = eligible.Where(i => after[i].Bar.Any(s => s.Id == spell.Id)).ToArray();
			if (holders.Length < 2) continue;
			bool Legal(int i)
			{
				var f = after[i];
				var slot = Enumerable.Range(0, f.Bar.Count).First(k => f.Bar[k].Id == spell.Id);
				return f.CanCastAt(slot, f.UnitById(unit.Id)!.Cell);
			}
			if (!holders.Any(Legal)) continue;
			tested = true;
			var score = Change(holders, Legal);
			if (score != 0) evidence.Add(Grade.At(score,
				$"{spell.Name} sur {unit.Def.Name} @{unit.Id} {(score > 0 ? "devient possible" : "devient impossible")} sans marcher."));
		}
		return tested ? Grade.Combine(evidence, "Aucun changement conjoint des cibles directes survivantes.")
			: Grade.Unknown("Aucun sort comparable jouable sur une cible commune.");
	}
}
