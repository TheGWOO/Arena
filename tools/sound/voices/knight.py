"""Rebuild the six Knight upright notes from local VCSL WAVs (numpy, scipy, soundfile)."""
from argparse import ArgumentParser
from fractions import Fraction
from pathlib import Path

import numpy as np
from scipy import signal
import soundfile as sf

ROOTS = [
    ("A2", 220.25, 57), ("C#3", 277.34, 61), ("F3", 349.45, 65),
    ("A3", 440.30, 69), ("C#4", 555.83, 73), ("F4", 700.00, 77),
]


def note(path, pitch, midi):
    data, rate = sf.read(path, always_2d=True)
    x = data.mean(axis=1)
    onset = np.argmax(abs(x) > 0.065 * abs(x).max())
    start = max(0, onset - int(0.0025 * rate))
    band = signal.butter(2, [110, 5600], fs=rate, btype="bandpass", output="sos")
    x = signal.sosfiltfilt(band, x[start:start + 2 * rate])
    ratio = Fraction(22050 / rate * pitch / (440 * 2 ** ((midi - 69) / 12))).limit_denominator(4800)
    x = signal.resample_poly(x, ratio.numerator, ratio.denominator)[:39690]
    t = np.arange(len(x)) / 22050
    x = x * np.minimum(1, t / 0.002) * np.minimum(1, (1.8 - t) / 0.108)
    x = x / np.mean(x[:6800] ** 2) ** 0.5 * 0.165
    if len(x) != 39690 or not np.isfinite(x).all() or abs(x).max() >= 1:
        raise ValueError(f"Bad note or insufficient headroom in {path}")
    return np.round(x * 32767).astype("<i2").tobytes()


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--out", type=Path, default=Path(__file__).with_name("Knight.pcm"))
    args = parser.parse_args()
    args.out.write_bytes(b"".join(
        note(args.folder / f"Player_vl1_rr1_{name}.wav", hz, root) for name, hz, root in ROOTS
    ))
