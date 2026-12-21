"""The kinds' tokens: each kind of offer as a small figure of its plate's silhouette (docs/art/style.md, « Kinds »).

A token stands for a kind where its plate is not: a door's reward, a pack's sealed cards, a choice screen's header,
an unlock mark. 11x14, drawn at x1 or x2, never tinted. One letter per palette colour (tools/art/palette.py).

    spell    a card, its lit niche at the top
    upgrade  a card pointing up, two gold chevrons
    relic    a medal: a round head over the plate, a ring; gold when rare
    pact     a banner on its rod, its foot cut in a V, a drop of blood
"""

TOKENS = {
	"spell": [
		".GGGGGGGGG.",
		"GnnnnnnnnnG",
		"GnNNNNNNNnG",
		"GnNNNNNNNnG",
		"GnNNNNNNNnG",
		"GnNNNNNNNnG",
		"GnnnnnnnnnG",
		"GnnnnnnnnnG",
		"GndddddnnnG",
		"GnnnnnnnnnG",
		"GndddnnnnnG",
		"GnnnnnnnnnG",
		"GnnnnnnnnnG",
		".GGGGGGGGG.",
	],
	"upgrade": [
		".....Y.....",
		"....YnY....",
		"...YnnnY...",
		"..YnnnnnY..",
		".YnnnnnnnY.",
		"YnnnnnnnnnY",
		"YnnnnYnnnnY",
		"YnnnYnYnnnY",
		"YnnYnnnYnnY",
		"YnnnnYnnnnY",
		"YnnnYnYnnnY",
		"YnnYnnnYnnY",
		"YnnnnnnnnnY",
		".YYYYYYYYY.",
	],
	"relic": [
		"...lllll...",
		"..lhooohl..",
		".lhoLLLohl.",
		"llhoLLLohll",
		"lhhoLLLohhl",
		"lhhhooohhhl",
		"lhhhhhhhhhl",
		"lhhhhhhhhhl",
		"lhhhhhhhhhl",
		"lhhooooohhl",
		"lhhhhhhhhhl",
		"lhhhhhhhhhl",
		"lhhhhhhhhhl",
		".lllllllll.",
	],
	"rare": [
		"...YYYYY...",
		"..YhYYYhY..",
		".YhYyyyYhY.",
		"YYhYyyyYhYY",
		"YhhYyyyYhhY",
		"YhhhYYYhhhY",
		"YhhhhhhhhhY",
		"YhhhhhhhhhY",
		"YhhhhhhhhhY",
		"YhhYYYYYhhY",
		"YhhhhhhhhhY",
		"YhhhhhhhhhY",
		"YhhhhhhhhhY",
		".YYYYYYYYY.",
	],
	"pact": [
		"YoooooooooY",
		".rrrrrrrrr.",
		".rkkkkkkkr.",
		".rkkkRkkkr.",
		".rkkRRRkkr.",
		".rkkRRRkkr.",
		".rkkkRkkkr.",
		".rkkkkkkkr.",
		".rkkkkkkkr.",
		".rkkkkkkkr.",
		".rkkkkkkkr.",
		".rkkkrkkkr.",
		".rkkr.rkkr.",
		".rrr...rrr.",
	],
}

assert all(len(g) == 14 and all(len(r) == 11 for r in g) for g in TOKENS.values())
