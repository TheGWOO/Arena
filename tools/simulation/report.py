"""Recompute the paired comparisons in docs/research/simulation.md with Python 3.11+."""
from collections import Counter, defaultdict
from hashlib import sha256
from itertools import product
import json
from math import sqrt
from pathlib import Path
from random import Random
from statistics import mean, median, stdev
import sys


def require(condition, message):
	if not condition:
		raise ValueError(message)


def boards(plan, seed):
	"""Resolve all candidate doors from run.json independently of the bot's chosen path."""
	mask = (1 << 64) - 1
	inc = 2 * 1030 + 1
	state = ((seed + inc) * 6364136223846793005 + inc) & mask
	replacements = {}
	for group in plan["variations"]:
		size = len(group["alternatives"]) + 1
		while True:
			bits = (((state >> 18) ^ state) >> 27) & 0xffffffff
			rot = state >> 59
			draw = ((bits >> rot) | (bits << (32 - rot))) & 0xffffffff
			state = (state * 6364136223846793005 + inc) & mask
			if draw >= (1 << 32) % size:
				break
		if draw % size:
			choice = group["alternatives"][draw % size - 1]["boards"]
			replacements.update(zip(group["boards"], choice, strict=True))
	return tuple(tuple(replacements.get(b, b) for b in step["doors"])
		for stage in plan["stages"] for step in stage["steps"])


def read(folder, panel, n):
	content = Path(__file__).resolve().parents[2] / "game/content"
	plan = json.loads((content / "run.json").read_text(encoding="utf-8"))
	heroes = [h["id"] for h in json.loads((content / "heroes.json").read_text(encoding="utf-8"))["heroes"]]
	focuses = sorted(a["id"] for a in json.loads((content / "archetypes.json").read_text(encoding="utf-8"))["archetypes"])
	expected, layouts = set(), {}
	for block in range(1, n + 1):
		draw = sha256(f"arena-20261224-{block}".encode()).digest()
		seed = block if panel == "cross" else int.from_bytes(draw[:8], "little")
		layouts[seed] = boards(plan, seed)
		for hero, focus in product(heroes, focuses):
			shift = draw[8 + heroes.index(hero)]
			routes = range(8) if panel == "cross" else [(focuses.index(focus) + shift) % 8]
			expected.update((block, seed, hero, focus, r) for r in routes)

	rows = []
	for line in (folder / f"{panel}.jsonl").read_text(encoding="utf-8").splitlines():
		x = json.loads(line)
		key = (x["block"], x["seed"], x["hero"], x["focus"], x["route"])
		require(key in expected, f"Unexpected or duplicate case {key}")
		expected.remove(key)
		require(x["panel"] == panel and x["width"] == (4 if panel == "narrow" else 14), key)
		path = [doors[(x["route"] >> (2 - (i // 3))) & 1] if len(doors) == 2 else doors[0]
			for i, doors in enumerate(layouts[x["seed"]])]
		for arm, route in (("nine", path), ("eight", path[:6] + path[7:])):
			length = len(route)
			rooms = x[arm]["Rooms"]
			require(1 <= len(rooms) <= length and all(r["Status"] == "Won" for r in rooms[:-1]), key)
			status = {"Playing": "Fighting", "Won": "Won", "Lost": "Lost"}[rooms[-1]["Status"]]
			require(status == x[arm]["Status"] and (status != "Won" or len(rooms) == length), key)
			require(status != "Fighting" or rooms[-1]["Turns"] == 30, key)
			require([r["Board"] for r in rooms] == route[:len(rooms)], f"Wrong board {key}")
		a, b = x["nine"]["Rooms"], x["eight"]["Rooms"]
		require(a[:6] == b[:6] and all(i["Board"] == j["Board"] for i, j in zip(a[7:], b[6:])), key)
		rows.append(x)
	require(not expected, f"Missing {len(expected)} cases")
	print(panel, "distinct layouts", len(set(layouts.values())), "for", len(layouts), "seeds")
	return rows


def won(x, arm):
	return x[arm]["Status"] == "Won"


def turns(x, arm, tail=False):
	rooms = x[arm]["Rooms"]
	return sum(r["Turns"] for r in (rooms[-2:] if tail else rooms))


def saved(rows, tail=False):
	return [turns(x, "nine", tail) - turns(x, "eight", tail)
		for x in rows if won(x, "nine") and won(x, "eight")]


def summary(label, rows):
	a, b = [sum(won(x, arm) for x in rows) for arm in ("nine", "eight")]
	c, d = [sum(x[arm]["Status"] == "Fighting" for x in rows) for arm in ("nine", "eight")]
	s = saved(rows)
	t = saved(rows, tail=True)
	def counts(values):
		return "/".join(str(i) for i in (sum(v > 0 for v in values), values.count(0), sum(v < 0 for v in values)))
	print(f"{label:14} {len(rows):4} wins {a}/{b} unfinished {c}/{d} only 8/9 by cap {b-len(s)}/{a-len(s)} "
		f"both {len(s)} saved median {median(s)} mean {mean(s):.2f} faster/tie/slower {counts(s)} tail {counts(t)}")
	if c or d:
		print("  9 to 8", Counter((x["nine"]["Status"], x["eight"]["Status"]) for x in rows),
			"possible net wins after resolving stops", b-a-c, "to", b-a+d)


def peaks(label, rows):
	winners = [x["nine"]["Rooms"] for x in rows if won(x, "nine")]
	for relative in (False, True):
		def value(room):
			return room["Best"] / room["EnemyHp"] if relative else room["Best"]
		gaps = [max(map(value, r[6:])) - max(map(value, r[:6])) for r in winners]
		print(label, "relative" if relative else "raw", "peak after six", sum(g > 0 for g in gaps),
			"of", len(gaps), "tied", gaps.count(0))


def uncertainty(rows):
	# A block contains both heroes, all focuses, their routes and BOTH versions.
	blocks = defaultdict(list)
	for x in sorted(rows, key=lambda x: x["block"]):
		blocks[x["seed"]].append(x)
	require(len(blocks) == 64 and all(len(b) == 18 for b in blocks.values()), "Missing seed blocks")
	delta = [sum(won(x, "eight") - won(x, "nine") for x in b) / 18 for b in blocks.values()]
	savings = [saved(b) for b in blocks.values()]
	print("Win difference by cap in points", 100 * mean(delta), "MCSE", 100 * stdev(delta) / sqrt(len(delta)),
		"SD across seeds", 100 * stdev(delta))
	rng = Random(20261224)
	estimates = []
	for _ in range(10000):
		indices = rng.choices(range(len(delta)), k=len(delta))
		s = [d for i in indices for d in savings[i]]
		estimates.append((100 * sum(delta[i] for i in indices) / len(indices), median(s),
			sum(s) / len(s), 100 * sum(d > 0 for d in s) / len(s)))
	for name, values in zip(("win difference (pp)", "median saved", "mean saved", "faster (%)"), zip(*estimates)):
		v = sorted(values)
		print(name, "95% block percentiles", round(v[249], 3), round(v[9749], 3))


def compare(folder):
	cross = read(folder, "cross", 8)
	fresh = read(folder, "fresh", 64)
	narrow = read(folder, "narrow", 16)
	usual = [x for x in cross if x["route"] == (2 if x["seed"] % 2 else 5)]
	other = [x for x in cross if x["route"] == (3 if x["seed"] % 2 else 4)]
	summary("usual", usual)
	summary("other", other)
	summary("all routes", cross)
	for i in range(8):
		summary(f"route {i:03b}", [x for x in cross if x["route"] == i])
	summary("fresh", fresh)
	for h in sorted({x["hero"] for x in fresh}):
		summary(h, [x for x in fresh if x["hero"] == h])
	summary("first 16", [x for x in fresh if x["block"] <= 16])
	summary("width 4", narrow)
	for label, rows in (("usual", usual), ("fresh", fresh)):
		peaks(label, rows)
		for arm in ("nine", "eight"):
			attempts = [x[arm]["Rooms"] for x in rows]
			print(label, arm, "outcome", Counter(x[arm]["Status"] for x in rows),
				"starts with a room over 15", sum(any(f["Turns"] > 15 for f in r) for r in attempts),
				"wins among them", sum(r[-1]["Status"] == "Won" and any(f["Turns"] > 15 for f in r) for r in attempts))
			print("All starts mean turns", mean(turns(x, arm) for x in rows), "longest win",
				max(f["Turns"] for r in attempts for f in r if f["Status"] == "Won"))
			for spell in ("rage", "glas"):
				print(spell, "rooms equipped/cast", *(sum(spell in f[k].split() for r in attempts for f in r)
					for k in ("Bar", "Casts")))
	uncertainty(fresh)


def offers(folder):
	rows = [r.split() for r in (folder / "offers.log").read_text(encoding="utf-8-sig").splitlines()[1:]]
	require(len(rows) == 21000, "Incomplete offers log")
	for panel, count in (("original", 1000), ("fresh", 20000)):
		block = [r for r in rows if r[0] == panel]
		require(len(block) == len({r[1] for r in block}) == count, panel)
		require(all(len(r) == 6 and set(r[2:]) <= {"0", "1"} for r in block), "Invalid offer outcomes")
		for i, j, label in ((2, 3, "copies"), (4, 5, "copies without bonus"),
				(2, 4, "remove bonus"), (3, 5, "remove bonus with copies")):
			a, b = ([int(r[k]) for r in block] for k in (i, j))
			d = [y-x for x, y in zip(a, b)]
			se = 100 * stdev(d) / sqrt(len(d))
			print(panel, label, "hits", sum(a), sum(b), "changes", Counter(d),
				f"delta {100 * mean(d):.3f} pp, MCSE {se:.3f} pp")


def diagnostics(folder):
	lines = (folder / "probe.log").read_text(encoding="utf-8-sig").splitlines()
	groups = defaultdict(list)
	header = next(i for i, line in enumerate(lines) if line.startswith("spell hero "))
	for line in lines[:header]:
		print(line)
	for line in lines[header + 1:]:
		r = line.split()
		require(len(r) == 14 and r[0] in ("rage", "glas"), "Invalid probe row")
		groups[tuple(r[:6])].append(r)
	for spell in ("rage", "glas"):
		states = [g for key, g in groups.items() if key[0] == spell]
		def quicker(r):
			return r[8] == r[11] == "Won" and int(r[12]) < int(r[9])
		print(spell, "entries", len(states), "attempts", sum(map(len, states)),
			"quicker wins", sum(any(map(quicker, g)) for g in states),
			"quicker with at least as much HP", sum(any(quicker(r) and int(r[13]) >= int(r[10]) for r in g) for g in states),
			"losses rescued", sum(any(r[8] == "Lost" and r[11] == "Won" for r in g) for g in states))

	swaps = [r.split() for r in (folder / "swaps.log").read_text(encoding="utf-8-sig").splitlines()[1:]]
	index = {(tuple(r[:4]), int(r[5])): r for r in swaps}
	cases = {tuple(r[:3]) for r in swaps}
	require(len(index) == len(swaps) == 4 * len(cases) and cases, "Missing or duplicate swaps")
	for case, door, width in product(cases, ("0", "1"), (14, 28)):
		require((case + (door,), width) in index, f"Missing swap {case}/{door}/{width}")
	def rank(x, y, a, b):
		require(x in ("Won", "Lost") and y in ("Won", "Lost"), "Review interrupted swap")
		if x != y:
			return 1 if y == "Won" else -1
		return (int(a) > int(b)) - (int(a) < int(b)) if x == "Won" else 0
	print("Exchange advantage (+1), tie (0), disadvantage (-1), verified transfers",
		Counter((rank(r[8], r[11], r[9], r[12]), r[-1]) for r in swaps))
	width = Counter()
	for case in {case for case, _ in index}:
		a, b = index[case, 14], index[case, 28]
		for j in (8, 11):
			width[a[j], b[j], rank(a[j], b[j], a[j+1], b[j+1])] += 1
	print("Width 14 to 28", width)


if __name__ == "__main__":
	root = Path(sys.argv[1])
	diagnostics(root)
	offers(root)
	compare(root)
