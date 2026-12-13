#!/usr/bin/env python3
"""Verify the native lake study, optionally matching a previous build's route."""
import argparse
from pathlib import Path
import re
import runpy

checks = runpy.run_path(str(Path(__file__).with_name('check-wardens.py')))
require = checks['require']


def passage(folder, end, reference):
    rows = (folder / 'forge.tsv').read_text().splitlines()
    if reference:
        require(rows == (reference / 'forge.tsv').read_text().splitlines(),
                'encounter or pickup timing changed')
    require(len(rows) == len(range(0, end, 10)), 'incomplete encounter trace')
    stage = 0
    loot = 0
    for frame, row in zip(range(0, end, 10), rows):
        n, x, y, z, gap, trapped, sealed, exiting, count = row.split('\t')
        require(int(n) == frame, 'wrong encounter frame')
        z, gap, count = float(z), float(gap), int(count)
        require(loot <= count <= min(loot + 1, 12), f'bad recovery at {frame}')
        loot = count
        if stage == 0 and 1275 < z < 1288 and gap == 0:
            stage = 1
        elif stage == 1 and .1 < gap < .8 and z < 1334:
            stage = 2
        elif stage == 2 and gap > .98 and z < 1334:
            stage = 3
        elif stage == 3 and z >= 1357 and trapped == 'True' and gap > 0:
            stage = 4
        elif stage == 4 and sealed == 'True' and gap == 0 and z >= 1357:
            stage = 5
        elif stage == 5 and sealed == 'True' and z >= 1430 and loot == 12:
            stage = 6
        elif stage == 6 and exiting == 'True' and gap > .97 and z < 1355:
            stage = 7
        elif stage == 7 and z < 1330 and trapped == 'False':
            stage = 8
    require(stage == 8, f'passage stopped at stage {stage}/8')
    print(f'PASS sleep, wake, entry, seal, {loot} finds, reopening and exit')


def verify(folder, teaser=False, film=False, reference=None, swallow=False):
    require(not (swallow and teaser), 'select only one route')
    end = 450 if teaser else 2775 if swallow else 1240
    if swallow:
        passage(folder, end, reference)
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
        if frame == 1230 and not swallow:
            require(row[4] == 'True' and float(row[5]) > 3, 'missing swim or encounter')
            x, y, z = map(float, row[2].split(','))
            require(abs(x-110) < 16 and -157 < y < -137 and 1297 < z < 1340,
                    'swimmer did not reach the lower vault')
    if film and not teaser:
        import wave
        with wave.open(str(folder / 'water.wav')) as stem:
            require((stem.getnchannels(), stem.getframerate(), stem.getnframes()) ==
                    (1, 48000, end * 1600), 'incorrect audio duration')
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
    parser.add_argument('--swallow', action='store_true')
    args = parser.parse_args()
    verify(args.folder, args.teaser, args.film, args.reference, args.swallow)
