"""Compare anonymous, manually recorded runs to frozen Arena predictions offline."""
import argparse
from collections import Counter, defaultdict
import csv
import json
from pathlib import Path
import re
from statistics import mean

if __package__:
	from .report import boards
else:
	from report import boards


START = ("split", "build", "setup", "hero", "seed")
CHOICES = ("first_spell", "first_target", "first_door", "first_pick")
RESULT = (*CHOICES, "turns", "outcome")
PREDICTION = (*START, "policy", *RESULT)
NOTES = ("person", "attempt", *RESULT, "seconds")
SPLITS = ("calibration", "validation")
RESOLVED = ("Won", "Lost")


def catalogue(name):
	path = Path(__file__).resolve().parents[2] / "game/content" / f"{name}.json"
	return json.loads(path.read_text(encoding="utf-8"))


BARS = {h["id"]: set(h["bar"]) for h in catalogue("heroes")["heroes"]}
SPELLS = {s["id"] for s in catalogue("spells")["spells"]}
PLAN = catalogue("run")


def rows(path, fields):
	with path.open(encoding="utf-8-sig", newline="") as stream:
		reader = csv.DictReader(stream, strict=True)
		if sorted(reader.fieldnames or []) != sorted(fields):
			raise ValueError(f"{path}: expected columns {','.join(fields)}")
		for row in reader:
			where = f"{path} line {reader.line_num}"
			if None in row or any(v is None or v != v.strip() for v in row.values()):
				raise ValueError(f"{where}: missing or extra field, or surrounding whitespace")
			if row["split"] not in SPLITS or row["setup"] not in ("last", "classic") or not row["build"]:
				raise ValueError(f"{where}: check split, build and setup")
			if row["hero"] not in BARS or not re.fullmatch("0|[1-9][0-9]{0,19}", row["seed"]) or int(row["seed"]) >= 2**64:
				raise ValueError(f"{where}: expected a hero ID and an unsigned 64-bit decimal seed")
			yield where, tuple(row[k] for k in START), row


def check_result(row, where, human=False):
	outcomes = RESOLVED + (("Quit", "Help") if human else ("Fighting",))
	if row["outcome"] not in outcomes:
		raise ValueError(f"{where}: expected outcome in {outcomes}")
	if not re.fullmatch("0|[1-9][0-9]*", row["turns"]):
		raise ValueError(f"{where}: expected whole turns")
	if human and row["seconds"] and not re.fullmatch("[0-9]+", row["seconds"]):
		raise ValueError(f"{where}: expected whole seconds")
	if row["turns"] == "0" and row["outcome"] not in ("Quit", "Help"):
		raise ValueError(f"{where}: expected positive turns")
	spell, target, door, pick = (row[k] for k in CHOICES)
	bar = BARS[row["hero"]]
	if (spell or target) and (spell not in bar or not re.fullmatch("[A-G][1-7]", target)):
		raise ValueError(f"{where}: expected starting spell and target cell")
	if door and door not in boards(PLAN, int(row["seed"]))[1]:
		raise ValueError(f"{where}: invalid first door for this seed")
	if pick and pick != "skip" and (pick not in SPELLS or pick in bar):
		raise ValueError(f"{where}: invalid first reward")
	if (door and not pick) or (row["outcome"] == "Won" and not (door and spell)):
		raise ValueError(f"{where}: missing earlier decision")


def read_predictions(path):
	panel, seeds = defaultdict(dict), {}
	for where, start, row in rows(path, PREDICTION):
		if seeds.setdefault(row["seed"], row["split"]) != row["split"]:
			raise ValueError(f"{where}: seed crosses splits")
		policy = row["policy"]
		if not policy or policy in panel[start]:
			raise ValueError(f"{where}: missing or duplicate policy for start")
		check_result(row, where)
		panel[start][policy] = row
	if not panel:
		raise ValueError("No predictions")
	if len({frozenset(group) for group in panel.values()}) != 1:
		raise ValueError("Expected the same policies for every start")
	return panel


def write_sheet(panel, path):
	with path.open("x", encoding="utf-8", newline="") as stream:
		writer = csv.writer(stream)
		writer.writerow((*START, *NOTES))
		for start in sorted(panel):
			writer.writerow(start + ("",) * len(NOTES))
	print(f"Wrote {len(panel)} starts to {path}. No observations recorded.")


def read_notes(panel, path, split):
	people, attempts = {}, set()
	groups = defaultdict(list)
	for where, start, row in rows(path, (*START, *NOTES)):
		if start not in panel:
			raise ValueError(f"{where}: no prediction matches this start and split")
		if not any(row[k] for k in NOTES):
			continue  # Untouched template row
		if not all(re.fullmatch("[1-9][0-9]*", row[k]) for k in ("person", "attempt")):
			raise ValueError(f"{where}: expected positive person and attempt numbers")
		if people.setdefault(row["person"], row["split"]) != row["split"]:
			raise ValueError(f"{where}: person crosses splits")
		key = (row["person"], row["attempt"])
		if key in attempts:
			raise ValueError(f"{where}: duplicate attempt")
		attempts.add(key)
		check_result(row, where, human=True)
		if row["split"] == split:
			groups[start[1:4]].append((row, panel[start]))
	return groups


def metric(label, samples, fmt=".1%"):
	# Average repeated attempts first. A frequent player still has one vote.
	values = defaultdict(list)
	for person, value in samples:
		values[person].append(value)
	n = sum(map(len, values.values()))
	score = format(mean(map(mean, values.values())), fmt) if n else "n/a"
	print(f"  {label} {score} (people={len(values)}, attempts={n})")


def compare(groups, split, policies):
	if not groups:
		print(f"No observations for {split}. No evidence of transfer.")
		return
	print(f"{split} | means weight people equally")
	for (build, setup, hero), starts in sorted(groups.items()):
		counts = Counter(h["outcome"] for h, _ in starts)
		print(f"{build} {setup} {hero} | people={len({h['person'] for h, _ in starts})}, "
			f"attempts={len(starts)} | observed {dict(counts)}")
		metric("observed seconds per start", ((h["person"], int(h["seconds"])) for h, _ in starts if h["seconds"]), ".1f")
		for policy in policies:
			pairs = [(h, p[policy]) for h, p in starts]
			print(f" {policy} | predicted {dict(Counter(p['outcome'] for h, p in pairs))}")
			for field in CHOICES:
				metric(f"{field} agreement", ((h["person"], h[field] == p[field]) for h, p in pairs if h[field] and p[field]))
			done = [(h, p) for h, p in pairs if h["outcome"] in RESOLVED and p["outcome"] in RESOLVED]
			metric("outcome agreement", ((h["person"], h["outcome"] == p["outcome"]) for h, p in done))
			metric("wins observed minus predicted, percentage points",
				((h["person"], 100 * ((h["outcome"] == "Won") - (p["outcome"] == "Won"))) for h, p in done), "+.1f")
			metric("turns observed minus predicted, both won", ((h["person"], int(h["turns"]) - int(p["turns"]))
				for h, p in done if h["outcome"] == p["outcome"] == "Won"), "+.2f")


def main(argv=None):
	parser = argparse.ArgumentParser(description=__doc__)
	parser.add_argument("predictions", type=Path)
	parser.add_argument("observations", type=Path, nargs="?")
	parser.add_argument("--sheet", type=Path, help="write a new blank observation CSV")
	parser.add_argument("--split", choices=SPLITS)
	parser.add_argument("--policy", help="frozen policy ID, required for validation")
	args = parser.parse_args(argv)
	panel = read_predictions(args.predictions)
	if args.sheet and not (args.observations or args.split or args.policy):
		return write_sheet(panel, args.sheet)
	if args.sheet or not args.observations or not args.split:
		parser.error("use --sheet NEW_FILE or OBSERVATIONS --split SPLIT")
	policies = sorted(next(iter(panel.values())))
	if args.split == "validation" and not args.policy:
		parser.error("freeze a policy before validation and supply its ID with --policy")
	if args.policy and args.policy not in policies:
		parser.error("unknown policy")
	groups = read_notes(panel, args.observations, args.split)
	compare(groups, args.split, [args.policy] if args.policy else policies)


if __name__ == "__main__":
	try:
		main()
	except (OSError, ValueError, csv.Error) as error:
		raise SystemExit(str(error))
