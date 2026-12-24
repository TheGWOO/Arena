"""Synthetic CSV fixtures only. No playtest data or claims about player behaviour."""
from contextlib import redirect_stdout, redirect_stderr
import csv
from io import StringIO
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

if __package__:
	from . import calibrate
else:
	import calibrate


PREDICTION = dict(build="synthetic", setup="last", hero="rodeur", seed=str(2**64 - 1),
	policy="plan-choc", first_spell="javelot", first_target="D2", first_door="couloir",
	first_pick="estoc", turns="20", outcome="Won", split="calibration")
HOLDOUT = dict(PREDICTION, split="validation", seed="1", first_door="s1n")


def observation(source=PREDICTION, **changes):
	row = dict(source, person="1", attempt="1", seconds="")
	del row["policy"]
	return row | changes


def write(path, records):
	with path.open("w", encoding="utf-8", newline="") as stream:
		writer = csv.DictWriter(stream, fieldnames=records[0])
		writer.writeheader()
		writer.writerows(records)


class CalibrationTests(unittest.TestCase):
	def setUp(self):
		folder = TemporaryDirectory()
		self.addCleanup(folder.cleanup)
		self.forecasts = Path(folder.name) / "predictions.csv"
		self.notes = Path(folder.name) / "sheet.csv"
		write(self.forecasts, [PREDICTION, HOLDOUT])

	def cli(self, *args):
		with redirect_stdout(StringIO()) as output, redirect_stderr(StringIO()):
			calibrate.main([str(self.forecasts), *map(str, args)])
		return output.getvalue()

	def compare(self, *attempts):
		write(self.notes, attempts)
		return self.cli(self.notes, "--split", "calibration")

	def test_sheet_hides_forecasts_preserves_seeds_and_cannot_overwrite_notes(self):
		write(self.forecasts, [PREDICTION, dict(PREDICTION, policy="alternate")])
		self.cli("--sheet", self.notes)
		with self.notes.open(encoding="utf-8") as stream:
			row, = csv.DictReader(stream)
		self.assertEqual(row["seed"], "18446744073709551615")
		self.assertNotIn("policy", row)
		self.assertTrue(all(not row[k] for k in calibrate.NOTES))
		self.assertIn("No observations", self.cli(self.notes, "--split", "calibration"))
		with self.assertRaises(FileExistsError):
			self.cli("--sheet", self.notes)

	def test_people_weighted_equally_per_metric_despite_repeated_wins_and_quit(self):
		report = self.compare(observation(), observation(attempt="2"),
			observation(person="2", first_target="C5", first_pick="skip", turns="30"),
			observation(person="3", first_spell="", first_target="", first_pick="", first_door="",
				outcome="Quit", turns="0", seconds="25"))
		self.assertIn("first_target agreement 50.0% (people=2, attempts=3)", report)
		self.assertIn("first_pick agreement 50.0%", report)
		self.assertIn("both won +5.00 (people=2, attempts=3)", report)
		self.assertIn("'Quit': 1", report)
		self.assertIn("observed seconds per start 25.0", report)

	def test_bot_cap_and_help_never_count_as_defeats(self):
		write(self.forecasts, [PREDICTION, dict(PREDICTION, policy="capped", outcome="Fighting")])
		report = self.compare(observation(outcome="Lost"), observation(person="2", outcome="Help"))
		self.assertIn("'Help': 1", report)
		self.assertIn("'Fighting': 2", report)
		self.assertIn("outcome agreement n/a", report)
		self.assertIn("percentage points -100.0 (people=1, attempts=1)", report)
		self.assertNotIn("both won +", report)

	def test_same_seed_and_person_stay_separate_by_setup_and_hero(self):
		hero = dict(PREDICTION, hero="bretteur", first_door="s1n")
		setup = dict(PREDICTION, setup="classic", first_target="C5")
		write(self.forecasts, [PREDICTION, hero, setup])
		report = self.compare(observation(), observation(hero, attempt="2"), observation(setup, attempt="3"))
		self.assertEqual(report.count("first_target agreement 100.0% (people=1, attempts=1)"), 3)
		self.assertEqual(report.count("first_door agreement 100.0%"), 3)

	def test_validation_reports_only_held_out_people_and_frozen_policy(self):
		write(self.forecasts, [r for p in (PREDICTION, HOLDOUT) for r in (p, dict(p, policy="alternate"))])
		report = self.compare(observation(outcome="Lost"), observation(HOLDOUT, person="2"))
		self.assertIn("outcome agreement 0.0%", report)
		self.assertNotIn("'Won': 2", report)
		with self.assertRaises(SystemExit):
			self.cli(self.notes, "--split", "validation")
		check = self.cli(self.notes, "--split", "validation", "--policy", "plan-choc")
		self.assertIn("outcome agreement 100.0%", check)
		self.assertNotIn("Lost", check)
		self.assertNotIn("alternate", check)

	def test_mismatched_starts_invalid_decisions_and_leaks_fail_closed(self):
		for error in [dict(split="validation"), dict(seed="1e3"), dict(seed=str(2**64)),
				dict(build="other"), dict(setup="classic"), dict(hero="bretteur"),
				dict(first_target="A0"), dict(first_door="s1h"), dict(first_pick="typo"),
				dict(first_spell="bourrade"), dict(person="01"), dict(outcome="Fighting")]:
			with self.subTest(error=error), self.assertRaises(ValueError):
				self.compare(observation(**error))
		with self.assertRaisesRegex(ValueError, "person crosses"):
			self.compare(observation(), observation(HOLDOUT, attempt="2"))
		with self.assertRaisesRegex(ValueError, "duplicate attempt"):
			self.compare(observation(), observation())

	def test_invalid_forecast_panels(self):
		for extra in [PREDICTION, dict(PREDICTION, split="validation", hero="bretteur"),
				dict(HOLDOUT, policy="absent-on-other-start")]:
			write(self.forecasts, [PREDICTION, extra])
			with self.subTest(extra=extra), self.assertRaises(ValueError):
				self.cli("--sheet", self.notes)


if __name__ == "__main__":
	unittest.main()
