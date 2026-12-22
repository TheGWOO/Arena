"""Measure a set of stereo WAVs and optionally match copies with a single gain per file.

pip install numpy scipy soundfile pyloudnorm
python tools/sound/listen.py build/first/1-calm.wav build/next/1-calm.wav --match build/blind
"""
import argparse
import csv
from pathlib import Path
import sys

import numpy as np
import pyloudnorm as pyln
import soundfile as sf
from scipy import signal


def db(magnitude):
    return 20 * np.log10(max(1e-12, magnitude))


def gaps(x):
    """Count internal digital silence with an abrupt edge or a likely buffer-size boundary."""
    level = np.max(abs(x), axis=1)
    nonzero = np.flatnonzero(level > 0)
    jumps = np.flatnonzero(np.diff(nonzero) > 64)
    start, end = nonzero[jumps] + 1, nonzero[jumps + 1]
    hard = np.maximum(level[start - 1], level[end]) > 0.00015
    return int(np.count_nonzero(hard | ((end - start) % 256 == 0)))


def peak4(x):
    # Bound memory for long renders. Overlap the resampler's support at each boundary.
    chunk = 441000
    peak = 0.0
    for start in range(0, len(x), chunk):
        a = max(0, start - 32)
        up = signal.resample_poly(x[a:start + chunk + 32], 4, 1, axis=0)
        first = 4 * (start - a)
        peak = max(peak, np.max(abs(up[first:first + 4 * chunk])))
    return db(peak)


def measure(path):
    x, rate = sf.read(path, always_2d=True)
    if x.shape[1] != 2 or not np.isfinite(x).all() or not np.any(x):
        raise ValueError(f"{path} must be a non-silent, finite stereo mix")
    mono = x.mean(axis=1)
    rms = db(np.sqrt(np.mean(x ** 2)))
    f, power = signal.welch(mono, rate, nperseg=8192)
    bands = np.bincount(np.digitize(f, [180, 2000, 6000]), weights=power, minlength=4)
    left, right = x.T
    result = dict(name=str(path), seconds=len(x) / rate, LUFS=pyln.Meter(rate).integrated_loudness(x),
                  dBTP_4x=peak4(x), RMS=rms, crest=db(abs(x).max()) - rms,
                  max_step=abs(np.diff(x, axis=0)).max(), correlation=np.corrcoef(left, right)[0, 1],
                  mono_loss=rms - db(np.sqrt(np.mean(mono ** 2))), gaps=gaps(x))
    for key, share in zip(["below180", "180_2k", "2k_6k", "above6k"], bands / bands.sum()):
        result[key] = share * 100
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("files", nargs="+", type=Path)
    parser.add_argument("--match", type=Path, help="write A.wav, B.wav etc. in this directory")
    parser.add_argument("--target", type=float, default=-21)
    args = parser.parse_args()
    paths = [p for arg in args.files for p in (sorted(arg.glob("*.wav")) if arg.is_dir() else [arg])]
    if not paths:
        parser.error("No WAV files")
    rows = [measure(path) for path in paths]
    target = min(args.target, min(m["LUFS"] - m["dBTP_4x"] - 1.5 for m in rows))
    if args.match:
        args.match.mkdir(exist_ok=True, parents=True)
        for i, (path, row) in enumerate(zip(paths, rows)):
            x, rate = sf.read(path)
            row["matched"] = f"{chr(65+i)}.wav" if i < 26 else f"take-{i+1}.wav"
            row["gain"] = target - row["LUFS"]
            sf.write(args.match / row["matched"], x * 10 ** (row["gain"] / 20), rate, subtype="PCM_24")
    writer = csv.DictWriter(sys.stdout, fieldnames=rows[0].keys())
    writer.writeheader()
    for row in rows:
        writer.writerow({k: round(float(v), 4) if not isinstance(v, str) else v for k, v in row.items()})


if __name__ == "__main__":
    main()
