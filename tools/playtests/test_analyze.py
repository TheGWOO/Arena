"""Synthetic lab recordings. Exercise the CLI against both sides of each filter."""
from contextlib import redirect_stdout
from io import StringIO
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

if __package__:
	from . import analyze
else:
	import analyze


VERSION = "1-fixture-0123456789ABCDEF"


class Tape:
	def __init__(self, mode="observe", resumed=False, **state):
		start = dict(Catalogue="reference", Seed=2**64 - 1, Prefix=[])
		view = dict(RunId="run-001", Action="start", Step=0, Ms=0, Phase="Fighting", Board="a", Turn=1, Room=1,
			Hp=10, Ap=2, Mp=1, Gold=0, Damage=0, Target="", Spells=["Arc"], Relics=[], Offers=[], Detail="",
			Hero="A", Seed=str(start["Seed"]), Version=VERSION, Shot="", Assisted=resumed) | state
		self.frames = [dict(Start=start, Command=None, Check="0"*16, View=view)]
		if mode:
			self.frames[0].update(Mode=mode, Resumed=resumed)

	def add(self, action, delay=1, **state):
		previous = self.frames[-1]["View"]
		event = action in ("quit", "lost", "won", "abandon", "fork", "mark", "replay")
		command = None if event else dict(Verb=action[0].upper() + action[1:])
		view = previous | dict(Action=action, Step=previous["Step"] + int(not event), Ms=previous["Ms"] + delay,
			Detail="", Shot="", Damage=0, Target="") | state
		self.frames.append(dict(Start=None, Command=command, View=view, Check=f"{view['Step']:016X}"))
		return self

	def visit(self, room, *actions):
		self.add("finish", Phase="Reward").add("skip", Phase="Shop")
		for action in actions:
			self.add(action)
		return self.add("leave", Phase="Fighting", Room=room+1)

	def write(self, folder, name="run-001", tail=""):
		folder.mkdir(parents=True, exist_ok=True)
		path = folder / f"{name}.jsonl"
		path.write_text("".join(json.dumps(f) + "\n" for f in self.frames) + tail, encoding="utf-8")
		return path


class PlaytestQueries(unittest.TestCase):
	def setUp(self):
		folder = TemporaryDirectory()
		self.addCleanup(folder.cleanup)
		self.root = Path(folder.name).resolve()

	def query(self, *args, status=0):
		with redirect_stdout(StringIO()) as output:
			code = analyze.main(list(map(str, args)))
		self.assertEqual(code, status, output.getvalue())
		return json.loads(output.getvalue())

	def test_feedback_and_delay_use_the_visible_offer_and_local_step(self):
		path = (Tape().add("finish", 9000, Phase="Reward", Offers=["Écu", "Épée"], Gold=3)
			.add("mark", 1700, Detail="Pourquoi ?", Shot="mark-abc.png").add("mark", 200)
			.add("choose", 100, Detail="Écu", Relics=["Écu"], Phase="Shop", Offers=["Flèche"])
			.add("quit", 10000).write(self.root))
		a, b = self.query(path, "--marks")["rows"]
		self.assertEqual((a["path"], a["step"], a["previous"]["action"]), (str(path), 1, "finish"))
		self.assertEqual((a["note"], a["shot"], b["shot"]), ("Pourquoi ?", "mark-abc.png", None))
		self.assertEqual(a["next"], b["next"])
		self.assertEqual(a["next"]["detail"], "Écu")
		only, = self.query(path, "--slow-ms", 2000)["rows"]
		self.assertEqual((only["step"], only["waitMs"], only["decision"]["step"]), (1, 2000, 2))
		self.assertEqual((only["phase"], only["gold"], only["offers"]), ("Reward", 3, ["Écu", "Épée"]))

	def test_item_means_ever_equipped_not_offered_or_retained(self):
		path = (Tape(mode="tools").add("edit", Assisted=True, Spells=["Éclair"])
			.add("finish", Phase="Reward", Offers=["Écu", "Épée"])
			.add("choose", Phase="Shop", Relics=["Écu"]).add("buy", Relics=["Masque"]).add("quit").write(self.root))
		self.assertEqual(self.query(path, "--item", "Épée")["matched"], 0)
		self.assertEqual(self.query(path, "--item", "Arc")["rows"][0]["step"], 0)
		item, = self.query(path, "--item", "ÉCU")["rows"]
		self.assertEqual((item["kind"], item["step"]), ("relic", 3))

	def test_stagnation_requires_consecutive_full_visits_including_invisible_upgrades(self):
		for reset in ("buy", "engrave", "pact"):
			with self.subTest(reset=reset):
				path = (Tape(mode="tools", resumed=True, Phase="Shop").add("leave", Phase="Fighting", Room=2)
					.visit(2).visit(3, reset).visit(4, "reroll").visit(5).add("quit").write(self.root))
				row, = self.query(path, "--stagnant", 2)["rows"]
				self.assertEqual((row["room"], row["throughRoom"], row["visits"]), (4, 5, 2))
				self.assertEqual(self.query(path, "--stagnant", 3)["matched"], 0)

	def test_paying_for_a_pack_breaks_a_streak_even_if_all_cards_are_refused(self):
		path = (Tape(Gold=6).visit(1).add("finish", Phase="Reward").add("skip", Phase="Shop")
			.add("openPack", Phase="Pack", Gold=3).add("skip", Phase="Shop")
			.add("leave", Phase="Fighting", Room=3).visit(3).visit(4).add("quit").write(self.root))
		row, = self.query(path, "--stagnant", 2)["rows"]
		self.assertEqual((row["room"], row["visits"]), (3, 2))
		self.assertEqual(self.query(path, "--stagnant", 3)["matched"], 0)

	def test_a_catalogue_only_restart_is_not_a_menu_start(self):
		for i, sample in enumerate(("last", None), 1):
			tape = Tape(mode="tools").add("quit")
			tape.frames[0]["Start"].update(Catalogue="last", Sample=sample)
			tape.write(self.root, f"run-{i:03}")
		groups = self.query(self.root)["groups"]
		self.assertEqual({g["sample"]: g["runs"] for g in groups}, {"last": 1, None: 1})

	def test_distinct_sessions_overlapping_paths_and_global_limit(self):
		a = Tape().add("move", 300).add("retry", 100).add("quit").write(self.root / "a")
		b = Tape().add("move", 400).add("retry", 500).add("abandon").write(self.root / "b")
		result = self.query(self.root, a.parent, b, "--slow-ms", 100, "--limit", 1)
		self.assertEqual((result["files"], result["matched"], result["count"]), (2, 2, 4))
		row, = result["rows"]
		self.assertEqual((row["path"], row["waitMs"]), (str(b), 500))
		group, = result["groups"]
		self.assertEqual((group["runs"], group["meanDecisionMs"], group["retries"]), (2, 325, 2))

	def test_comparison_separates_modes_versions_assistance_and_local_segments(self):
		left, right = self.root / "a", self.root / "b"
		Tape().add("finish", Phase="Won").add("won").add("replay").write(left)
		Tape(Version=VERSION.replace("fixture", "another")).add("quit").write(left, "run-002")
		Tape("tools").add("quit").write(left, "run-003")
		Tape("tools").add("move").add("edit", Assisted=True).add("quit").write(left, "run-004")
		Tape("tools", resumed=True).add("quit").write(left, "run-005")
		v1 = Tape(mode=None, Assisted=True).add("retry").add("fork")
		v1.frames[0]["Start"]["Prefix"] = [dict(Verb="Retry")]
		v1.write(right)
		comparison = self.query(left, "--compare", right)
		groups = comparison["left"]["groups"]
		self.assertEqual(len(groups), 5)
		self.assertEqual(groups[0]["ends"], {"won": 1})
		self.assertEqual([(g["assisted"], g["resumed"]) for g in groups if g["mode"] == "tools"],
			[(False, False), (True, False), (True, True)])
		resumed, = comparison["right"]["groups"]
		self.assertEqual((resumed["mode"], resumed["resumed"], resumed["retries"]), ("unknown", True, 1))

	def test_partial_and_corrupt_files_never_skew_complete_ones(self):
		Tape().add("move", 8).add("quit").write(self.root)
		Tape().add("move", 800).write(self.root, "run-002")
		Tape().add("move", 800).add("quit").write(self.root, "run-003", tail='{"View":')
		Tape(Version="3-unknown-0123456789ABCDEF").add("quit").write(self.root, "run-004")
		Tape().add("move").add("mark", Step=2).write(self.root, "run-005")
		Tape().add("move").add("retry", -1).write(self.root, "run-006")
		Tape(Spells="Arc").write(self.root, "run-007")
		output = self.query(self.root, status=1)
		self.assertEqual((output["files"], output["open"], output["matched"]), (7, 1, 2))
		self.assertEqual(len(output["errors"]), 5)
		self.assertIn("line 4", output["errors"][0]["error"])
		self.assertEqual(output["groups"][0]["meanDecisionMs"], 8)
		self.assertEqual(output["rows"][1]["end"], "open")

	def test_only_feedback_can_be_recovered_before_a_torn_final_line(self):
		prefix = Tape().add("cast", Target="D2").add("mark", Detail="À revoir")
		prefix.write(self.root, tail='{"View":')
		prefix.write(self.root, "run-002", tail='{"View":\n{}\n')
		self.assertEqual(self.query(self.root, status=1)["rows"], [])
		feedback = self.query(self.root, "--marks", status=1)
		self.assertEqual((len(feedback["errors"]), feedback["groups"]), (2, []))
		note, = feedback["rows"]
		self.assertEqual((note["end"], note["step"], note["note"], note["next"]), ("truncated", 1, "À revoir", None))


if __name__ == "__main__":
	unittest.main()
