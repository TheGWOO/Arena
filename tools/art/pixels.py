"""Small raster helpers for the art scripts: images are lists of rows of (r, g, b, a) tuples. No dependencies."""

import struct
import zlib
from pathlib import Path

CLEAR = (0, 0, 0, 0)


def hex_rgba(h, a=255):
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def blank(w, h, colour=CLEAR):
    return [[colour] * w for _ in range(h)]


def size(img):
    return len(img[0]), len(img)


def write_png(path, img):
    w, h = size(img)
    raw = b"".join(b"\x00" + b"".join(struct.pack("BBBB", *p) for p in row) for row in img)

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Path(path).write_bytes(png)


def read_png(path):
    """Reads an 8-bit RGBA or RGB PNG (what these scripts and Godot's screenshots write)."""
    data = Path(path).read_bytes()
    pos, idat, w, h, ctype = 8, b"", 0, 0, 6
    while pos < len(data):
        n = struct.unpack(">I", data[pos:pos + 4])[0]
        tag = data[pos + 4:pos + 8]
        body = data[pos + 8:pos + 8 + n]
        if tag == b"IHDR":
            w, h, depth, ctype = struct.unpack(">IIBB", body[:10])
        elif tag == b"IDAT":
            idat += body
        pos += 12 + n
    bpp = 4 if ctype == 6 else 3
    raw = zlib.decompress(idat)
    stride = w * bpp
    rows, prev, i = [], bytearray(stride), 0
    for _ in range(h):
        f = raw[i]
        line = bytearray(raw[i + 1:i + 1 + stride])
        i += 1 + stride
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0
            b = prev[x]
            c = prev[x - bpp] if x >= bpp else 0
            if f == 1:
                line[x] = (line[x] + a) & 255
            elif f == 2:
                line[x] = (line[x] + b) & 255
            elif f == 3:
                line[x] = (line[x] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        prev = line
        rows.append([tuple(line[x:x + bpp]) + ((255,) if bpp == 3 else ()) for x in range(0, stride, bpp)])
    return rows


def scale(img, k):
    return [[p for p in row for _ in range(k)] for row in img for _ in range(k)]


def blend(dst, src):
    a = src[3] / 255
    if a <= 0:
        return dst
    return (round(src[0] * a + dst[0] * (1 - a)), round(src[1] * a + dst[1] * (1 - a)), round(src[2] * a + dst[2] * (1 - a)),
            max(dst[3], src[3]))


def blit(dst, src, x, y, tint=None):
    """Draws src over dst at (x, y); tint multiplies src's colour (r, g, b, a in 0..1)."""
    dw, dh = size(dst)
    for j, row in enumerate(src):
        for i, p in enumerate(row):
            if p[3] == 0:
                continue
            X, Y = x + i, y + j
            if 0 <= X < dw and 0 <= Y < dh:
                if tint:
                    p = (round(p[0] * tint[0]), round(p[1] * tint[1]), round(p[2] * tint[2]), round(p[3] * tint[3]))
                dst[Y][X] = blend(dst[Y][X], p)


def fill(dst, x, y, w, h, colour):
    for j in range(max(0, y), min(len(dst), y + h)):
        for i in range(max(0, x), min(len(dst[0]), x + w)):
            dst[j][i] = blend(dst[j][i], colour)


def grey(img):
    """Luma (Rec. 601), to check that a sprite reads without its colours."""
    out = []
    for row in img:
        line = []
        for r, g, b, a in row:
            v = round(0.299 * r + 0.587 * g + 0.114 * b)
            line.append((v, v, v, a))
        out.append(line)
    return out


def silhouette(img, colour=(20, 16, 23, 255)):
    return [[colour if p[3] else CLEAR for p in row] for row in img]
