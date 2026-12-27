"""Freeze and run two continuous Arena policies on the same starts. Python 3.11+, no packages."""
import argparse
import csv
from hashlib import sha256
from itertools import product
import json
from pathlib import Path
import re
import subprocess
import sys
from xml.etree import ElementTree

if __package__:
	from .report import boards, require
	from .paired import summarize
else:
	from report import boards, require
	from paired import summarize


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PHASES = {"pilot": "calibration", "confirmation": "validation"}
DEFAULTS = dict(setup="last", buyer="Focus", width=14, depth=5, hp_weight=15, reverse_ties=False, legacy=False)


def unique(pairs):
	require(len(dict(pairs)) == len(pairs), "Duplicate JSON property")
	return dict(pairs)


def read(path):
	return json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique)


def catalogue(name):
	return read(ROOT / f"game/content/{name}.json")


def canonical(value):
	return json.dumps(value, sort_keys=True, allow_nan=False, separators=(",", ":")).encode()


def fingerprint(paths):
	# A dirty checkout can have the same HEAD as the clean one.
	return sha256(canonical({p.relative_to(ROOT).as_posix(): sha256(p.read_bytes()).hexdigest()
		for p in paths})).hexdigest()


def sources():
	core = ROOT / "src/Arena.Core"
	game = [*ROOT.glob("game/content/*.json"), *core.glob("*.csproj"),
		*(p for p in core.rglob("*.cs") if not {"obj", "bin"}.intersection(p.parts))]
	project = HERE / "Simulation.csproj"
	# Follow the driver's linked bot and replay sources, including uncommitted edits.
	linked = [(HERE / node.attrib["Include"]).resolve()
		for node in ElementTree.parse(project).iterfind(".//Compile[@Include]")]
	engine = [*HERE.glob("*.cs"), project, HERE / "study.py", HERE / "report.py", HERE / "paired.py", *linked]
	return dict(game=fingerprint(game), engine=fingerprint(engine))


def normalize(config):
	require(set(config) == {"name", "question", "margin_pp", "pilot", "confirmation", "routing", "heroes",
		"focuses", "limit", "a", "b"}, "Check plan fields against the examples")
	for field in ("name", "question"):
		require(isinstance(config[field], str) and config[field].strip(), field)
	for field in ("pilot", "confirmation", "limit"):
		require(type(config[field]) is int and config[field] > 0, field)
	require(type(config["margin_pp"]) in (int, float) and 0 < config["margin_pp"] < 100, "margin_pp")
	require(config["routing"] in ("adaptive", "cross", "rotate"), "routing")
	for field, name in (("heroes", "heroes"), ("focuses", "archetypes")):
		values = config[field]
		ids = {item["id"] for item in catalogue(name)[name]}
		require(isinstance(values, list) and values and len(set(values)) == len(values) and set(values) <= ids, field)
	plan = dict(config)
	for arm in ("a", "b"):
		spec = config[arm]
		require(isinstance(spec, dict) and "label" in spec and set(spec) <= {*DEFAULTS, "label"}, arm)
		p = plan[arm] = DEFAULTS | spec
		require(re.fullmatch("[a-z][a-z0-9]*", p["label"]), "policy label")
		require(p["buyer"] in ("Focus", "Bold", "Cautious") and p["setup"] in ("classic", "last", "short"), arm)
		require(all(type(p[k]) is int and p[k] > 0 for k in ("width", "depth")), "width/depth")
		require(type(p["hp_weight"]) in (int, float) and 0 <= p["hp_weight"] <= 1000, "hp_weight")
		require(all(type(p[k]) is bool for k in ("legacy", "reverse_ties")), arm)
		require(not p["legacy"] or (not p["reverse_ties"] and p["hp_weight"] == 15), "Fixed legacy scoring")
	a, b = plan["a"], plan["b"]
	require(a["label"] != b["label"] and any(a[k] != b[k] for k in DEFAULTS), "Need two distinct policies and labels")
	if plan["routing"] == "adaptive":
		require(a["setup"] == b["setup"] != "short", "Player predictions need the same playable setup")
	return plan


def manifest(plan, revision, repeat=None):
	base = dict(plan=normalize(plan), sources=sources(), revision=revision, primary="win within the per-fight limit")
	if repeat is not None:
		require(re.fullmatch("[0-9a-f]{64}", repeat), "Repeat requires the original study ID")
		base["repeat"] = repeat
	key = sha256(canonical(base)).hexdigest()
	seeds = {phase: [int.from_bytes(sha256(f"arena/{repeat or key}/{phase}/{i}".encode()).digest()[:8], "little")
		for i in range(plan[phase])] for phase in PHASES}
	require(len(set(seeds["pilot"] + seeds["confirmation"])) == sum(map(len, seeds.values())), "Duplicate seeds")
	return dict(base, id=key, seeds=seeds)


def cases(frozen, phase):
	p = frozen["plan"]
	for i, seed in enumerate(frozen["seeds"][phase]):
		for h, hero in enumerate(p["heroes"]):
			for f, focus in enumerate(p["focuses"]):
				routes = {"cross": range(8), "rotate": [(i + f + 3*h) % 8], "adaptive": [None]}
				for route in routes[p["routing"]]:
					yield dict(seed=seed, hero=hero, focus=focus, route=route)


def batch(frozen, phase):
	p = frozen["plan"]
	return dict(id=frozen["id"] + "/" + phase, limit=p["limit"], cases=list(cases(frozen, phase)),
		**{arm: {k: p[arm][k] for k in DEFAULTS} for arm in ("a", "b")})


def check_script(room, limit):
	script = room["script"]
	require(re.fullmatch(r"(?:(?:keyname:Space|(?:key:[1-6];)?cell:[0-6],[0-6]);idle;)+", script + ";"),
		"Malformed combat script")
	slots = [int(i)-1 for i in re.findall(r"key:([1-6]);", script)]
	require(all(i < len(room["bar"]) for i in slots)
		and [room["bar"][i] for i in slots] == [cast["id"] for cast in room["casts"]], "Wrong spell trace")
	ends = script.count("keyname:Space")
	require(type(room["turns"]) is int and 1 <= room["turns"] and ends <= limit
		and room["turns"] - ends in (0, 1), "Wrong turn count")
	if room["status"] == "Playing" or ends == limit:
		require(ends == limit and script.endswith("keyname:Space;idle"), "Wrong turn limit")


def verify(row, job, layout):
	key = (row["seed"], row["hero"], row["focus"], row["route"])
	require(row["id"] == job["id"] and list(map(len, layout)) == [1, 2, 1] * 3, key)
	for arm in ("a", "b"):
		rooms = row[arm]["rooms"]
		path = layout if job[arm]["setup"] != "short" else layout[:6] + layout[7:]
		require(0 < len(rooms) <= len(path) and all(r["status"] == "Won" for r in rooms[:-1]), key)
		picks = [s[5:] for s in row[arm]["picks"] if s.startswith("door:")]
		fork = 0
		for room, options in zip(rooms, path):
			require(room["board"] in options, f"Wrong board {key}")
			if len(options) == 2:
				route = row["route"]
				require(fork < len(picks) and picks[fork] == room["board"], f"Missing door {key}")
				if route is not None:
					require(room["board"] == options[(route >> (2 - fork)) & 1], f"Wrong path {key}")
				fork += 1
			# A delayed strike can end the fight at the start of the next turn.
			check_script(room, job["limit"])
		require(len(picks) == fork, key)
		status = {"Won": "Won", "Lost": "Lost", "Playing": "Fighting"}[rooms[-1]["status"]]
		require(status == row[arm]["status"] and (status != "Won" or len(rooms) == len(path)), key)
		require(status != "Fighting" or rooms[-1]["turns"] == job["limit"], key)
	replays = row["replays"]
	left, right = (row[arm]["rooms"] for arm in "ab")
	require(isinstance(replays, list) and all(type(i) is int and 1 <= i <= min(len(left), len(right)) for i in replays)
		and replays == sorted(set(replays)), f"Invalid replay indices {key}")
	for i in replays:
		a, b = left[i-1], right[i-1]
		require(job["a"]["setup"] == job["b"]["setup"] and a["script"] != b["script"]
			and all(a[k] == b[k] for k in ("board", "hp", "enemy_hp", "bar", "relics")), f"Invalid replay {key}")
	if ({job[x]["setup"] for x in "ab"} == {"last", "short"}
			and all(job["a"][k] == job["b"][k] for k in DEFAULTS if k != "setup")):
		require(row["a"]["rooms"][:6] == row["b"]["rooms"][:6], f"Unmatched prefix {key}")


def load_panel(path, job):
	expected = {canonical(c) for c in job["cases"]}
	require(len(expected) == len(job["cases"]), "Duplicate planned case")
	plan = catalogue("run")
	layouts = {seed: boards(plan, seed) for seed in {c["seed"] for c in job["cases"]}}
	rows = []
	with path.open(encoding="utf-8") as stream:
		for line in stream:
			row = json.loads(line, object_pairs_hook=unique)
			key = canonical({k: row[k] for k in ("seed", "hero", "focus", "route")})
			require(key in expected, f"Duplicate or unexpected case {key}")
			expected.remove(key)
			verify(row, job, layouts[row["seed"]])
			rows.append(row)
	require(not expected, f"Missing {len(expected)} cases")
	return rows, len(set(layouts.values()))


def predictions(frozen, phases, path):
	with path.open("x", encoding="utf-8", newline="") as stream:
		out = csv.writer(stream)
		out.writerow("build setup hero seed policy first_spell first_target first_door first_pick turns outcome split".split())
		for phase, rows in phases.items():
			for row, arm in product(rows, "ab"):
				p = frozen["plan"][arm]
				run = row[arm]
				cast = next(iter(run["rooms"][0]["casts"]), {})
				door = next((s[5:] for s in run["picks"] if s.startswith("door:")), "")
				out.writerow([frozen["sources"]["game"], p["setup"], row["hero"], row["seed"],
					p["label"] + "-" + row["focus"], cast.get("id"), cast.get("target"), door,
					next(iter(run["picks"]), ""), sum(r["turns"] for r in run["rooms"]), run["status"], PHASES[phase]])


def checked_panel(folder, job, phase):
	path = folder / f"{phase}.jsonl"
	expected = (folder / f"{phase}.sha256").read_text(encoding="ascii").strip()
	require(sha256(path.read_bytes()).hexdigest() == expected, f"Changed {phase} records")
	return load_panel(path, job)


def execute(folder, frozen, phase, run):
	job = batch(frozen, phase)
	raw = folder / f"{phase}.jsonl"
	phases = {}
	if phase == "confirmation":
		phases["pilot"], _ = checked_panel(folder, batch(frozen, "pilot"), "pilot")
	if run:
		require(not any(folder.glob(f"{phase}.*")), "Existing or incomplete run. Use report for completed results.")
		output = folder.resolve() / "bin"
		subprocess.run(["dotnet", "build", HERE, "-c", "Release", "--nologo", "-o", output], cwd=ROOT, check=True)
		temp = raw.with_suffix(".partial")
		with temp.open("xb") as stream:
			subprocess.run(["dotnet", output / "Simulation.dll", "paired"], cwd=ROOT,
				input=canonical(job), stdout=stream, check=True)
		require(sources() == frozen["sources"], "Sources changed while running")
		rows, layouts = load_panel(temp, job)
		temp.rename(raw)
		raw.with_suffix(".sha256").write_text(sha256(raw.read_bytes()).hexdigest() + "\n", encoding="ascii")
	else:
		rows, layouts = checked_panel(folder, job, phase)
	phases[phase] = rows
	label = f"{phase} (reused seeds from {frozen['repeat']})" if "repeat" in frozen else phase
	result = summarize(frozen["plan"], label, rows, layouts)
	print(result)
	if run:
		(folder / f"{phase}.txt").write_text(result + "\n", encoding="utf-8")
		if frozen["plan"]["routing"] == "adaptive":
			predictions(frozen, phases, folder / ("pilot.csv" if phase == "pilot" else "predictions.csv"))


def main():
	parser = argparse.ArgumentParser(description=__doc__)
	commands = parser.add_subparsers(dest="action", required=True)
	freeze = commands.add_parser("freeze")
	freeze.add_argument("config", type=Path)
	freeze.add_argument("folder", type=Path)
	freeze.add_argument("--repeat", help="reuse the original study ID for replication or sensitivity only")
	for command in ("run", "report"):
		sub = commands.add_parser(command)
		sub.add_argument("folder", type=Path)
		sub.add_argument("phase", choices=PHASES)
	args = parser.parse_args()
	path = args.folder / "manifest.json"
	if args.action == "freeze":
		revision = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
		frozen = manifest(read(args.config), revision, args.repeat)
		args.folder.mkdir(parents=True)
		path.write_text(json.dumps(frozen, indent=2) + "\n", encoding="utf-8")
		print(path, frozen["id"])
	else:
		frozen = read(path)
		require(canonical(frozen) == canonical(manifest(frozen["plan"], frozen["revision"], frozen.get("repeat"))),
			"Plan, source files or seeds changed. Restore the frozen version or start a new study.")
		execute(args.folder, frozen, args.phase, args.action == "run")


if __name__ == "__main__":
	try:
		main()
	except (OSError, KeyError, TypeError, ValueError, subprocess.CalledProcessError) as error:
		sys.exit(f"Study failed: {error}")
