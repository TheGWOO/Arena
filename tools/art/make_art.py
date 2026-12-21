"""Builds the prototype's art assets from the pixel grids of the mock-up (docs/art/mockup.html).

    python tools/art/make_art.py        (needs: pip install fonttools)

Writes, under game/art/:
  fonts/arena-pixel.ttf   the 5x7 pixel font (capitals, French accents); one font pixel = 100 units, 1000 per em,
                          so sizes 10, 20, 30... draw it on whole pixels
  sprites/<kind>.png      the 12x16 figurines (padded to 16x16), looking right, and the rock
  icons/<kind>.png        the 16x16 generic icons (gem, drop, up...), white, tinted in the game
  emblems/spells/<id>.png the 18x18 emblems of the spells, in colour (tools/art/emblems.py)
  emblems/relics/<id>.png the 18x18 emblems of the relics, in colour (tools/art/emblems.py)

The grids below are the source of these files; edit them here and run the script again.
"""

import math
import struct
import zlib
from pathlib import Path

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
    path.parent.mkdir(parents=True, exist_ok=True)
    fb.save(str(path))


# ---- The figurines: one letter per pixel, looking right ----

COLOURS = {
    "k": "1b1424", "G": "e8eef5", "g": "9aa6b6", "d": "5c6678", "b": "3e6fb0", "B": "79aee8", "s": "f0c49a", "r": "9c2f3a",
    "R": "e0565b", "w": "7a4a2a", "W": "b07a45", "y": "ffd24a", "o": "ff8a2a", "n": "e9d9c0", "h": "4b2e1f",
}

FIGURINES = {
    "hero": ["..........G.", ".....kkk..G.", "....kGGGk.G.", "...kGgggGkG.", "...kgkkkgkG.", "...kGgggGkG.",
             "....kkkkk.y.", "...kbBBbk.k.", "..kbbBBbbks.", "..ksbbbbbk..", "..kkbbbbbk..", "...kbkkbk...",
             "...kdk.kdk..", "...kdk.kdk..", "..kkk...kkk.", "............"],
    "brute": ["..n......n..", ".kn......nk.", ".kn.kkkk.nk.", "..kkrrrrkk..", "..krRRRRrk..", "..krkyykrk..",
              "..krrrrrrk..", ".kkrnnnnrkk.", "krrrrrrrrrrk", "krRrrrrrrRrk", "ksrrrrrrrrsk", "kskrrrrrrksk",
              ".k.krrrrk.k.", "...krk.krk..", "..kkk...kkk.", "............"],
    "lancer": ["G...........", "gG..........", "Gg...kkk....", ".k..krrrk...", ".k..kssk....", ".k..kskk....",
               ".k.kkrrkk...", ".ksrrRRrrk..", ".k.krrrrk...", ".k.krrrrk...", ".k..krrk....", ".k..krrk....",
               ".k.krkkrk...", ".k.kd..dk...", ".k.kk..kk...", "............"],
    "shield": ["............", "....kkkk....", "...kgGGgk...", "...kgkkgk...", "...kggggk.kk", "....kkkk.kGk",
               "..kkrrrrkkGk", ".krrRRRrkgGk", ".ksrrrrrkgGk", ".k.krrrrkgGk", "...krrrk.kgk", "...krkrk..k.",
               "...kdkdk....", "...kdkdk....", "..kkk.kkk...", "............"],
    "keg": [".......y....", "......o.....", ".....k......", "...kkkkk....", "..kWWWWWk...", "..kdddddk...",
            ".kWWWWWWWk..", ".kwwwwwwwk..", ".kWWWWWWWk..", ".kdddddddk..", ".kwwwwwwwk..", ".kWWWWWWWk..",
            "..kdddddk...", "..kwwwwwk...", "...kkkkk....", "............"],
    "colosse": ["..y.y.y.....", "..yyyyy.....", "..kkkkkk....", ".kgGGGGgk...", ".kgkyykgk.kk", "..kkkkkk.kGk",
                ".kkddddkkkGk", "kddgggddkgGk", "ksddddddkgGk", "k.kddddkkgGk", "..kddddk.kgk", "..kdkkdk..k.",
                "..kdk.kdk...", "..kdk.kdk...", ".kkk...kkk..", "............"],
    "bomb": ["............", "........y...", ".......o....", "......k.....", "....kkkk....", "...kdddgk...",
             "..kddddgGk..", "..kddddggk..", ".kddddddgk..", ".kdddddddk..", ".kdddddddk..", "..kdddddk...",
             "..kkdddkk...", "....kkk.....", "............", "............"],
    "chien": ["............", "............", "............", "............", "............", ".........kk.",
              "........kWWk", "kk.....kWkWk", ".kWkkkkkWWWy", "..kWWWWWWWk.", "..kWwwwwWk..", "..kWWWWWWk..",
              "..kWk..kWk..", "..kWk..kWk..", "..kk....kk..", "............"],
    "arbaletrier": ["............", "............", "....kkk.....", "...kgggk....", "...kssk.....", "...kskk.....",
                    "..kkddkk.kk.", ".kgddddkkWWk", ".ksddddkWkk.", "..kddddk.k..", "...kddk.....", "...kddk.....",
                    "..kdkkdk....", "..kd..dk....", "..kk..kk....", "............"],
    "poudrier": ["............", "......y.....", ".....o......", "...kkkkk....", "..kWWWWWk...", "..kkrrrkk...",
                 ".krRRRRrk...", ".krkyykrk...", "krrrrrrrrk..", "kWWWWWWWrk..", "kwwwwwwwsk..", "kWWWWWWWrk..",
                 ".krrrrrrk...", "..krk.krk...", ".kkk...kkk..", "............"],
    "dummy": ["............", ".....kkk....", "....kWWWk...", "....kWWWk...", ".....kkk....", "kkkkkkWkkkkk",
              "kWWWWWWWWWWk", "kkkkknnnkkkk", "....knnnk...", "...knRyRnk..", "...knyRynk..", "...knRyRnk..",
              "....knnnk...", ".....kWk....", "...kkkWkkk..", "............"],
}


def write_png(path, width, height, pixels):
    """pixels: rows of (r, g, b, a) tuples."""
    raw = b"".join(b"\x00" + b"".join(struct.pack("BBBB", *p) for p in row) for row in pixels)

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(png)


ROCK = [  # one cell of the board, 19x19; drawn under the figurines
    "...................", "...................", "...................", ".....LLLLLLLL......", "...LLLLLLLLLLLLL...",
    "...LLLLLLLLLLLLL...", "...LLLLLLLLLLLLL...", "...MMMMMMMMMMMMM...", "...MMMMMMDMMMMMM...", "...MMMMMMDMMMMMM...",
    "...MMMMMMDMMMMMM...", "...MMMMMMDMMMMMM...", "...MMMMMMMMMMMMM...", "...DDDDDDDDDDDDD...", "...DDDDDDDDDDDDD...",
    "...KKKKKKKKKKKKK...", "...................", "...................", "...................",
]

ROCK_COLOURS = {"L": "918a96", "M": "6e6874", "D": "55505c", "K": "0e0a14"}

PAD = 2  # transparent columns on each side of a figurine, room for its wobble


def build_sprites(folder):
    rock = [[(0, 0, 0, 0) if ch == "." else tuple(int(ROCK_COLOURS[ch][i:i + 2], 16) for i in (0, 2, 4)) + (255,) for ch in row] for row in ROCK]
    write_png(folder / "rock.png", 19, 19, rock)
    for kind, rows in FIGURINES.items():
        pixels = []
        for row in rows:
            row = "." * PAD + row + "." * PAD
            line = []
            for ch in row:
                if ch == ".":
                    line.append((0, 0, 0, 0))
                else:
                    h = COLOURS[ch]
                    line.append((int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255))
            pixels.append(line)
        write_png(folder / f"{kind}.png", len(rows[0]) + 2 * PAD, len(rows), pixels)


# ---- The emblems, drawn in a unit square (-1..1) and sampled on 16x16 pixels ----

def poly(*pts):
    return ("poly", pts)


def box(x, y, w, h):
    return poly((x, y), (x + w, y), (x + w, y + h), (x, y + h))


def arc_line(points, width):
    return ("line", points, width)


def wind():
    shapes = []
    for y, length in ((-0.4, 0.9), (0.0, 1.2), (0.4, 0.7)):
        pts = [(-0.7, y)]
        cx, cy = -0.7 + length, y - 0.15
        for i in range(9):
            a = math.pi / 2 - i * math.pi / 8
            pts.append((cx + math.cos(a) * 0.15, cy + math.sin(a) * 0.15))
        shapes.append(arc_line(pts, 0.2))
    return shapes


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


EMBLEMS = {
    "sword": [poly((0, -1), (0.16, -0.72), (0.16, 0.36), (-0.16, 0.36), (-0.16, -0.72)), box(-0.56, 0.34, 1.12, 0.17),
              box(-0.09, 0.5, 0.18, 0.34), box(-0.15, 0.82, 0.3, 0.18)],
    "wall": wall(),
    "wind": wind(),
    "fang": [poly((-0.6, -0.6), (0.6, -0.6), (0.1, 0.8), (-0.1, 0.8))],
    "push": [poly((-0.8, -0.25), (0.2, -0.25), (0.2, -0.6), (0.85, 0), (0.2, 0.6), (0.2, 0.25), (-0.8, 0.25))],
    "lance": [box(-0.95, -0.08, 1.4, 0.16), poly((0.4, -0.32), (0.98, 0), (0.4, 0.32)), box(-0.95, -0.22, 0.12, 0.44)],
    "hook": [arc_line([(0.5, -0.9), (0.5, 0.3)], 0.2), arc_line([(0.5, 0.3), (0.35, 0.6), (0.0, 0.72), (-0.35, 0.6), (-0.5, 0.3), (-0.5, 0.05)], 0.2),
             poly((-0.5, -0.25), (-0.75, 0.1), (-0.25, 0.1))],
    "swap": [poly((-0.9, -0.3), (0.3, -0.3), (0.3, -0.6), (0.9, -0.15), (0.3, 0.3), (0.3, 0.0), (-0.9, 0.0)),
             poly((0.9, 0.3), (-0.3, 0.3), (-0.3, 0.0), (-0.9, 0.45), (-0.3, 0.9), (-0.3, 0.6), (0.9, 0.6))],
    "bomb": [("circle", (-0.1, 0.25), 0.62), arc_line([(0.25, -0.25), (0.45, -0.6), (0.75, -0.75)], 0.16), box(0.72, -0.98, 0.22, 0.22)],
    "whirl": [arc_line([(math.cos(a / 10) * (0.85 - a / 80), math.sin(a / 10) * (0.85 - a / 80)) for a in range(0, 56)], 0.2)],
    "drop": [poly((0, -0.95), (0.55, 0.1), (0.55, 0.4), (0.3, 0.75), (0, 0.85), (-0.3, 0.75), (-0.55, 0.4), (-0.55, 0.1))],
    "up": [poly((0, -0.95), (0.8, -0.1), (0.3, -0.1), (0.3, 0.9), (-0.3, 0.9), (-0.3, -0.1), (-0.8, -0.1))],
    "gem": [poly((-0.7, -0.3), (-0.35, -0.75), (0.35, -0.75), (0.7, -0.3), (0, 0.85))],
    "chevrons": [poly((o - 0.2, -0.6), (o + 0.1, -0.6), (o + 0.5, 0), (o + 0.1, 0.6), (o - 0.2, 0.6), (o + 0.2, 0)) for o in (-0.5, 0.15)],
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


def near_line(pts, width, x, y):
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        dx, dy = bx - ax, by - ay
        t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy or 1)))
        if math.hypot(ax + t * dx - x, ay + t * dy - y) <= width / 2:
            return True
    return False


def hit(shape, x, y):
    if shape[0] == "poly":
        return inside(shape[1], x, y)
    if shape[0] == "circle":
        (cx, cy), r = shape[1], shape[2]
        return math.hypot(x - cx, y - cy) <= r
    return near_line(shape[1], shape[2], x, y)


def build_icons(folder, size=16):
    for kind, shapes in EMBLEMS.items():
        pixels = []
        for py in range(size):
            row = []
            for px in range(size):
                x = (px + 0.5) / size * 2 - 1
                y = (py + 0.5) / size * 2 - 1
                on = any(hit(s, x, y) for s in shapes)
                row.append((255, 255, 255, 255) if on else (0, 0, 0, 0))
            pixels.append(row)
        write_png(folder / f"{kind}.png", size, size, pixels)


# ---- Relic emblems: one per relic (game/art/relics/<id>.png), same square and sampling as the spell emblems ----

def ring(cx, cy, r, width, a0=0.0, a1=2 * math.pi, steps=24):
    return arc_line([(cx + math.cos(a0 + (a1 - a0) * i / steps) * r, cy + math.sin(a0 + (a1 - a0) * i / steps) * r)
                     for i in range(steps + 1)], width)


def cut(shape):
    return ("cut", shape)


def dagger(angle, scale=1.0):
    """A short blade with a guard, along a direction (radians, 0 = up), centred."""
    c, s = math.cos(angle), math.sin(angle)

    def r(x, y):
        x, y = x * scale, y * scale
        return (x * c - y * s, x * s + y * c)
    return [poly(r(0, -0.9), r(0.15, -0.6), r(0.15, 0.25), r(-0.15, 0.25), r(-0.15, -0.6)),
            poly(r(-0.42, 0.25), r(0.42, 0.25), r(0.42, 0.4), r(-0.42, 0.4)),
            poly(r(-0.09, 0.4), r(0.09, 0.4), r(0.09, 0.8), r(-0.09, 0.8))]


RELIC_EMBLEMS = {
    # Choc
    "elan": [poly((-0.95, -0.2), (0.1, -0.2), (0.1, -0.55), (0.7, 0), (0.1, 0.55), (0.1, 0.2), (-0.95, 0.2)),
             poly((0.45, -0.55), (0.65, -0.55), (1.0, 0), (0.65, 0.55), (0.45, 0.55), (0.8, 0))],
    "mur_porteur": [box(0.45, -0.95, 0.4, 1.9), poly((-0.9, -0.15), (-0.1, -0.15), (-0.1, -0.45), (0.35, 0), (-0.1, 0.45), (-0.1, 0.15), (-0.9, 0.15)),
                    cut(poly((0.45, -0.25), (0.7, -0.05), (0.5, 0.1), (0.75, 0.35), (0.45, 0.2)))],
    "quilles": [("circle", (0, -0.62), 0.27), poly((-0.12, -0.38), (0.12, -0.38), (0.22, -0.2), (0.5, 0.4), (0.38, 0.95), (-0.38, 0.95), (-0.5, 0.4), (-0.22, -0.2)),
                cut(box(-0.6, -0.1, 1.2, 0.12))],
    "bousculade": [ring(0, 0.05, 0.62, 0.22, -math.pi * 0.95, math.pi * 0.45), poly((-0.95, -0.25), (-0.35, -0.25), (-0.65, 0.25))],
    # Ombre
    "dague": dagger(math.pi / 4),
    "voile": [("circle", (0, 0), 0.8), cut(("circle", (0.38, -0.2), 0.68))],
    "execution": [("circle", (0, -0.15), 0.72), box(-0.42, 0.35, 0.84, 0.5),
                  cut(("circle", (-0.28, -0.12), 0.18)), cut(("circle", (0.28, -0.12), 0.18)), cut(poly((0, 0.12), (0.12, 0.32), (-0.12, 0.32))),
                  cut(box(-0.18, 0.6, 0.12, 0.3)), cut(box(0.06, 0.6, 0.12, 0.3))],
    "assassin": dagger(math.pi / 4, 1.12) + dagger(-math.pi / 4, 1.12),
    # Rafale
    "curee": [poly((-0.8, -0.7), (-0.25, -0.7), (-0.5, 0.75)), poly((0.25, -0.7), (0.8, -0.7), (0.5, 0.75)), box(-0.9, -0.95, 1.8, 0.28)],
    "frenesie": [poly((0, -0.95), (0.35, -0.35), (0.55, -0.55), (0.7, 0.2), (0.45, 0.75), (0, 0.92), (-0.45, 0.75), (-0.7, 0.2), (-0.45, -0.3), (-0.2, -0.1)),
                 cut(poly((0, 0.05), (0.25, 0.45), (0, 0.75), (-0.25, 0.45)))],
    "crescendo": [box(-0.9, 0.35, 0.42, 0.55), box(-0.22, -0.15, 0.42, 1.05), box(0.46, -0.75, 0.42, 1.65)],
    "lame_lourde": [poly((-0.15, -0.95), (0.15, -0.95), (0.15, 0.95), (-0.15, 0.95)),
                    poly((0.15, -0.8), (0.75, -0.95), (0.95, -0.3), (0.75, 0.25), (0.15, 0.1))],
    # Artificier
    "meche_courte": [("circle", (-0.2, 0.3), 0.6), arc_line([(0.15, -0.15), (0.4, -0.45)], 0.18),
                     poly((0.62, -0.98), (0.72, -0.72), (0.98, -0.62), (0.72, -0.52), (0.62, -0.26), (0.52, -0.52), (0.26, -0.62), (0.52, -0.72))],
    "poudre_noire": [poly((-0.55, -0.85), (0.55, -0.85), (0.72, -0.4), (0.72, 0.4), (0.55, 0.85), (-0.55, 0.85), (-0.72, 0.4), (-0.72, -0.4)),
                     cut(box(-0.8, -0.5, 1.6, 0.12)), cut(box(-0.8, 0.38, 1.6, 0.12))],
    "detonateur": [box(-0.75, 0.1, 1.5, 0.85), box(-0.1, -0.6, 0.2, 0.7), box(-0.55, -0.85, 1.1, 0.25), cut(box(-0.5, 0.35, 1.0, 0.15))],
    # Géomancien
    "runes": [poly((0, -0.95), (0.85, 0), (0, 0.95), (-0.85, 0)), cut(poly((0, -0.6), (0.5, 0), (0, 0.6), (-0.5, 0))),
              box(-0.1, -0.55, 0.2, 1.1), box(-0.45, -0.1, 0.9, 0.2)],
    "sol_vivant": [box(-0.09, -0.3, 0.18, 1.2), box(-0.8, 0.78, 1.6, 0.17),
                   poly((0.05, -0.2), (0.3, -0.75), (0.9, -0.85), (0.65, -0.3)), poly((-0.05, 0.15), (-0.3, -0.35), (-0.85, -0.4), (-0.6, 0.15))],
    "eboulis": [poly((-0.95, 0.9), (-0.8, 0.25), (-0.35, 0.1), (-0.05, 0.5), (0, 0.9)),
                poly((0.05, 0.9), (0.15, 0.3), (0.55, 0.15), (0.95, 0.45), (0.95, 0.9)),
                poly((-0.45, -0.05), (-0.3, -0.65), (0.15, -0.8), (0.45, -0.35), (0.25, 0.05))],
    # Tireur
    "tir_tendu": [ring(-0.25, 0, 0.85, 0.2, -math.pi * 0.42, math.pi * 0.42), box(-0.2, -0.82, 0.08, 1.64),
                  box(-0.95, -0.07, 1.5, 0.14), poly((0.5, -0.3), (0.98, 0), (0.5, 0.3))],
    "longue_vue": [poly((-0.95, 0.55), (-0.6, 0.95), (0.2, 0.15), (-0.2, -0.25)), poly((-0.15, -0.3), (0.25, 0.1), (0.95, -0.6), (0.55, -1.0))],
    "oeil_de_faucon": [poly((-0.98, 0), (-0.5, -0.5), (0, -0.62), (0.5, -0.5), (0.98, 0), (0.5, 0.5), (0, 0.62), (-0.5, 0.5)),
                       cut(("circle", (0, 0), 0.42)), ("circle", (0, 0), 0.24)],
    # Sang
    "sang_chaud": [poly((0, 0.9), (-0.85, 0.0), (-0.85, -0.45), (-0.45, -0.8), (0, -0.45), (0.45, -0.8), (0.85, -0.45), (0.85, 0.0))],
    "vampire": [poly((-0.98, -0.5), (-0.2, -0.1), (0, -0.4), (0.2, -0.1), (0.98, -0.5), (0.75, 0.3), (0.4, 0.15), (0, 0.7), (-0.4, 0.15), (-0.75, 0.3))],
    "fievre": [box(-0.14, -0.95, 0.28, 1.2), ("circle", (0, 0.55), 0.38), cut(box(-0.05, -0.8, 0.1, 0.5)),
               box(0.25, -0.7, 0.35, 0.12), box(0.25, -0.4, 0.25, 0.12), box(0.25, -0.1, 0.35, 0.12)],
    "pas_leger": [poly((0.9, -0.95), (0.95, -0.4), (0.6, 0.15), (0.0, 0.55), (-0.85, 0.95), (-0.95, 0.85), (-0.45, 0.3), (0.2, -0.3)),
                  cut(arc_line([(-0.7, 0.75), (0.65, -0.7)], 0.08))],
}


def build_relics(folder, size=16):
    folder.mkdir(parents=True, exist_ok=True)
    for kind, shapes in RELIC_EMBLEMS.items():
        pixels = []
        for py in range(size):
            row = []
            for px in range(size):
                x = (px + 0.5) / size * 2 - 1
                y = (py + 0.5) / size * 2 - 1
                on = False
                for sh in shapes:  # in order: a cut clears what came before it, later shapes draw over it
                    if sh[0] == "cut":
                        on = on and not hit(sh[1], x, y)
                    elif hit(sh, x, y):
                        on = True
                row.append((255, 255, 255, 255) if on else (0, 0, 0, 0))
            pixels.append(row)
        write_png(folder / f"{kind}.png", size, size, pixels)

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
        pixels = []
        for row in rows:
            line = []
            for ch in row:
                c = colours.get(ch)
                line.append((int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), 255) if c else (0, 0, 0, 0))
            pixels.append(line)
        write_png(folder / f"{name}.png", len(rows[0]), len(rows), pixels)


def build_emblems(folder):
    import emblems
    import pixels

    for kind, table in (("spells", emblems.SPELLS), ("relics", emblems.RELICS)):
        for name, rows in table.items():
            pixels.write_png(folder / kind / f"{name}.png", emblems.render(rows))


if __name__ == "__main__":
    build_emblems(ROOT / "emblems")
    build_font(ROOT / "fonts" / "arena-pixel.ttf")
    build_sprites(ROOT / "sprites")
    build_icons(ROOT / "icons")
    build_relics(ROOT / "relics")
    build_ui(ROOT / "ui")
    print(f"art written to {ROOT}")
