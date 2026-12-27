"""Build the portable French reader from the active exploration catalogues with Arena.Core."""
import argparse
import base64
import json
from pathlib import Path
import re
import struct
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
GAME = ROOT / "game"
GROUPS = {"heroes": "heros", "spells": "sorts", "relics": "reliques", "enemies": "bestiaire"}


def read(path):
	return path.read_text(encoding="utf-8")


def content(stem):
	return json.loads(read(GAME / "content" / f"{stem}.json"))


def cuts():
	# Share the rectangles used by the game instead of maintaining another atlas.
	result = {}
	for file, folder in (("Art", "portraits"), ("Prints", "blocks")):
		source = read(GAME / f"scripts/Fx/{file}.cs")
		pattern = r'\["(\w+)"\] = (?:new)?\("(\w+)", (?:new Rect2\()?([\d, ]+)\)'
		for key, sheet, rect in re.findall(pattern, source):
			result[folder, key] = [f"{folder}/{sheet}", *map(int, rect.split(","))]
	return result


def load_index():
	with tempfile.TemporaryDirectory() as temp:
		output = Path(temp) / "index.json"
		subprocess.run(["dotnet", "run", "--project", str(HERE / "Index.csproj"), "--",
			str(GAME / "content"), str(output)], cwd=ROOT, check=True)
		return json.loads(read(output))


def keywords(row, text, labels):
	ids = set(re.findall(r"\{(\w+)(?=[|}])", text))
	# Some descriptions use plain verbs even though the spell has a named effect.
	mapping = {"pull": "attraction", "push": "poussee", "teleport": "teleport", "swap": "echange"}
	if row.get("effect") in mapping:
		ids.add(mapping[row["effect"]])
	if row.get("area", "cell") != "cell":
		ids.add("zone")
	if row.get("status") == "prey":
		ids.add("proie")
	if row.get("turns"):
		ids.add("tourner")
	if "heavy" in row.get("quirks", []):
		ids.add("lourd")
	if row.get("attack") == "charge":
		ids.add("charge")
	return sorted(labels[k] for k in ids)


def catalogue():
	index = load_index()
	trials = {t: d["name"] for t, d in index.items()}
	labels = dict(re.findall(r'\["(\w+)"\] = new\("([^"]+)", Family\.',
		read(GAME / "scripts/View/Keywords.cs")))
	by_id = {t: {} for t in trials}
	zones = {z["id"]: z["name"] for z in content("archetypes")["archetypes"]}
	atlas = cuts()
	rows = []
	for kind, group in GROUPS.items():
		base = {r["id"]: r for r in content(kind)[kind]}
		variants = {}
		for trial, active in index.items():
			for row in active[kind]:
				key = row["id"]
				# Same game ID, sometimes an entirely different effect or actor.
				variants.setdefault((key, json.dumps(row, sort_keys=True)), []).append(trial)

		for (key, raw), modes in variants.items():
			row = json.loads(raw)
			slug = group + "/" + key
			if key in base and row != base[key]:
				slug += "-" + modes[0]
			folder = "portraits" if kind in ("heroes", "enemies") else "blocks"
			art = atlas[folder, "hero" if key == "bretteur" else key]
			trait = row.get("trait", {})
			description = trait["text"] if trait else row["text"]
			tags = keywords(row, description, labels)
			description = re.sub(r"\{(\w+)(?:\|([^}]+))?\}", lambda m: m[2] or m[1], description)
			item = dict(slug=slug, group=group, keywords=tags, name=row["name"], modes=modes, art=art,
				text=description.replace("'", "’"), zones=[zones[z] for z in row.get("zones", [])])
			if kind == "heroes":
				item.update(trait=trait["name"], hp=row["hp"], ap=row["action_points"], mp=row["movement_points"])
				item["spells"] = {mode: index[mode]["bars"][key] for mode in modes}
			if kind == "spells":
				item.update(cost=row["cost"], base=row.get("base", 0), reach=row.get("range", [1, 1]),
					uses=row.get("uses", 1), pattern=row.get("pattern"))
			if kind in ("spells", "relics"):
				item["rarity"] = row.get("rarity", "common")
				for mode in modes:
					if key in by_id[mode]:
						raise ValueError("Ambiguous synergy ID " + key)
					by_id[mode][key] = slug
				if kind == "relics":
					item["gold"] = index[modes[0]]["prices"].get(key)
			if kind == "enemies":
				item.update(boss=key in ("colosse", "scarabee", "behemoth", "fourgon"),
					quirks=row.get("quirks", []), attack=row["attack"])
			rows.append(item)
	for hero in (row for row in rows if row["group"] == "heros"):
		for mode, bar in hero["spells"].items():
			hero["spells"][mode] = [by_id[mode][spell] for spell in bar]
	# Merge identical edges, retaining the trials where each pairing actually exists.
	edges = {}
	for trial, data in index.items():
		for edge in data["links"]:
			ids = by_id[trial]
			link = ids[edge["From"]], ids[edge["To"]], edge["Via"], edge["Sign"]
			edges.setdefault(link, []).append(trial)
	return dict(trials=trials, rows=rows, links=[[*link, modes] for link, modes in edges.items()])


def pack(data, directory=None):
	paths = {item["art"][0] for item in data["rows"]} | {"sprites/hero", "sprites/brute"}
	pngs = {key: (GAME / f"art/{key}.png").read_bytes() for key in sorted(paths)}
	pngs["cover"] = (HERE / "arene.png").read_bytes()
	data["sizes"] = {k: struct.unpack(">II", v[16:24]) for k, v in pngs.items()}
	for row in data["rows"]:
		sheet, x, y, w, h = row["art"]
		width, height = data["sizes"][sheet]
		if x + w > width or y + h > height:
			raise ValueError("Invalid crop for " + row["name"])
	if directory:
		urls = {}
		for key, blob in pngs.items():
			urls[key] = "art/" + key + ".png"
			dest = directory / urls[key]
			dest.parent.mkdir(parents=True, exist_ok=True)
			dest.write_bytes(blob)
		return urls
	return {key: base64.b64encode(value).decode("ascii") for key, value in pngs.items()}


def build(target, *, web=False, data=None):
	if web:
		target.mkdir(parents=True)
		target = target / "index.html"
	if data is None:
		data = catalogue()
	images = pack(data, target.parent if web else None)
	page = read(HERE / "index.html")
	for key, value in {
		"STYLE": read(HERE / "style.css"),
		"DATA": json.dumps(data, ensure_ascii=False).replace("<", "\\u003c"),
		"IMAGES": json.dumps(images),
		"NOTES": read(HERE / "notes.js"),
		"FILTERS": read(HERE / "filters.js"),
		"READER": read(HERE / "reader.js"),
	}.items():
		page = page.replace(f"/*{key}*/", value)
	target.parent.mkdir(parents=True, exist_ok=True)
	with target.open("x", encoding="utf-8", newline="\n") as out:
		out.write(page)
	print(f"{len(data['rows'])} entries -> {target}")


if __name__ == "__main__":
	parser = argparse.ArgumentParser(description=__doc__)
	parser.add_argument("target", type=Path, help="New .html file or new site directory")
	parser.add_argument("--web", action="store_true", help="Write a site with separate assets")
	args = parser.parse_args()
	build(args.target, web=args.web)
