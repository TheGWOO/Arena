from copy import deepcopy
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

if __package__:
	from . import versions
else:
	import versions


def snapshot():
	first = dict(board="opener", encounter="original", status="Won", turns=1,
		bar=["a", "b"], relics=[], casts=[dict(id="a")] * 2)
	second = first | dict(board="fork", turns=3, status="Lost", casts=[dict(id="a"), dict(id="b")])
	return dict(format=1, engine="driver", library="cases", revision="old", game="content",
		policy=dict(setup="last", width=4), cases=[dict(seed=7, hero="rodeur")], limit=30,
		runs=[dict(status="Lost", rooms=[first, second])], situations=[dict(name="pack", ok=True)])


class VersionTests(unittest.TestCase):
	def test_same_starts_different_routes_and_survivors(self):
		a, b = snapshot(), snapshot()
		b["runs"][0]["rooms"][1]["board"] = "other"
		b["runs"][0]["rooms"].append(dict(board="extra"))
		b["runs"][0]["status"] = "Fighting"
		b["situations"][0]["ok"] = False
		report = versions.compare(a, b)
		self.assertEqual(1, report["matchedFights"])
		self.assertEqual(2, report["right"]["excludedFights"])
		self.assertEqual(1, report["left"]["uniqueSpellsPerFight"])
		self.assertEqual(0, report["left"]["transitions"])
		self.assertEqual(1, report["delta"]["capped"])
		self.assertEqual(1, len(report["divergences"]))

	def test_outcomes_and_changed_loadouts(self):
		a, b = snapshot(), snapshot()
		b["runs"][0]["rooms"][1].update(status="Won", turns=1, relics=["piste"])
		b["runs"][0]["status"] = "Won"
		delta = versions.compare(a, b)["delta"]
		self.assertEqual((1, 1, -1, -1), tuple(delta[k] for k in ("wins", "oneTurnWins", "turnsPerFight", "unchangedSlots")))

	def test_same_board_id_with_changed_enemies_is_not_an_identical_encounter(self):
		a, b = snapshot(), snapshot()
		b["runs"][0]["rooms"][1]["encounter"] = "different"
		self.assertEqual(1, versions.compare(a, b)["matchedFights"])

	def test_reject_incomplete_or_incomparable_panels(self):
		a = snapshot()
		for change in (dict(engine="another"), dict(library="another"), dict(cases=[dict(seed=8, hero="rodeur")]),
				dict(policy=dict(setup="last", width=14)), dict(limit=20), dict(runs=[])):
			with self.subTest(change=change), self.assertRaises(ValueError):
				versions.compare(a, deepcopy(a) | change)

	def test_snapshot_cannot_be_overwritten_or_partially_edited(self):
		with TemporaryDirectory() as directory:
			path = Path(directory) / "panel.json"
			versions.save(path, snapshot())
			self.assertEqual(snapshot(), versions.load(path))
			with self.assertRaises(FileExistsError):
				versions.save(path, snapshot())
			path.write_bytes(path.read_bytes().replace(b"opener", b"edited"))
			with self.assertRaises(ValueError):
				versions.load(path)
