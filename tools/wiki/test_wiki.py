"""Exercise collisions that a flat union of the v6 files would miss."""
import base64
import json
from pathlib import Path
import re
import tempfile
import unittest

import build


class WikiTests(unittest.TestCase):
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
			for trial, bar in item.get("spells", {}).items():
				for slug in bar:
					self.assertIn(trial, self.items[slug]["modes"])
		for file in ("notes.js", "reader.js"):
			text = build.read(build.HERE / file)
			for key in re.findall(r'"((?:heros|sorts|reliques|bestiaire)/[\w-]+)"', text):
				self.assertIn(key, self.items)

	def test_home_links_cover_the_playable_starts(self):
		notes = build.read(build.HERE / "notes.js").split("const experiments = [", 1)[1]
		starts = re.findall(r'\bid: "([\w-]+)", title: "([^"]+)"', notes)
		self.assertCountEqual(starts, self.data["trials"].items())

	def test_lab_links_use_the_candidate_and_shipped_situations(self):
		reader = build.read(build.HERE / "reader.js")
		candidate = "Arena-Exploration-v6-Test"
		self.assertIn(candidate, build.read(build.ROOT / "tools/export.ps1"))
		for expected in (candidate, "Arena.exe", "F4", "Observation"):
			self.assertIn(expected, reader.split("function lab(", 1)[1].split("function log(", 1)[0])
		notes = build.read(build.HERE / "notes.js").split("const experiments = [", 1)[1]
		pins = re.findall(r'id: "(\w+)".*?pin: "([^"]+)"', notes, re.S)
		self.assertCountEqual([trial for trial, _ in pins], self.data["trials"])
		for trial, name in pins:
			path = build.ROOT / "tools/situations" / f"V6 - {name}.json"
			self.assertEqual(trial, json.loads(build.read(path))["Trail"]["Start"]["Sample"])

	def test_encounters_before_victory_include_the_optional_depot(self):
		def enemies(trial):
			return {r["name"] for r in self.rows if r["group"] == "bestiaire" and trial in r["modes"]}

		self.assertEqual({"Brute", "Lanceuse", "Meneur", "Chien", "Poudrier", "Colosse", "Scarabée",
			"Guetteur", "Fourgon"}, enemies("convoy"))
		self.assertEqual({"Brute", "Arbalétrier"}, enemies("draft") - enemies("last"))
		self.assertIn("Charge", self.items["bestiaire/fourgon"]["keywords"])

	def test_last_adds_each_missing_spell_once(self):
		for hero, special, extra in (("bretteur", "bourrade", "harpon"), ("rodeur", "harpon", "bourrade")):
			bars = self.items["heros/" + hero]["spells"]
			base = ["sorts/entaille", "sorts/" + special, "sorts/javelot"]
			self.assertEqual(base, bars["draft"])
			self.assertEqual(base, bars["convoy"])
			self.assertEqual(base + ["sorts/" + extra, "sorts/flair", "sorts/hallali"], bars["last"])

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
