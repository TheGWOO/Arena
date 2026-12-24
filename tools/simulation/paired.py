"""Descriptive paired estimates. Each seed carries its whole panel through resampling."""
from collections import Counter, defaultdict
import json
from math import ceil, sqrt
from random import Random
from statistics import mean, median, stdev


def turns(run):
	return sum(r["turns"] for r in run["rooms"])


def differences(rows):
	return [int(x["b"]["status"] == "Won") - int(x["a"]["status"] == "Won") for x in rows]


def blocks(rows):
	groups = defaultdict(list)
	for row in rows:
		groups[row["seed"]].append(row)
	if len({len(v) for v in groups.values()}) != 1:
		raise ValueError("Incomplete seed blocks")
	return [100 * mean(differences(groups[k])) for k in sorted(groups)]


def interval(values, margin):
	n = len(values)
	if n < 2 or min(values) == max(values):
		return "Uncertainty unavailable (one or constant block estimate). No equivalence inference."
	sd = stdev(values)
	line = f"Seed SD {sd:.2f} pp, MCSE {sd / sqrt(n):.2f} pp. Rough n for +/-{margin} pp: {ceil((1.96 * sd / margin)**2)}."
	if n < 8:
		return line + " Too few seeds for an interval."
	rng = Random(2471)
	samples = sorted(sum(rng.choices(values, k=n)) / n for _ in range(5000))
	lo, hi = samples[124], samples[4874]
	inside = "inside" if -margin < lo and hi < margin else "outside or crossing"
	return (line + f"\nApprox. 95% seed bootstrap [{lo:+.2f}, {hi:+.2f}] pp, {inside} +/-{margin} pp."
		+ (" Few blocks, exploratory only." if n < 30 else ""))


def outcomes(rows):
	n = len(rows)
	matrix = Counter((x["a"]["status"], x["b"]["status"]) for x in rows)
	delta = sum(differences(rows))
	stop_a, stop_b = (sum(x[arm]["status"] == "Fighting" for x in rows) for arm in "ab")
	paired = [turns(x["a"]) - turns(x["b"]) for x in rows if x["a"]["status"] == x["b"]["status"] == "Won"]
	lines = [
		f"{n} paired starts. B-A wins by cap {100*delta/n:+.2f} pp. If stops resolve arbitrarily "
		f"[{100*(delta-stop_a)/n:+.2f}, {100*(delta+stop_b)/n:+.2f}] pp.",
		"A to B (win/loss/stop by row and column): " + " | ".join(
			"/".join(str(matrix[a, b]) for b in ("Won", "Lost", "Fighting")) for a in ("Won", "Lost", "Fighting")),
	]
	for arm in "ab":
		runs = [x[arm] for x in rows]
		rooms = [r for run in runs for r in run["rooms"]]
		status = Counter(run["status"] for run in runs)
		lines.append(f"{arm.upper()} {status['Won']}/{status['Lost']}/{status['Fighting']} win/loss/stop. "
			f"Mean turns/start {mean(map(turns, runs)):.2f}. "
			f"Fights >5 and >15 turns {sum(r['turns']>5 for r in rooms)} and {sum(r['turns']>15 for r in rooms)}"
			f" of {len(rooms)}, max {max(r['turns'] for r in rooms)}.")
	if paired:
		lines.append(f"Both won {len(paired)}. Turns saved (A-B) median {median(paired):g}, mean {mean(paired):.2f}. "
			f"B faster/tied/slower {sum(v>0 for v in paired)}/{paired.count(0)}/{sum(v<0 for v in paired)}.")
	else:
		lines.append("Both won 0. Conditional pace unavailable.")
	return lines


def exchanges(rows):
	# A fork that hasn't happened yet must not create another distinct example.
	all_pairs, prefixes = [], {}
	for row in rows:
		for i in row["replays"]:
			key = (row["seed"], row["hero"], row["focus"], i,
				json.dumps([row[arm]["rooms"][:i] for arm in "ab"], sort_keys=True))
			pair = row["a"]["rooms"][i-1], row["b"]["rooms"][i-1]
			all_pairs.append(pair)
			prefixes[key] = pair
	return all_pairs, list(prefixes.values())


def summarize(plan, phase, rows, layouts):
	values = blocks(rows)
	lines = [f"{plan['name']} / {phase} - {plan['question']}",
		f"A {plan['a']['label']}, B {plan['b']['label']}, all unlocks, {plan['routing']} doors. "
		f"{plan['limit']} turns/fight. {layouts} layouts across {len(values)} seed blocks.",
		*outcomes(rows), interval(values, plan["margin_pp"])]
	for unit, transfers in zip(("route occurrences", "distinct recorded prefixes"), exchanges(rows)):
		for label, pairs in (("A to B", transfers), ("B to A", [(b, a) for a, b in transfers])):
			wins = [(a, b) for a, b in pairs if a["status"] == "Won"]
			lines.append(f"{label} among {len(pairs)} exchanges ({unit}): "
				f"{sum(b['status']=='Lost' for a,b in wins)} losses and {sum(b['status']=='Playing' for a,b in wins)} stops solvable, "
				f"{sum(b['status']=='Won' and a['turns']<b['turns'] for a,b in wins)} wins faster.")
	for hero in plan["heroes"]:
		subset = [x for x in rows if x["hero"] == hero]
		lines.extend(["", f"{hero} (descriptive)", *outcomes(subset)])
	for arm in "ab":
		rooms = [r for x in rows for r in x[arm]["rooms"]]
		lines.extend(["", f"{arm.upper()} reached/won/lost/stopped by fight"])
		for step in range(max(len(x[arm]["rooms"]) for x in rows)):
			status = Counter(x[arm]["rooms"][step]["status"] for x in rows if len(x[arm]["rooms"]) > step)
			lines.append(f"{step+1}: {status.total()}/{status['Won']}/{status['Lost']}/{status['Playing']}")
		for spell in ("rage", "glas"):
			equipped = [r for r in rooms if spell in r["bar"]]
			used = sum(any(c["id"] == spell for c in r["casts"]) for r in equipped)
			lines.append(f"{spell} cast in {used} of {len(equipped)} equipped fights.")
		choices = Counter(s.split(":")[0] if not s.startswith("$") else "buy"
			for x in rows for s in x[arm]["picks"] if s.startswith("$") or ":" in s or s in ("rest", "skip"))
		lines.append(f"Actions {dict(sorted(choices.items()))}")
		doors = Counter(s[5:] for x in rows for s in x[arm]["picks"] if s.startswith("door:"))
		lines.append(f"Actual door visits {dict(sorted(doors.items()))}")
	return "\n".join(lines)
