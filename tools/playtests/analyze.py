"""Query local Arena recordings. Only RunTape in the matching game can certify replay."""
import argparse
from collections import Counter
import heapq
from itertools import chain
import json
from pathlib import Path
import re
import sys


COMMANDS = set("move undo cast endTurn retry finish win continue choose buy skip leave door engrave "
	"openPack pact reserve depot reroll rest edit".split())
EXITS = {"quit", "abandon", "replay", "fork"}
PHASES = {"Fighting", "Reward", "Shop", "Pack", "Doors", "Won", "Lost"}
STATE = "Step Room Board Turn Phase Hp Ap Mp Gold Spells Relics Offers".split()


def validate(frame, previous):
	"""Check the fields used for analysis without simulating commands or inferring the game version."""
	v, command = frame["View"], frame["Command"]
	if (not all(type(v[k]) is int and -(2**63) <= v[k] < 2**63
		for k in ("Step", "Ms", "Room", "Turn", "Hp", "Ap", "Mp", "Gold", "Damage"))
		or not all(isinstance(v[k], str) for k in ("RunId", "Action", "Board", "Detail", "Target", "Shot"))
		or not all(isinstance(v[k], list) and all(isinstance(x, str) for x in v[k]) for k in ("Spells", "Relics", "Offers"))
		or type(v["Assisted"]) is not bool or v["Phase"] not in PHASES or min(v["Room"], v["Turn"]) < 1
		or not re.fullmatch("[0-9A-F]{16}", frame["Check"])):
		raise ValueError("invalid observation")
	action = v["Action"]
	if previous is None:
		start = frame["Start"]
		if not re.fullmatch("[12]-.+-[0-9A-F]{16}", v["Version"]):
			raise ValueError("unsupported recording version")
		if v["Version"].startswith("2-") and ("Mode" not in frame or not re.fullmatch("[0-9A-F]{16}", frame["StartCheck"])):
			raise ValueError("missing recording metadata")
		if (action != "start" or v["Step"] or v["Ms"] or command is not None
			or not all(isinstance(x, str) and x for x in (v["RunId"], v["Hero"], start["Catalogue"]))
			or (start.get("Sample") is not None and not isinstance(start["Sample"], str))
			or type(start["Seed"]) is not int or not 0 <= start["Seed"] < 2**64 or v["Seed"] != str(start["Seed"])
			or not isinstance(start["Prefix"], list)
			or frame.get("Mode", "tools") not in ("tools", "observe") or type(frame.get("Resumed", False)) is not bool):
			raise ValueError("invalid start")
		return
	p = previous["View"]
	if (frame["Start"] is not None or p["Action"] in EXITS or v["RunId"] != p["RunId"]
		or v["Step"] != p["Step"] + (command is not None) or v["Ms"] < p["Ms"]):
		raise ValueError("inconsistent action sequence or clock")
	if command is None:
		if (action not in EXITS | {"mark", "won", "lost"} or frame["Check"] != previous["Check"]
			or action in ("won", "lost") and v["Phase"] not in ("Won", "Lost") or any(v[k] != p[k] for k in STATE)):
			raise ValueError("invalid event between commands")
	elif action not in COMMANDS or command["Verb"] != action[0].upper() + action[1:]:
		raise ValueError("invalid command")


class Truncated(ValueError):
	"""Only the final unterminated line failed to decode."""


def read(path):
	if path.suffix != ".jsonl" or not 0 < path.stat().st_size <= 64 * 1024 * 1024:
		raise ValueError("expected a nonempty .jsonl recording up to 64 MiB")
	previous = None
	with path.open("rb") as stream:
		for number, line in enumerate(stream, 1):
			try:
				frame = json.loads(line)
				validate(frame, previous)
			except (KeyError, TypeError, ValueError, RecursionError) as error:
				if previous and not line.endswith(b"\n") and isinstance(error, (json.JSONDecodeError, UnicodeDecodeError)):
					raise Truncated(f"line {number}: truncated recording, {error}") from error
				raise ValueError(f"line {number}: {error}") from error
			yield frame
			previous = frame
	if previous is None:
		raise ValueError("empty recording")


def fields(view, names):
	return {name.lower(): view[name] for name in names}


def decision(view):
	return fields(view, ("Step", "Action", "Detail", "Target", "Damage"))


class Matches:
	"""Keep just the first or highest ranked hits, even for long tapes and overlapping inputs."""
	def __init__(self, limit):
		self.limit = limit
		self.count = 0
		self.heap = []

	def add(self, row, rank=0):
		self.count += 1
		heapq.heappush(self.heap, (rank, -self.count, row))
		if len(self.heap) > self.limit:
			heapq.heappop(self.heap)

	def merge(self, hits, info):
		for rank, _, row in sorted(hits.heap, reverse=True):
			self.add(info | row, rank)
		self.count += hits.count - len(hits.heap)


class Unchanged:
	"""Count full visits only. Forge upgrades and engravings can leave all names unchanged."""
	def __init__(self):
		self.opening = self.streak = None
		self.longest = dict(visits=0)

	def observe(self, last, v):
		if last["Phase"] not in ("Shop", "Pack", "Reward") and v["Phase"] in ("Reward", "Shop"):
			self.opening = v
		if (v["Action"] in ("choose", "buy", "openPack", "engrave", "pact") or v["Spells"] != last["Spells"]
			or v["Relics"] != last["Relics"]):
			self.opening = self.streak = None
		if v["Action"] == "leave" and self.opening:
			if not self.streak:
				self.streak = dict(step=self.opening["Step"], room=self.opening["Room"], visits=0)
			self.streak["visits"] += 1
			if self.streak["visits"] > self.longest["visits"]:
				self.longest = self.streak | dict(throughStep=v["Step"], throughRoom=last["Room"])
			self.opening = None


def scan(path, args, errors):
	frames = read(path)
	first = next(frames)
	start, v = first["Start"], first["View"]
	# V1 didn't record the mode. Its title also identifies a fork at step zero.
	resumed = first.get("Resumed", False) or bool(start["Prefix"]) or " ↳ " in v["Detail"]
	# In the frozen candidate a replay from a prepared kit can reuse a catalogue without its menu start.
	group = dict(version=v["Version"], catalogue=start["Catalogue"], sample=start.get("Sample"),
		mode=first.get("Mode", "unknown"), assisted=resumed or v["Assisted"], resumed=resumed)
	info = dict(path=str(path), hero=v["Hero"], seed=v["Seed"])
	stats = dict(marks=0, retries=0, decisions=0, decisionMs=0)
	hits = Matches(args.limit)
	unchanged = Unchanged()
	last = v
	item = result = None
	waiting = []
	try:
		for frame in chain((first,), frames):
			v = frame["View"]
			action = v["Action"]
			group["assisted"] |= v["Assisted"] or action in ("edit", "win")
			if action == "mark":
				stats["marks"] += 1
				if args.marks:
					mark = fields(v, STATE) | dict(ms=v["Ms"], note=v["Detail"], previous=decision(last),
						next=None, shot=v["Shot"] if re.fullmatch(r"mark-[0-9a-fA-F]+\.png", v["Shot"]) else None)
					hits.add(mark)
					if hits.count <= hits.limit:
						waiting.append(mark)
			elif action in ("won", "lost"):
				result = action
			elif frame["Command"] is not None:
				for mark in waiting:
					mark["next"] = decision(v)
				waiting.clear()
				# Markers don't split an interval. Settlement resets the clock for the next choice.
				if action not in ("finish", "edit", "win"):
					elapsed = v["Ms"] - last["Ms"]
					stats["decisions"] += 1
					stats["decisionMs"] += elapsed
					stats["retries"] += action == "retry"
					if args.slow_ms and elapsed >= args.slow_ms:
						hits.add(fields(last, STATE) | dict(waitMs=elapsed, decision=decision(v)), elapsed)
				unchanged.observe(last, v)
				last = v
			if args.item and item is None:
				for kind in ("Spells", "Relics"):
					if any(name.casefold() == args.item.casefold() for name in v[kind]):
						item = dict(step=v["Step"], room=v["Room"], kind=kind[:-1].lower())
						break
		end = v["Action"] if v["Action"] in EXITS else "open"
		if result and (end != "open" or v["Phase"] in ("Won", "Lost")):
			end = result
	except Truncated as error:
		if not args.marks:
			raise
		errors.append(dict(path=str(path), error=str(error)))
		end = "truncated"
	if args.item and not item:
		return
	stats["stagnant"] = unchanged.longest["visits"]
	info.update(end=end)
	if args.stagnant:
		if stats["stagnant"] >= args.stagnant:
			hits.add(unchanged.longest, stats["stagnant"])
	elif not (args.slow_ms or args.marks or args.compare):
		hits.add(stats | dict(ms=v["Ms"], step=v["Step"], room=v["Room"]) | (item or {}))
	return group, info, stats, hits


def query(inputs, args):
	paths, errors, groups = set(), [], {}
	for source in inputs:
		try:
			files = [source] if not source.is_dir() else [*source.glob("run-*.jsonl"), *source.glob("*/run-*.jsonl")]
			if not files:
				raise ValueError("no run files")
			paths.update(path.resolve() for path in files)
		except (OSError, ValueError) as error:
			errors.append(dict(path=str(source), error=str(error)))
	rows = Matches(args.limit)
	matched = opened = 0
	for path in sorted(paths):
		try:
			recording = scan(path, args, errors)
		except (OSError, ValueError) as error:
			errors.append(dict(path=str(path), error=str(error)))
			continue
		if not recording:
			continue
		group, info, stats, hits = recording
		if not args.compare and not hits.count:
			continue
		matched += 1
		rows.merge(hits, group | info)
		if info["end"] == "truncated":
			continue
		if info["end"] == "open":
			opened += 1
			continue
		data = groups.setdefault(tuple(group.values()), group | dict(runs=0, ends=Counter(),
			marks=0, decisions=0, decisionMs=0, retries=0, maxStagnant=0))
		data["runs"] += 1
		data["ends"][info["end"]] += 1
		for name in ("marks", "decisions", "decisionMs", "retries"):
			data[name] += stats[name]
		data["maxStagnant"] = max(data["maxStagnant"], stats["stagnant"])
	for data in groups.values():
		total = data.pop("decisionMs")
		data["meanDecisionMs"] = round(total / data["decisions"]) if data["decisions"] else None
	output = dict(files=len(paths), matched=matched, open=opened, groups=list(groups.values()), errors=errors)
	if args.compare:
		output["source"] = str(inputs[0])
	else:
		output.update(count=rows.count, rows=[row for _, _, row in sorted(rows.heap, reverse=True)])
	return output


def main(argv=None):
	parser = argparse.ArgumentParser(description=__doc__)
	parser.add_argument("paths", type=Path, nargs="+", help="run file, session folder or sessions root")
	parser.add_argument("--item", help="only recordings that equipped this exact display name (case insensitive)")
	parser.add_argument("--limit", type=int, default=20, help="maximum detail rows, default 20")
	view = parser.add_mutually_exclusive_group()
	view.add_argument("--marks", action="store_true", help="feedback with adjacent commands and recorded state")
	view.add_argument("--slow-ms", type=int, help="active intervals at least this long, including animation")
	view.add_argument("--stagnant", type=int, help="at least N consecutive shops left without a build choice")
	view.add_argument("--compare", type=Path, help="compare two sources descriptively, grouped by build and recording conditions")
	args = parser.parse_args(argv)
	if args.item is not None and not args.item.strip():
		parser.error("expected a display name")
	if any(n is not None and n < 1 for n in (args.limit, args.slow_ms, args.stagnant)):
		parser.error("expected a positive threshold and limit")
	if args.compare and len(args.paths) != 1:
		parser.error("expected one source before --compare")
	left = query(args.paths, args)
	if args.compare:
		right = query([args.compare], args)
		print(json.dumps(dict(left=left, right=right), separators=(",", ":")))
		return int(bool(left["errors"] or right["errors"]))
	print(json.dumps(left, separators=(",", ":")))
	return int(bool(left["errors"]))


if __name__ == "__main__":
	sys.exit(main())
