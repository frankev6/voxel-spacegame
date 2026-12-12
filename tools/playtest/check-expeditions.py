#!/usr/bin/env python3
"""Check a completed Drywake inland sea player run, including uncorrupted raw frames."""
import argparse
import csv
from pathlib import Path
import runpy

# Reuse the existing native capture checks for format, compression and log errors.
checks = runpy.run_path(str(Path(__file__).with_name('check-wardens.py')))
require, check_image = checks['require'], checks['check_image']
lengths = [84] * 12
lengths[5], lengths[9], lengths[11] = 150, 136, 290


def vector(row, name):
    return tuple(map(float, row[name].strip('()').split(',')))


def verify(folder, film):
    require((folder / 'result.txt').read_text().strip() == 'PASS', 'player failed')
    for line in (folder / 'player.log').read_text(errors='replace').splitlines():
        require(not checks['ERROR'].search(line), line[:160])
    with (folder / 'journeys.tsv').open(newline='') as stream:
        rows = list(csv.DictReader(stream, delimiter='\t'))
    require(all(row['passed'] == 'True' for row in rows), 'player assertion')
    frames = set()
    last_tick = 0
    count = 0
    for shot, length in enumerate(lengths):
        section = [row for row in rows if int(row['shot']) == shot]
        samples = set(range(0, length, 10)) | {length - 1}
        if shot in (5, 7, 9):
            samples.add(length // 3)
        count += len(samples)
        require([int(row['frame']) for row in section] == sorted(samples), f'samples at {shot}')
        for row in section:
            tick = int(row['tick'])
            require(tick > last_tick, f'tick order at {shot}')
            if int(row['frame']):
                require(tick - first == int(row['frame']) * (8 if shot == 0 else 5 if shot == 2 else 2), f'cadence at {shot}')
            else:
                first = tick
            last_tick = tick
        if shot == 0:
            require(all(row['carried'] == 'True' for row in section), 'lost deck')
            require(vector(section[-1], 'feet')[0] - vector(section[0], 'feet')[0] > 50, 'deck travel')
        if shot == 2:
            require(vector(section[0], 'ferry')[0] < -500 and vector(section[-1], 'ferry')[0] == -493,
                    'mural did not meet the berth')
        if shot == 5:
            require(vector(section[-1], 'feet')[0] < -591, 'failed to pass through harbour seam')
        if shot == 8:
            require(vector(section[-1], 'feet')[2] > 324, 'failed to enter ribs')
        if shot == 9:
            require(section[0]['open'] == 'False' and section[-1]['open'] == 'True', 'intake')
        if shot == 11:
            require(all(int(row['answer']) == 2 * int(row['frame']) + 2 for row in section), 'herd timing')
        wanted = {18, length - 6, length // 2}
        if shot == 11:
            wanted.update(range(0, length, 24))
        for n in (range(length) if film else wanted):
            frames.add(f'route{shot:02}-{n:03}.png')
    require(len(rows) == count, 'unexpected sample count')
    require({p.name for p in folder.glob('route*.png')} == frames, 'unexpected or missing frames')
    for name in sorted(frames):
        check_image(folder / name)
    print(f'PASS   {len(lengths)} shots   {len(rows)} state samples   {len(frames)} frames')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('--film', action='store_true')
    args = parser.parse_args()
    verify(args.folder, args.film)
