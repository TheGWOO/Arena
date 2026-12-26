"""Build the portable French reader from the active exploration catalogues (stdlib only)."""
import argparse
import base64
import json
from pathlib import Path
import re
import struct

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


def catalogue():
	trials = {t["id"]: t["name"] for t in content("exploration")["trials"]}
	manifest = read(ROOT / "src/Arena.Core/Content/TrialSource.cs")
	patches = {k: re.findall(r'"([\w.]+)\.json"', v)
		for k, v in re.findall(r'\["(\w+)"\] = \[(.*?)\]', manifest)}
	zones = {z["id"]: z["name"] for z in content("archetypes")["archetypes"]}
	atlas = cuts()
	rows = []
	for kind, group in GROUPS.items():
		base = {r["id"]: r for r in content(kind)[kind]}
		variants = {}
		for trial in trials:
			active = base.copy()
			for stem in patches[trial]:
				if stem.endswith("." + kind):
					active.update({r["id"]: r for r in content(stem)[kind]})
			for key, row in active.items():
				# Same game ID, sometimes an entirely different effect or actor.
				variants.setdefault((key, json.dumps(row, sort_keys=True)), []).append(trial)

		for (key, raw), modes in variants.items():
			row = json.loads(raw)
			if row.get("object"):
				continue
			slug = group + "/" + key
			if key in base and row != base[key]:
				slug += "-" + modes[0]
			folder = "portraits" if kind in ("heroes", "enemies") else "blocks"
			art = atlas[folder, "hero" if key == "bretteur" else key]
			trait = row.get("trait", {})
			description = trait["text"] if trait else row["text"]
			description = re.sub(r"\{(\w+)(?:\|([^}]+))?\}", lambda m: m[2] or m[1], description)
			item = dict(slug=slug, group=group, name=row["name"], modes=modes, art=art,
				text=description.replace("'", "’"), zones=[zones[z] for z in row.get("zones", [])])
			if kind == "heroes":
				item.update(trait=trait["name"], hp=row["hp"], ap=row["action_points"],
					mp=row["movement_points"], spells=["sorts/" + s for s in row["bar"]])
			if kind == "spells":
				item.update(cost=row["cost"], base=row.get("base", 0), reach=row.get("range", [1, 1]),
					uses=row.get("uses", 1), pattern=row.get("pattern"))
			if kind in ("spells", "relics"):
				item["rarity"] = row.get("rarity", "common")
			if kind == "enemies":
				item.update(boss=key in ("colosse", "scarabee", "behemoth", "fourgon"),
					quirks=row.get("quirks", []), attack=row["attack"])
			rows.append(item)
	return dict(trials=trials, rows=rows)


def pack(data):
	paths = {item["art"][0] for item in data["rows"]} | {"sprites/hero", "sprites/brute"}
	pngs = {key: (GAME / f"art/{key}.png").read_bytes() for key in sorted(paths)}
	pngs["cover"] = (HERE / "arene.png").read_bytes()
	data["sizes"] = {k: struct.unpack(">II", v[16:24]) for k, v in pngs.items()}
	for row in data["rows"]:
		sheet, x, y, w, h = row["art"]
		width, height = data["sizes"][sheet]
		if x + w > width or y + h > height:
			raise ValueError("Invalid crop for " + row["name"])
	return {key: base64.b64encode(value).decode("ascii") for key, value in pngs.items()}


def build(target):
	data = catalogue()
	images = pack(data)
	page = read(HERE / "index.html")
	for key, value in {
		"STYLE": read(HERE / "style.css"),
		"DATA": json.dumps(data, ensure_ascii=False).replace("<", "\\u003c"),
		"IMAGES": json.dumps(images),
		"NOTES": read(HERE / "notes.js"),
		"READER": read(HERE / "reader.js"),
	}.items():
		page = page.replace(f"/*{key}*/", value)
	target.parent.mkdir(parents=True, exist_ok=True)
	with target.open("x", encoding="utf-8", newline="\n") as out:
		out.write(page)
	print(f"{len(data['rows'])} entries -> {target}")


if __name__ == "__main__":
	parser = argparse.ArgumentParser(description=__doc__)
	parser.add_argument("target", type=Path, help="New .html file")
	build(parser.parse_args().target)
