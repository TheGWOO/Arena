"""Exercise collisions that a flat union of the v6 files would miss."""
import base64
import json
from pathlib import Path
import re
import tempfile
import unittest

import build


class ArchiveTests(unittest.TestCase):
	@classmethod
	def setUpClass(cls):
		data = build.catalogue()
		cls.rows = data["rows"]
		cls.links = data["links"]
		cls.data = data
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

	def test_home_links_cover_the_playable_starts(self):
		notes = build.read(build.HERE / "notes.js").split("const experiments = [", 1)[1]
		starts = re.findall(r'\bid: "([\w-]+)", title: "([^"]+)"', notes)
		self.assertCountEqual(starts, self.data["trials"].items())

	def test_explicit_zero_is_not_a_missing_field(self):
		self.assertEqual(0, self.items["sorts/saignee"]["cost"])
		self.assertEqual(0, self.items["sorts/entaille"]["uses"])
		self.assertEqual(1, self.items["sorts/bourrade"]["uses"])

	def test_named_effects_and_prices(self):
		self.assertIn("Attraction", self.items["sorts/etau"]["keywords"])
		self.assertEqual({"Échange", "Proie"}, set(self.items["sorts/appat"]["keywords"]))
		self.assertEqual(10, self.items["reliques/fauve-draft"]["gold"])
		for row in self.rows:
			if row["group"] == "reliques":
				self.assertEqual(row["rarity"] == "legendary", row["gold"] is None)

	def test_link_direction_sign_and_catalogue(self):
		for source, target, tag, sign, modes in self.links:
			self.assertTrue(tag and modes)
			self.assertIn(sign, (-1, 1))
			for slug in (source, target):
				self.assertTrue(set(modes) <= set(self.items[slug]["modes"]))
		self.assertIn(["reliques/elan", "sorts/etau", "allonge", 1, ["draft"]], self.links)
		self.assertIn(["reliques/elan", "sorts/etau", "arrêt au centre", -1, ["draft"]], self.links)
		self.assertIn(["reliques/fauve-draft", "reliques/detonateur", "explosion", 1, ["draft", "last"]],
			self.links)
		self.assertFalse(any("reliques/fauve" in link[:2] and link[2] == "explosion" for link in self.links))

	def test_same_reader_and_illustrations_for_web_and_offline(self):
		with tempfile.TemporaryDirectory() as temp:
			web, offline = Path(temp) / "dist", Path(temp) / "reader.html"
			build.build(web, web=True, data=self.data)
			build.build(offline, data=self.data)
			page, single = build.read(web / "index.html"), build.read(offline)
			def split(html):
				start, rest = html.split("const images = ", 1)
				assets, end = rest.split(";\n", 1)
				return start + end, json.loads(assets)
			script, paths = split(page)
			other, embedded = split(single)
			self.assertEqual(script, other)
			self.assertEqual(set(paths), set(embedded))
			self.assertEqual({"index.html", *paths.values()},
				{p.relative_to(web).as_posix() for p in web.rglob("*") if p.is_file()})
			for key, path in paths.items():
				self.assertRegex(path, r"^art/[a-zA-Z0-9_/-]+\.png$")
				self.assertEqual((web / path).read_bytes(), base64.b64decode(embedded[key]))
