"""Compare unscaled screenshots of the seed 4440 review at 1280x720. Needs Pillow.

python tools/art/read_light.py build/estampe
python tools/art/read_light.py --centred build/taille
Use --centred for the Taille layout. The combat and shop windows stay put.
"""
import argparse
import colorsys
import csv
import sys
from pathlib import Path
from statistics import median

from PIL import Image

# Coordinates in the exported 1280x720 screenshots. Exclude the glow on panel edges.
REGIONS = {
    "ouverture": {
        "red margin": (1110, 394, 1278, 556),
        "free stone": (496, 174, 558, 239),
        "exposed step": (669, 336, 753, 403),
        "hero": (664, 594, 754, 671),
        "spells": (16, 271, 285, 365),
        "end turn": (96, 522, 280, 598),
    },
    "onde": {"wave": (665, 250, 754, 581)},
    "suite": {
        "hp fill": (580, 30, 950, 54),
        "hero corner": (668, 597, 691, 645),
    },
    "butin": {
        "left margin": (18, 152, 180, 492),
        "offers": (356, 141, 1236, 522),
        # Same inner window on both editions, below names and above the first line of text.
        "palm": (380, 206, 620, 360),
        "vortex": (676, 206, 916, 360),
        "wave print": (974, 206, 1214, 360),
        "pass": (1013, 626, 1253, 696),
    },
    "boutique": {"shop margin": (18, 205, 310, 490)},
    "forge": {"forge margin": (18, 205, 180, 490)},
}


def linear(value):
    v = value / 255
    return v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4


CHANNEL = [linear(v) for v in range(256)]


def measure(image, rect):
    left, top, right, bottom = rect
    pixels = image.load()
    values = []
    edges = links = amber = jade = warm = cool = 0
    for y in range(top, bottom):
        for x in range(left, right):
            r, g, b = pixels[x, y][:3]
            light = .2126 * CHANNEL[r] + .7152 * CHANNEL[g] + .0722 * CHANNEL[b]
            # Dark floor colours count too. Ignore near-neutral and outline pixels.
            if max(r, g, b) - min(r, g, b) > 24:
                warm += r > max(g, b)
                cool += r < min(g, b)
            # Count visibly coloured highlights in the two action families. Ignore near-black ink.
            if light > .1 and max(r, g, b) - min(r, g, b) > 48:
                hue = 360 * colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[0]
                amber += 15 <= hue <= 55
                jade += 140 <= hue <= 195
            # Count strong local changes one canvas unit away in both directions.
            if x >= left + 2:
                links += 1
                edges += abs(light - values[-2]) > .12
            if y >= top + 2:
                links += 1
                edges += abs(light - values[-2 * (right - left)]) > .12
            values.append(light)
    values.sort()
    n = len(values)
    return (median(values), values[int(.9 * n)], sum(v > .4 for v in values) / n, edges / links,
            amber / n, jade / n, warm / n, cool / n)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--centred", action="store_true", help="Measure the deal on the screen axis")
    parser.add_argument("folders", type=Path, nargs="+")
    args = parser.parse_args()
    out = csv.writer(sys.stdout, lineterminator="\n")
    out.writerow(["folder", "frame", "region", "median", "p90", "bright_fraction", "edge_fraction",
                  "amber_fraction", "jade_fraction", "red_dominant_fraction", "red_weak_fraction"])
    for folder in args.folders:
        for frame, regions in REGIONS.items():
            path = folder / f"{frame}.png"
            if not path.exists():
                continue
            with Image.open(path) as image:
                if image.size != (1280, 720) or image.mode not in ("RGB", "RGBA"):
                    raise ValueError(f"{path} requires a 1280x720 RGB or RGBA capture")
                for name, rect in regions.items():
                    if args.centred and frame == "butin" and name in ("offers", "palm", "vortex", "wave print"):
                        left, top, right, bottom = rect
                        rect = (left - 156, top, right - 156, bottom)
                    out.writerow([folder.name, frame, name, *(f"{v:.4f}" for v in measure(image, rect))])
