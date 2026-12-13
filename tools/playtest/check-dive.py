#!/usr/bin/env python3
"""Verify the native lake study, optionally matching a previous build's route."""
import argparse
from pathlib import Path
import re
import runpy

checks = runpy.run_path(str(Path(__file__).with_name('check-wardens.py')))
require = checks['require']


def verify(folder, teaser=False, film=False, reference=None):
    end = 450 if teaser else 1240
    for line in (folder / 'player.log').read_text(errors='replace').splitlines():
        require(not checks['ERROR'].search(line), line[:160])
    trace = (folder / 'state.txt').read_text().splitlines()
    require(len(trace) == len(range(0, end, 15)), 'incomplete or repeated trace')
    if reference:
        baseline = (reference / 'state.txt').read_text().splitlines()
        require(trace == baseline[:len(trace)], 'route diverged from comparison capture')
    for frame, line in zip(range(0, end, 15), trace):
        row = re.fullmatch(r'(\d+) \(([^)]+)\) \(([^)]+)\) \S+ (True|False) (\S+)', line)
        require(row and int(row[1]) == frame, f'bad trace at {frame}')
        _, depth, north = map(float, row[3].split(','))
        if frame == 435:
            require(depth < -72 and north > 1070 and row[4] == 'False', 'missed submerged approach')
        if frame == 1230:
            require(row[4] == 'True' and float(row[5]) > 3, 'missing swim or encounter')
            x, y, z = map(float, row[2].split(','))
            require(abs(x-110) < 16 and -157 < y < -137 and 1297 < z < 1340,
                    'swimmer did not reach the lower vault')
    frames = set(range(end)) if film else set(range(0, end, 25)) | {22}
    files = {f'lake{frame:04}.png' for frame in frames}
    require({p.name for p in folder.glob('lake*.png')} == files, 'missing or stale frames')
    for name in sorted(files):
        checks['check_image'](folder / name)
    print(f'PASS {len(trace)} states, {len(files)} verified PNGs' +
          (' and matching trajectory' if reference else ''))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('--teaser', action='store_true')
    parser.add_argument('--film', action='store_true')
    parser.add_argument('--reference', type=Path)
    args = parser.parse_args()
    verify(args.folder, args.teaser, args.film, args.reference)
