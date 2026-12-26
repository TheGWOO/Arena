"""Save a small deterministic Arena bot panel or compare two saved versions. Python 3.11+, no packages."""
import argparse
from hashlib import sha256
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

if __package__:
	from . import study
else:
	import study

ROOT, HERE = study.ROOT, study.HERE
require = study.require


def digest(value):
	return sha256(study.canonical(value)).hexdigest()


def identity():
	# Include uncommitted changes and compiled-in replay code. Keep the bot fixed across revisions.
	sources = study.sources()
	lab = ROOT / "game/scripts/Lab"
	engine = study.fingerprint([Path(__file__), *(lab / f"{name}.cs"
		for name in ("Observation", "RunCommand", "RunTape", "Situation"))])
	library = sorted((ROOT / "tools/situations").glob("*.json"))
	require(library, "Empty situation library")
	return dict(game=sources["game"], engine=digest([sources["engine"], engine]),
		library=study.fingerprint(library), revision=subprocess.check_output(
			["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip())


def snapshot(seeds, setup, focus):
	require(len(set(seeds)) == len(seeds) and all(0 <= n < 2**64 for n in seeds), "Expected distinct unsigned seeds")
	require(focus in {r["id"] for r in study.catalogue("archetypes")["archetypes"]}, "Unknown focus")
	start = identity()
	policy = study.DEFAULTS | dict(setup=setup, width=4)
	cases = [dict(seed=n, focus=focus, hero=h, route=None) for n in sorted(seeds) for h in ("bretteur", "rodeur")]
	job = dict(id="versions/1", limit=30, a=policy, b=policy, cases=cases)
	# DirectorySource locates game/content above the compiled driver.
	(ROOT / "build").mkdir(exist_ok=True)
	with TemporaryDirectory(dir=ROOT / "build") as temp:
		output = Path(temp)
		subprocess.run(["dotnet", "build", HERE, "-c", "Release", "--nologo", "-v", "quiet", "-o", output],
			cwd=ROOT, stdout=sys.stderr, check=True)
		driver = ["dotnet", output / "Simulation.dll"]
		raw = output / "panel.jsonl"
		# The paired driver runs the same policy twice and checks the actual combat scripts.
		with raw.open("xb") as stream:
			subprocess.run([*driver, "paired"], cwd=ROOT, input=study.canonical(job), stdout=stream, check=True)
		rows, _ = study.load_panel(raw, job)
		runs = []
		for case, row in zip(cases, rows, strict=True):
			require(case == {k: row[k] for k in case} and row["a"] == row["b"], "Unstable seed panel")
			runs.append(row["a"])
		probe = subprocess.run([*driver, "situations"], cwd=ROOT, capture_output=True)
		probes = [json.loads(line) for line in probe.stdout.splitlines()]
		require(probe.returncode in (0, 1) and len(probes) == len(list((ROOT / "tools/situations").glob("*.json")))
			and bool(probe.returncode) == any(not x["ok"] for x in probes), "Incomplete situation replay")
	require(start == identity(), "Sources changed while running")
	return dict(format=1, **start, policy=policy, limit=job["limit"], cases=cases, runs=runs, situations=probes)


def save(path, data):
	with path.open("xb") as stream:
		stream.write(study.canonical(dict(data=data, sha256=digest(data))) + b"\n")


def load(path):
	file = study.read(path)
	data = file["data"]
	require(data["format"] == 1 and file["sha256"] == digest(data), f"Invalid or changed snapshot {path}")
	return data


def measures(data, pairs):
	rooms = [data["runs"][i]["rooms"][j] for i, j in pairs]
	runs = data["runs"]
	def loadout(room):
		return room["bar"], room["relics"]
	transitions = [(runs[i]["rooms"][j-1], runs[i]["rooms"][j]) for i, j in pairs if j and (i, j-1) in pairs]
	return dict(revision=data["revision"], game=data["game"], setup=data["policy"]["setup"],
		wins=sum(x["status"] == "Won" for x in runs), capped=sum(x["status"] == "Fighting" for x in runs),
		excludedFights=sum(len(x["rooms"]) for x in runs) - len(rooms),
		turnsPerFight=round(sum(x["turns"] for x in rooms) / len(rooms), 3),
		uniqueSpellsPerFight=round(sum(len({c["id"] for c in x["casts"]}) for x in rooms) / len(rooms), 3),
		oneTurnWins=sum(x["turns"] == 1 and x["status"] == "Won" for x in rooms),
		unchangedSlots=sum(loadout(a) == loadout(b) for a, b in transitions),
		transitions=len(transitions))


def compare(a, b):
	for key in ("engine", "library", "cases", "limit"):
		require(a[key] == b[key], f"Incompatible {key}")
	require(a["policy"] == b["policy"] | {"setup": a["policy"]["setup"]}, "Incompatible policy")
	require(len(a["cases"]) == len(a["runs"]) == len(b["runs"]) and
		len(set(map(study.canonical, a["cases"]))) == len(a["cases"]), "Incomplete or repeated starts")
	pairs = {(i, j) for i, (x, y) in enumerate(zip(a["runs"], b["runs"]))
		for j, (u, v) in enumerate(zip(x["rooms"], y["rooms"]))
		if u["board"] == v["board"] and u["encounter"] == v["encounter"]}
	require(pairs, "No common boards")
	left, right = measures(a, pairs), measures(b, pairs)
	return dict(kind="bots", starts=len(a["cases"]), matchedFights=len(pairs), left=left, right=right,
		delta={k: round(right[k] - v, 3) for k, v in left.items() if isinstance(v, (int, float))},
		situations=len(a["situations"]), divergences=[dict(left=x, right=y)
			for x, y in zip(a["situations"], b["situations"], strict=True) if not x["ok"] or x != y])


def main():
	parser = argparse.ArgumentParser(description=__doc__)
	commands = parser.add_subparsers(dest="action", required=True)
	snap = commands.add_parser("snapshot")
	snap.add_argument("out", type=Path)
	snap.add_argument("--setup", choices=("classic", "last"), default="last")
	snap.add_argument("--seeds", type=int, nargs="+", default=[1, 2, 3, 4])
	snap.add_argument("--focus", default="sang")
	diff = commands.add_parser("compare")
	diff.add_argument("a", type=Path)
	diff.add_argument("b", type=Path)
	args = parser.parse_args()
	if args.action == "snapshot":
		require(not args.out.exists(), "Use a new snapshot path")
		data = snapshot(args.seeds, args.setup, args.focus)
		save(args.out, data)
		print(json.dumps(dict(path=str(args.out), starts=len(data["cases"]), situations=data["situations"])))
	else:
		print(json.dumps(compare(load(args.a), load(args.b)), indent=2))


if __name__ == "__main__":
	try:
		main()
	except (ValueError, KeyError, TypeError, OSError, subprocess.CalledProcessError) as ex:
		sys.exit(str(ex))
