"""Ambre figures: each master PNG holds three 32 px square poses facing right."""

from pathlib import Path

import pixels

SPRITES = Path(__file__).resolve().parents[2] / "game/art/sprites"
POSE_SIZE = 32


def strips():
    for path in sorted((SPRITES / "anim").glob("*.png")):
        strip = pixels.read_png(path)
        if pixels.size(strip) != (POSE_SIZE * 3, POSE_SIZE):
            raise ValueError(f"{path}: expected three 32x32 poses")
        yield path.stem, strip


def rest(strip):
    return [row[:POSE_SIZE] for row in strip]
