"""Builds the game's art assets from their pixel grids.

    python tools/art/make_art.py        (needs: pip install fonttools)

Writes, under game/art/:
  fonts/arena-pixel.ttf   the 5x7 pixel font (capitals, French accents); one font pixel = 100 units, 1000 per em,
                          so sizes 10, 20, 30... draw it on whole pixels
  sprites/<kind>.png      the figurines' rest frames, 12x16 padded to 16x16 (bosses 16x22, the final boss 22x28),
                          looking right (tools/art/figurines.py), the rock and the crate
  sprites/anim/<kind>.png each figurine's three frames side by side: rest, breath, act
  icons/<kind>.png        the 16x16 generic icons (gem, drop, wall), white, tinted in the game
  emblems/spells/<id>.png the 18x18 emblems of the spells, flat colour pictograms (tools/art/emblems.py)
  emblems/relics/<id>.png the 18x18 emblems of the relics (tools/art/emblems.py)
  emblems/things/<id>.png the 18x18 emblems of the shop's things: pack_spell, pack_relic, reroll, rest
  kinds/<kind>.png        the kinds' 11x14 tokens: spell, upgrade, relic, rare, pact (tools/art/kinds.py)
  signs/<id>.png          the archetypes' 9x9 signs and the lock, white, tinted in the game (tools/art/signs.py)
  ui/<name>.png           the theme's small pieces (game/ui/theme.tres)

The grids here and in figurines.py and emblems.py are the source of these files; edit them and run the script again.
Every pixel of the figurines, cells and emblems is a colour of the palette (tools/art/palette.py).
"""

from pathlib import Path

import pixels
from palette import PALETTE, outline

ROOT = Path(__file__).resolve().parents[2] / "game" / "art"

# ---- The pixel font ----

G5 = {
    "0": ["01110", "10001", "10011", "10101", "11001", "10001", "01110"], "1": ["00100", "01100", "00100", "00100", "00100", "00100", "01110"],
    "2": ["01110", "10001", "00001", "00010", "00100", "01000", "11111"], "3": ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
    "4": ["00010", "00110", "01010", "10010", "11111", "00010", "00010"], "5": ["11111", "10000", "11110", "00001", "00001", "10001", "01110"],
    "6": ["00110", "01000", "10000", "11110", "10001", "10001", "01110"], "7": ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
    "8": ["01110", "10001", "10001", "01110", "10001", "10001", "01110"], "9": ["01110", "10001", "10001", "01111", "00001", "00010", "01100"],
    "A": ["01110", "10001", "10001", "11111", "10001", "10001", "10001"], "B": ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
    "C": ["01110", "10001", "10000", "10000", "10000", "10001", "01110"], "D": ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
    "E": ["11111", "10000", "10000", "11110", "10000", "10000", "11111"], "F": ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
    "G": ["01110", "10001", "10000", "10111", "10001", "10001", "01111"], "H": ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
    "I": ["111", "010", "010", "010", "010", "010", "111"], "J": ["00111", "00010", "00010", "00010", "00010", "10010", "01100"],
    "K": ["10001", "10010", "10100", "11000", "10100", "10010", "10001"], "L": ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
    "M": ["10001", "11011", "10101", "10101", "10001", "10001", "10001"], "N": ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
    "O": ["01110", "10001", "10001", "10001", "10001", "10001", "01110"], "P": ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
    "Q": ["01110", "10001", "10001", "10001", "10101", "10010", "01101"], "R": ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
    "S": ["01111", "10000", "10000", "01110", "00001", "00001", "11110"], "T": ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
    "U": ["10001", "10001", "10001", "10001", "10001", "10001", "01110"], "V": ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
    "W": ["10001", "10001", "10001", "10101", "10101", "10101", "01010"], "X": ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
    "Y": ["10001", "10001", "01010", "00100", "00100", "00100", "00100"], "Z": ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
    "+": ["00000", "00100", "00100", "11111", "00100", "00100", "00000"], "\u00d7": ["00000", "10001", "01010", "00100", "01010", "10001", "00000"],
    "?": ["01110", "10001", "00001", "00010", "00100", "00000", "00100"], "/": ["001", "001", "010", "010", "010", "100", "100"],
    "-": ["000", "000", "000", "111", "000", "000", "000"], "'": ["1", "1", "0", "0", "0", "0", "0"], ".": ["0", "0", "0", "0", "0", "0", "1"],
    ":": ["0", "0", "1", "0", "0", "1", "0"], "\u00b7": ["0", "0", "0", "1", "0", "0", "0"], "!": ["1", "1", "1", "1", "1", "0", "1"],
    "(": ["01", "10", "10", "10", "10", "10", "01"], ")": ["10", "01", "01", "01", "01", "01", "10"], ",": ["0", "0", "0", "0", "0", "1", "1"],
    "=": ["00000", "00000", "11111", "00000", "11111", "00000", "00000"],
    "%": ["11001", "11010", "00010", "00100", "01000", "01011", "10011"],
}

MARKS = {"acute": ["001", "010"], "grave": ["100", "010"], "circ": ["010", "101"], "ced": ["010", "100"], "uml": ["000", "101"]}

COMPOSED = {
    "\u00c9": ("E", "acute"), "\u00c8": ("E", "grave"), "\u00ca": ("E", "circ"), "\u00cb": ("E", "uml"), "\u00c0": ("A", "grave"),
    "\u00c2": ("A", "circ"), "\u00ce": ("I", "circ"), "\u00cf": ("I", "uml"), "\u00d4": ("O", "circ"), "\u00db": ("U", "circ"),
    "\u00d9": ("U", "grave"), "\u00c7": ("C", "ced"),
}

PX = 100
BUILT = 3880625586  # the font's fixed timestamp (seconds since 1904), so a rebuild writes the same bytes


def glyph_rects(rows, mark=None, below=False):
    """The glyph as rectangles in font units (y up, baseline at 0), merging each row's runs of pixels."""
    rects = []

    def runs(grid, top_row, x_off=0):
        for r, row in enumerate(grid):
            c = 0
            while c < len(row):
                if row[c] != "1":
                    c += 1
                    continue
                start = c
                while c < len(row) and row[c] == "1":
                    c += 1
                top = (7 - (top_row + r)) * PX
                rects.append(((start + x_off) * PX, top - PX, (c + x_off) * PX, top))

    runs(rows, 0)
    if mark:
        off = (len(rows[0]) - 3) // 2
        runs(mark, 7 if below else -2.5, off)
    return rects


def build_font(path):
    from fontTools.fontBuilder import FontBuilder
    from fontTools.pens.ttGlyphPen import TTGlyphPen

    glyphs = {".notdef": ([], 400), "space": ([], 400)}
    cmap = {32: "space", 0xA0: "space"}
    names = {}
    for ch, rows in G5.items():
        name = f"g{ord(ch):04X}"
        glyphs[name] = (glyph_rects(rows), (len(rows[0]) + 1) * PX)
        names[ch] = name
    for ch, (base, mark) in COMPOSED.items():
        name = f"g{ord(ch):04X}"
        rows = G5[base]
        glyphs[name] = (glyph_rects(rows, MARKS[mark], mark == "ced"), (len(rows[0]) + 1) * PX)
        names[ch] = name
    for ch, name in names.items():
        cmap[ord(ch)] = name
        low = ch.lower()
        if low != ch and len(low) == 1:
            cmap[ord(low)] = name

    order = list(glyphs)
    fb = FontBuilder(1000, isTTF=True)
    fb.setupGlyphOrder(order)
    fb.setupCharacterMap(cmap)
    outlines = {}
    for name, (rects, _) in glyphs.items():
        pen = TTGlyphPen(None)
        for x0, y0, x1, y1 in rects:
            pen.moveTo((x0, y0))
            pen.lineTo((x0, y1))
            pen.lineTo((x1, y1))
            pen.lineTo((x1, y0))
            pen.closePath()
        outlines[name] = pen.glyph()
    fb.setupGlyf(outlines)
    fb.setupHorizontalMetrics({n: (adv, 0) for n, (_, adv) in glyphs.items()})
    fb.setupHorizontalHeader(ascent=1000, descent=-300)
    fb.setupNameTable({"familyName": "Arena Pixel", "styleName": "Regular"})
    fb.setupOS2(sTypoAscender=1000, sTypoDescender=-300, sTypoLineGap=0, usWinAscent=1000, usWinDescent=300, sCapHeight=700, sxHeight=700)
    fb.setupPost()
    fb.font["head"].created = fb.font["head"].modified = BUILT
    fb.font.recalcTimestamp = False
    path.parent.mkdir(parents=True, exist_ok=True)
    fb.save(str(path))


# ---- The figurines (tools/art/figurines.py), the rock and the crate ----

ROCK = [  # one cell of the board, 19x19, drawn under the figurines: a block of stone, its top lit, a crack
    "...................", "...................", "...................", "....kkkkkkkkkkk....", "...kgggggggggggk...",
    "...kgggggggggggk...", "...kgggggggggggk...", "...kddddNddddddk...", "...kdddddNdddddk...", "...kdddddNdddddk...",
    "...kddddddNddddk...", "...kddddddNddddk...", "...kdddddddNdddk...", "...kdddddddddddk...", "...kdddddddddddk...",
    "...kkkkkkkkkkkkk...", "...................", "...................", "...................",
]

CRATE = [  # a crate (docs/design/board.md): a cell like the rock, planks of wood held by iron corners
    "...................", "...................", "...................", "....kkkkkkkkkkk....", "...kOOOOOOOOOOOk...",
    "...kOOOOOOOOOOOk...", "...kOOOOOOOOOOOk...", "...kgooooooooogk...", "...koooooooooook...", "...khhhhhhhhhhhk...",
    "...koooooooooook...", "...koooooooooook...", "...khhhhhhhhhhhk...", "...koooooooooook...", "...kgooooooooogk...",
    "...kkkkkkkkkkkkk...", "...................", "...................", "...................",
]


def cell(rows):
    return [[pixels.CLEAR if ch == "." else pixels.hex_rgba(PALETTE[ch]) for ch in row] for row in outline(rows)]


def build_sprites(folder):
    """Each figurine's rest frame (sprites/<kind>.png) and its three frames side by side (sprites/anim/<kind>.png:
    rest, breath, act), the rock and the crate."""
    import figurines

    pixels.write_png(folder / "rock.png", cell(ROCK))
    pixels.write_png(folder / "crate.png", cell(CRATE))
    for kind, rows in figurines.FIGURINES.items():
        pixels.write_png(folder / f"{kind}.png", figurines.render(rows))
        pixels.write_png(folder / "anim" / f"{kind}.png", figurines.strip(kind))


# ---- The icons, drawn in a unit square (-1..1) and sampled on 16x16 pixels ----

def poly(*pts):
    return ("poly", pts)


def box(x, y, w, h):
    return poly((x, y), (x + w, y), (x + w, y + h), (x, y + h))


def wall():
    shapes = []
    for r in range(3):
        for c in range(3):
            off = -0.32 if r % 2 == 1 else 0
            x = -0.8 + off + c * 0.62
            if x > 0.5:
                continue
            x0 = max(-0.8, x)
            shapes.append(box(x0, -0.6 + r * 0.42, min(0.55, 0.8 - x0), 0.34))
    return shapes


ICONS = {
    "wall": wall(),
    "drop": [poly((0, -0.95), (0.55, 0.1), (0.55, 0.4), (0.3, 0.75), (0, 0.85), (-0.3, 0.75), (-0.55, 0.4), (-0.55, 0.1))],
    "gem": [poly((-0.7, -0.3), (-0.35, -0.75), (0.35, -0.75), (0.7, -0.3), (0, 0.85))],
}


def inside(pts, x, y):
    hit = False
    j = len(pts) - 1
    for i in range(len(pts)):
        xi, yi = pts[i]
        xj, yj = pts[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi) + xi:
            hit = not hit
        j = i
    return hit


def build_icons(folder, size=16):
    for kind, polys in ICONS.items():
        img = []
        for py in range(size):
            row = []
            for px in range(size):
                x = (px + 0.5) / size * 2 - 1
                y = (py + 0.5) / size * 2 - 1
                on = any(inside(p[1], x, y) for p in polys)
                row.append((255, 255, 255, 255) if on else pixels.CLEAR)
            img.append(row)
        pixels.write_png(folder / f"{kind}.png", img)


# The theme's small pieces (game/ui/theme.tres): a slider's grabber, a check box's two states. 1 = rim, 2 = fill,
# 3 = lit top. Drawn at the canvas's scale, the theme's.
UI = {
    "grabber": (["01111110", "13333331", "12222221", "12222221", "12222221", "12222221", "12222221", "01111110"],
                {"1": "7a5410", "2": "ffb81c", "3": "ffe9a8"}),
    "grabber_hi": (["01111110", "13333331", "12222221", "12222221", "12222221", "12222221", "12222221", "01111110"],
                   {"1": "c9a45c", "2": "ffd35c", "3": "fff4d6"}),
    "check_on": (["111111111", "100000001", "102222201", "102333201", "102222201", "102222201", "102222201",
                  "100000001", "111111111"], {"1": "ffb81c", "2": "ffb81c", "3": "ffe9a8"}),
    "check_off": (["111111111", "100000001", "100000001", "100000001", "100000001", "100000001", "100000001",
                   "100000001", "111111111"], {"1": "5a4e64"}),
}


def build_ui(folder):
    for name, (rows, colours) in UI.items():
        img = [[pixels.hex_rgba(colours[ch]) if ch in colours else pixels.CLEAR for ch in row] for row in rows]
        pixels.write_png(folder / f"{name}.png", img)


def build_emblems(folder):
    import emblems

    for kind, table in (("spells", emblems.SPELLS), ("relics", emblems.RELICS), ("things", emblems.THINGS)):
        for name, rows in table.items():
            pixels.write_png(folder / kind / f"{name}.png", emblems.render(rows))


def build_kinds(folder):
    import kinds

    for name, rows in kinds.TOKENS.items():
        img = [[pixels.hex_rgba(PALETTE[ch]) if ch != "." else pixels.CLEAR for ch in row] for row in rows]
        pixels.write_png(folder / f"{name}.png", img)


def build_signs(folder):
    import signs

    for name, rows in signs.SIGNS.items():
        img = [[(255, 255, 255, 255) if ch == "#" else pixels.CLEAR for ch in row] for row in rows]
        pixels.write_png(folder / f"{name}.png", img)


if __name__ == "__main__":
    build_emblems(ROOT / "emblems")
    build_kinds(ROOT / "kinds")
    build_signs(ROOT / "signs")
    build_font(ROOT / "fonts" / "arena-pixel.ttf")
    build_sprites(ROOT / "sprites")
    build_icons(ROOT / "icons")
    build_ui(ROOT / "ui")
    print(f"art written to {ROOT}")
