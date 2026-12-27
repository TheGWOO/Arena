"""Adversarial fixtures for the paired panel and summary. No player data."""
from copy import deepcopy
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

if __package__:
	from . import paired, study
else:
	import paired
	import study


def run(status, turns=2):
	return dict(status=status, rooms=[dict(status="Playing" if status == "Fighting" else status, turns=turns,
		script=";".join(["keyname:Space;idle"] * turns), bar=[], casts=[], relics=[], hp=50, enemy_hp=80)],
		picks=[], offers=[], taken=[])


class StudyTests(unittest.TestCase):
	def setUp(self):
		self.plan = study.read(study.HERE / "search.json")

	def test_a_change_in_the_compiled_replay_code_invalidates_a_frozen_study(self):
		before = study.sources()
		read = Path.read_bytes
		tape = study.ROOT / "game/scripts/Lab/RunTape.cs"
		with patch.object(Path, "read_bytes", lambda p: read(p) + (b"\n" if p == tape else b"")):
			after = study.sources()
		self.assertEqual(before["game"], after["game"])
		self.assertNotEqual(before["engine"], after["engine"])

	def test_panels_are_disjoint_and_routes_balance_within_each_hero_and_focus(self):
		frozen = study.manifest(self.plan, "fixture")
		self.assertEqual(frozen, study.manifest(frozen["plan"], "fixture"))
		self.assertFalse(set(frozen["seeds"]["pilot"]) & set(frozen["seeds"]["confirmation"]))
		cases = list(study.cases(frozen, "pilot"))
		self.assertEqual(2*2*2*8, len(cases))
		self.assertEqual(set(range(8)), {r["route"] for r in cases[:8]})
		frozen = study.manifest(self.plan | dict(routing="rotate"), "fixture")
		cases = list(study.cases(frozen, "confirmation"))
		for hero in self.plan["heroes"]:
			for focus in self.plan["focuses"]:
				self.assertEqual(list(range(8)), sorted(x["route"] for x in cases
					if x["hero"] == hero and x["focus"] == focus))
		self.assertNotEqual(frozen["id"], study.manifest(self.plan, "fixture")["id"])

	def test_reject_ignored_switches_unknown_fields_and_unplayable_calibration(self):
		for change in (dict(a=dict(label="a", legacy=True, hp_weight=0)), dict(b=dict(label="b", widh=1)),
				dict(pilot=False), dict(limit=0), dict(focuses=["sang", "sang"]), dict(heroes=["typo"]),
				dict(extra="surprise"), dict(routing="adaptive", b=dict(label="short", setup="short")),
				dict(b=dict(label="same", legacy=True))):
			with self.subTest(change=change), self.assertRaises(ValueError):
				study.normalize(self.plan | change)
		with self.assertRaises(ValueError):
			study.unique([("pilot", 2), ("pilot", 3)])

	def test_missing_duplicate_shared_wrong_board_or_false_stop_invalidates_panel(self):
		job = study.batch(study.manifest(self.plan, "fixture"), "pilot")
		job["cases"] = job["cases"][:1]
		row = dict(job["cases"][0], id=job["id"], a=run("Lost"), b=run("Fighting", 30), replays=[])
		for arm in "ab":
			row[arm]["rooms"][0]["board"] = "s1a"
		with TemporaryDirectory() as tmp:
			path = Path(tmp) / "panel.jsonl"

			def load(*rows):
				path.write_text("".join(json.dumps(x) + "\n" for x in rows), encoding="utf-8")
				return study.load_panel(path, job)[0]

			self.assertEqual([row], load(row))
			with self.assertRaises(ValueError):
				load()
			with self.assertRaises(ValueError):
				load(row, row)
			with self.assertRaises(ValueError):
				load(row | {"id": "confirmation"})
			wrong = deepcopy(row)
			for arm in "ab":
				wrong[arm]["rooms"][0]["board"] = "boss3"
			with self.assertRaisesRegex(ValueError, "Wrong board"):
				load(wrong)
			row["b"]["rooms"][0]["turns"] = 31
			with self.assertRaises(ValueError):
				load(row)

	def test_even_a_legal_door_can_break_a_forced_pair(self):
		job = study.batch(study.manifest(self.plan, "fixture"), "pilot")
		row = dict(job["cases"][0], id=job["id"], a=run("Lost"), b=run("Lost"), replays=[])
		layout = study.boards(study.catalogue("run"), row["seed"])
		for arm in "ab":
			other = layout[1][1]
			row[arm]["picks"] = ["door:" + other]
			row[arm]["rooms"] = [dict(run("Won")["rooms"][0], board="s1a"),
				dict(run("Lost")["rooms"][0], board=other)]
		with self.assertRaisesRegex(ValueError, "Wrong path"):
			study.verify(row, job, layout)
		row["route"] = None
		study.verify(row, job, layout)

	def test_replay_indices_scripts_and_file_integrity(self):
		job = study.batch(study.manifest(self.plan, "fixture"), "pilot")
		job["cases"] = job["cases"][:1]
		row = dict(job["cases"][0], id=job["id"], a=run("Lost", 1), b=run("Lost", 2), replays=[1])
		for arm in "ab":
			row[arm]["rooms"][0]["board"] = "s1a"
		layout = study.boards(study.catalogue("run"), row["seed"])
		study.verify(row, job, layout)
		for indices in ([0], [1, 1], [True], [2], [-1]):
			with self.assertRaisesRegex(ValueError, "indices"):
				study.verify(row | dict(replays=indices), job, layout)
		with TemporaryDirectory() as tmp:
			folder = Path(tmp)
			path = folder / "pilot.jsonl"
			path.write_bytes(study.canonical(row))
			path.with_suffix(".sha256").write_text(study.sha256(path.read_bytes()).hexdigest())
			study.checked_panel(folder, job, "pilot")
			path.write_bytes(study.canonical(row | dict(replays=[])))
			with self.assertRaisesRegex(ValueError, "Changed"):
				study.checked_panel(folder, job, "pilot")
		row["b"]["rooms"][0]["script"] = "bad"
		with self.assertRaisesRegex(ValueError, "script"):
			study.verify(row, job, layout)

	def test_future_doors_do_not_multiply_local_evidence(self):
		row = dict(seed=10, hero="rodeur", focus="sang", a=run("Lost"), b=run("Won"), replays=[1])
		all_pairs, prefixes = paired.exchanges([row | dict(route=i) for i in range(8)] + [row | dict(seed=12)])
		self.assertEqual((9, 2), (len(all_pairs), len(prefixes)))

	def test_repeated_study_marks_reused_samples_even_when_revision_changes(self):
		old = study.manifest(self.plan, "one")
		repeat = study.manifest(self.plan, "two", old["id"])
		self.assertEqual(old["seeds"], repeat["seeds"])
		self.assertNotEqual(old["id"], repeat["id"])
		self.assertEqual(old["id"], repeat["repeat"])

	def test_one_seed_carries_all_replicated_starts(self):
		rows = [dict(seed=i, a=run("Lost"), b=run("Won" if i % 2 else "Lost")) for i in range(8)]
		self.assertEqual(paired.blocks(rows), paired.blocks(rows * 8))
		self.assertEqual(paired.interval(paired.blocks(rows), 2), paired.interval(paired.blocks(rows[::-1]), 2))
		self.assertIn("unavailable", paired.interval([0] * 100, 2))
		self.assertIn("Too few", paired.interval([1, 0], 2))
		with self.assertRaises(ValueError):
			paired.blocks(rows + [rows[0]])

	def test_stops_have_their_own_direction_and_pace_uses_double_wins_only(self):
		rows = [dict(a=run("Won", 10), b=run("Won", 5)), dict(a=run("Fighting", 30), b=run("Won")),
			dict(a=run("Lost"), b=run("Fighting", 30)), dict(a=run("Lost"), b=run("Won"))]
		text = "\n".join(paired.outcomes(rows))
		self.assertIn("+50.00 pp", text)
		self.assertIn("[+25.00, +75.00]", text)
		self.assertIn("1/0/0 | 1/0/1 | 1/0/0", text)
		self.assertIn("Both won 1. Turns saved (A-B) median 5", text)
		self.assertIn("Conditional pace unavailable", paired.outcomes(rows[1:])[-1])


if __name__ == "__main__":
	unittest.main()
