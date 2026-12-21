"""Contact sheets for the art: every emblem or figurine at the game's size, in colour, in grey and as a silhouette.

    python tools/art/sheets.py OUT_DIR       writes emblems-spells.png, emblems-relics.png, figurines.png

Sheets are drawn on the canvas's colours at the scale of a 1080p window (one art pixel = 6 screen pixels), so they
read as in the game. Not part of the game: a tool to judge a batch.
"""

import sys
from pathlib import Path

import pixels as px
from make_art import G5

BG = px.hex_rgba("141017")
PANEL = px.hex_rgba("29232f")
BOX = px.hex_rgba("1d1922")
RIM = px.hex_rgba("5a4e64")
TEXT = px.hex_rgba("f4ecdf")
DIM = px.hex_rgba("a197a8")
FLOOR = px.hex_rgba("38333f")


def text(img, s, x, y, colour=DIM, k=1):
    for ch in s.upper():
        rows = G5.get(ch)
        if rows is None:
            x += 4 * k
            continue
        for j, row in enumerate(rows):
            for i, bit in enumerate(row):
                if bit == "1":
                    px.fill(img, x + i * k, y + j * k, k, k, colour)
        x += (len(rows[0]) + 1) * k


def plate(img, x, y, emblem, k):
    """A medallion box as the plates draw it today: a rim, a dark box, the emblem centred."""
    w, h = px.size(emblem)
    pad = 2 * k
    px.fill(img, x, y, w * k + 2 * pad, h * k + 2 * pad, RIM)
    px.fill(img, x + k // 2 or 1, y + (k // 2 or 1), w * k + 2 * pad - 2 * (k // 2 or 1), h * k + 2 * pad - 2 * (k // 2 or 1), BOX)
    px.blit(img, px.scale(emblem, k), x + pad, y + pad)


def emblem_sheet(items, k=6, cols=6, label=True):
    """items: (name, emblem image). Colour on a plate box, then grey, then the silhouette, per item."""
    cell_w = 18 * k * 3 + 4 * k * 3 + 12
    cell_h = 18 * k + 4 * k + (12 if label else 0) + 10
    rows = (len(items) + cols - 1) // cols
    img = px.blank(cols * cell_w + 20, rows * cell_h + 20, BG)
    for n, (name, em) in enumerate(items):
        cx = 10 + (n % cols) * cell_w
        cy = 10 + (n // cols) * cell_h
        plate(img, cx, cy, em, k)
        plate(img, cx + 22 * k + 4, cy, px.grey(em), k)
        plate(img, cx + 44 * k + 8, cy, px.silhouette(em, TEXT), k)
        if label:
            text(img, name.replace("_", " "), cx, cy + 22 * k + 3, DIM, 1)
    return img


def strip(items, k, bg=PANEL, gap=4):
    """Items side by side at scale k, on a band of the panel colour."""
    w = sum(px.size(i)[0] * k + gap for i in items) + gap
    h = max(px.size(i)[1] for i in items) * k + 2 * gap
    img = px.blank(w, h, bg)
    x = gap
    for i in items:
        px.blit(img, px.scale(i, k), x, gap)
        x += px.size(i)[0] * k + gap
    return img


def stack(images, gap=8, bg=BG):
    w = max(px.size(i)[0] for i in images)
    h = sum(px.size(i)[1] + gap for i in images) + gap
    img = px.blank(w + 2 * gap, h, bg)
    y = gap
    for i in images:
        px.blit(img, i, gap, y)
        y += px.size(i)[1] + gap
    return img


def figurine_sheet(items, k=6):
    """items: (name, sprite image). Each on a floor cell (19 px) with its base, in colour, grey and silhouette; the
    feet on the cell's lower part, as on the board, and room above for the boss."""
    cell, head, gap = 19, 6, 2
    w = len(items) * (cell * k + gap * k) + gap * k
    bands = []
    for mode in ("colour", "grey", "silhouette"):
        img = px.blank(w, (cell + head) * k + 14, BG)
        for n, (name, sp) in enumerate(items):
            x = gap * k + n * (cell * k + gap * k)
            px.fill(img, x, head * k, cell * k, cell * k, FLOOR)
            sw, sh = px.size(sp)
            ex, ey = x + (cell * k) // 2, (head + cell - 3) * k
            for j in range(-3, 4):
                half = int((1 - (j / 3.5) ** 2) ** 0.5 * 10)
                px.fill(img, ex - half * k, ey + j * k // 2, 2 * half * k, k // 2 + 1, px.hex_rgba("2a2430"))
            s = sp if mode == "colour" else px.grey(sp) if mode == "grey" else px.silhouette(sp, TEXT)
            px.blit(img, px.scale(s, k), x + (cell * k - sw * k) // 2, (head + cell - 1) * k - sh * k)
            if mode == "colour":
                text(img, name, x, (head + cell) * k + 4)
        bands.append(img)
    return stack(bands, gap=6)


if __name__ == "__main__":
    import emblems
    import figurines

    out = Path(sys.argv[1] if len(sys.argv) > 1 else ".")
    spells = [(n, emblems.render(g)) for n, g in emblems.SPELLS.items()]
    px.write_png(out / "emblems-spells.png", emblem_sheet(spells, k=4))
    relics = [(n, emblems.render(g)) for n, g in emblems.RELICS.items()]
    px.write_png(out / "emblems-relics.png", emblem_sheet(relics, k=4))
    figs = [(n, figurines.render(g)) for n, g in figurines.FIGURINES.items()]
    px.write_png(out / "figurines.png", figurine_sheet(figs, k=4))
    print(f"sheets written to {out}")
