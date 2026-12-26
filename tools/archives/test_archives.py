"""Exercise collisions that a flat union of the v6 files would miss."""
import re
import unittest

import build


class ArchiveTests(unittest.TestCase):
	@classmethod
	def setUpClass(cls):
		cls.rows = build.catalogue()["rows"]
		cls.items = {row["slug"]: row for row in cls.rows}

	def test_replacements_are_mutually_exclusive(self):
		def names(trial):
			return {r["name"] for r in self.rows if trial in r["modes"]}

		for trial in ("draft", "last", "convoy"):
			active = names(trial)
			self.assertIn("Meneur", active)
			self.assertNotIn("Garde", active)
			self.assertEqual("Guetteur" in active, trial == "convoy")
			self.assertEqual("Corbeau" in active, trial != "convoy")
			self.assertEqual("Fauve ardent" in active, trial != "convoy")
			self.assertEqual("Fauve" in active, trial == "convoy")
			self.assertEqual("Étau" in active, trial == "draft")
		self.assertNotEqual(self.items["reliques/fauve"]["text"], self.items["reliques/fauve-draft"]["text"])

	def test_cross_links_and_shared_ids(self):
		self.assertEqual(len(self.items), len(self.rows))
		self.assertEqual("Poigne", self.items["reliques/colosse"]["name"])
		self.assertEqual("Colosse", self.items["bestiaire/colosse"]["name"])
		for item in self.rows:
			self.assertNotRegex(item["text"], "[{}]")
			for slug in item.get("spells", []):
				self.assertIn(slug, self.items)
		for file in ("notes.js", "reader.js"):
			text = build.read(build.HERE / file)
			for key in re.findall(r'"((?:heros|sorts|reliques|bestiaire)/[\w-]+)"', text):
				self.assertIn(key, self.items)

	def test_explicit_zero_is_not_a_missing_field(self):
		self.assertEqual(0, self.items["sorts/saignee"]["cost"])
		self.assertEqual(0, self.items["sorts/entaille"]["uses"])
		self.assertEqual(1, self.items["sorts/bourrade"]["uses"])
