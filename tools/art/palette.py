"""The art's palette: one fixed set of 32 colours for every figurine, emblem and cell (docs/design/art-direction.md).

It is Endesga 32 (Lospec), whole and unchanged: tasteful, coherent ramps that hue-shift. Each colour has one letter,
the same in every grid of tools/art. make_art.py refuses a pixel that is not one of these.
"""

PALETTE = {
    "k": "181425",  # ink: eyes, the darkest outlines
    "n": "262b44",  # night
    "N": "3a4466",  # navy
    "d": "5a6988",  # slate
    "g": "8b9bb4",  # steel shade
    "G": "c0cbdc",  # steel
    "W": "ffffff",  # white
    "b": "124e89",  # deep blue
    "B": "0099db",  # blue
    "C": "2ce8f5",  # cyan
    "z": "193c3e",  # deep teal
    "Z": "265c42",  # deep green
    "a": "3e8948",  # green
    "A": "63c74d",  # bright green
    "y": "fee761",  # pale gold
    "Y": "feae34",  # gold
    "F": "f77622",  # orange
    "E": "be4a2f",  # rust
    "T": "d77643",  # terracotta, fur
    "r": "a22633",  # dark red
    "R": "e43b44",  # red
    "M": "ff0044",  # crimson
    "Q": "f6757a",  # coral
    "P": "b55088",  # plum
    "V": "68386c",  # violet
    "h": "3e2731",  # dark brown
    "o": "733e39",  # wood shade
    "O": "b86f50",  # wood
    "l": "e4a672",  # tan
    "L": "ead4aa",  # linen, bone
    "s": "c28569",  # skin shade
    "S": "e8b796",  # skin
}

assert len(PALETTE) == 32 and len(set(PALETTE.values())) == 32

# The world's own ramp: the board and the interface (game/ui, game/scripts), not drawn by these scripts. Listed so a
# sheet can show the art on them; the vitrine keeps them.
WORLD = {
    "background": "141017",
    "panel": "201b25",
    "panel_hi": "29232f",
    "rim": "3b3343",
    "rim_hi": "5a4e64",
    "floor": "38333f",
    "floor_edge": "46404f",
}

# The coloured outline (owner, 2026-12-21: a modern outline follows the colours of what it surrounds, not a black ink).
# Each colour's outline: a darker colour of its own ramp. The grids draw every line with 'k'; outline() repaints each
# one with the outline of the colour it borders most. Only '*' stays ink: an eye.
OUTLINE = {
    "W": "g", "G": "d", "g": "N", "d": "N", "N": "n", "n": "k",
    "C": "B", "B": "b", "b": "n",
    "A": "a", "a": "Z", "Z": "z", "z": "k",
    "y": "Y", "Y": "E", "F": "E", "E": "o", "T": "E",
    "M": "r", "R": "r", "r": "h", "Q": "P", "P": "V", "V": "n",
    "L": "s", "l": "o", "S": "o", "s": "o", "O": "o", "o": "h", "h": "k",
}

assert set(OUTLINE) == set(PALETTE) - {"k"} and set(OUTLINE.values()) <= set(PALETTE)


def outline(rows):
    """The grid with its lines in colour: each 'k' takes the outline of the colour it borders most (its four sides
    first, then its corners), each '*' becomes ink."""
    h, w = len(rows), len(rows[0])

    def at(x, y):
        return rows[y][x] if 0 <= x < w and 0 <= y < h else "."

    out = [list(r) for r in rows]
    for y in range(h):
        for x in range(w):
            c = rows[y][x]
            if c == "*":
                out[y][x] = "k"
            if c != "k":
                continue
            for ring in (((1, 0), (-1, 0), (0, 1), (0, -1)), ((1, 1), (-1, 1), (1, -1), (-1, -1))):
                near = [at(x + dx, y + dy) for dx, dy in ring]
                near = [n for n in near if n not in ".k*"]
                if near:
                    out[y][x] = OUTLINE[max(near, key=near.count)]
                    break
    return ["".join(r) for r in out]
