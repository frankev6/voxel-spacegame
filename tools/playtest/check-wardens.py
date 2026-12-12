#!/usr/bin/env python3
"""Validate a completed -drywakeWardens capture offline using only Python 3."""
import argparse
import csv
import math
from pathlib import Path
import re
import struct
import sys
import zlib

RIDES = ('Ballast', 'Kite', 'Splinter')
LENGTH = 174
SAMPLES = (*range(0, LENGTH, 3), LENGTH - 1)
HEADER = 'frame tick ride age fired alive firstHP strikes position'.split()
ERROR = re.compile(r'\b(?:[\w.]*Exception|fatal error|assertion failed|shader error|'
                   r'compilation failed|error CS\d+|crash!!!)|^\s*(?:\[error\]|error[: ])', re.I)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def check_image(path):
    # Check chunk CRCs and the compressed scanlines, including truncated final writes.
    data = path.read_bytes()
    require(data[:8] == b'\x89PNG\r\n\x1a\n', 'invalid PNG signature')
    pos, compressed = 8, bytearray()
    while pos + 12 <= len(data):
        size, tag = struct.unpack_from('>I4s', data, pos)
        end = pos + 8 + size
        require(end + 4 <= len(data), 'truncated PNG chunk')
        require(zlib.crc32(data[pos+4:end]) == struct.unpack_from('>I', data, end)[0], 'bad PNG checksum')
        if pos == 8:
            require(tag == b'IHDR' and size == 13, 'missing PNG header')
            width, height, depth, color, method, filt, interlace = struct.unpack_from('>2I5B', data, pos+8)
            require((width, height) == (1280, 720), f'expected 1280x720, got {width}x{height}')
            require(depth == 8 and color in (2, 6) and not (method or filt or interlace), 'unexpected PNG format')
            stride = width * (3 if color == 2 else 4) + 1
        elif tag == b'IDAT':
            compressed.extend(data[pos+8:end])
        elif tag == b'IEND':
            require(not size and end + 4 == len(data), 'invalid PNG end')
            decoder = zlib.decompressobj()
            rows = decoder.decompress(compressed, height * stride + 1)
            require(decoder.eof and not decoder.unused_data and len(rows) == height * stride
                    and max(rows[::stride]) <= 4, 'invalid PNG scanlines')
            return
        pos = end + 4
    raise ValueError('missing PNG end')


def check_table(path):
    with path.open(encoding='utf-8', newline='') as source:
        reader = csv.reader(source, delimiter='\t', quoting=csv.QUOTE_NONE)
        require(next(reader, []) == HEADER, f'{path.name}: expected columns {HEADER}')
        rows = list(reader)
    expected = len(RIDES) * len(SAMPLES)
    require(len(rows) == expected, f'{path.name}: expected {expected} samples, got {len(rows)}')
    defeated = hits = emissions = 0
    for section, ride in enumerate(RIDES):
        last = None
        for offset, n in enumerate(SAMPLES):
            index = section * len(SAMPLES) + offset
            row = rows[index]
            frame = section * LENGTH + n
            tick = 2 * frame + 3 + section  # two ticks per image plus a setup tick per seat
            where = f'{path.name}:{index+2} {ride} frame {frame}'
            require(len(row) == len(HEADER), f'{where}: wrong column count')
            require(row[:3] == [str(frame), str(tick), ride], f'{where}: expected tick {tick}, got {row[:3]}')
            require(all(v.isascii() and v.isdigit() for v in row[3:8]), f'{where}: invalid counter')
            age, fired, alive, hp, strikes = map(int, row[3:8])
            try:
                xyz = [float(v) for v in row[8][1:-1].split(',')]
                valid = row[8].startswith('(') and row[8].endswith(')') and len(xyz) == 3 and all(map(math.isfinite, xyz))
            except ValueError:
                valid = False
            require(valid, f'{where}: invalid position')
            if n < 12:
                require(not any((age, fired, alive, hp, strikes)), f'{where}: expected fresh start')
            elif n == 12:
                require(alive == 3 and hp == 100, f'{where}: expected three intact arrivals')
            if last:
                require(fired >= last[0] and strikes >= last[1], f'{where}: counter decreased')
                require(alive <= last[2] and hp <= last[3], f'{where}: unexpected respawn or health gain')
            if n >= 12:
                require((hp > 0 and alive > 0) or (hp == 0 and alive < 3), f'{where}: inconsistent health')
                last = fired, strikes, alive, hp
        require(fired and hp == 0 and alive < 3, f'{ride}: missing emission or first defeat')
        defeated += 3 - alive
        hits += strikes
        emissions += fired
    require(hits > 0, 'wardens.tsv: no vehicle hits across the three rides')
    return f'PASS defeated {defeated} vehicle hits {hits} emissions {emissions}'


def check(folder):
    log = (folder / 'player.log').read_text(encoding='utf-8')
    require(log.strip(), 'player.log: empty')
    for number, line in enumerate(log.splitlines(), 1):
        require(not ERROR.search(line), f'player.log:{number}: {line[:160]}')
    expected = check_table(folder / 'wardens.tsv')
    result = ' '.join((folder / 'result.txt').read_text(encoding='utf-8').split())
    require(result == expected, f'result.txt: expected "{expected}", got "{result[:120]}"')
    names = {f'wardens{i:04d}.png' for i in range(len(RIDES) * LENGTH)}
    found = {p.name for p in folder.glob('wardens*.png')}
    if names != found:
        raise ValueError(f'PNG sequence: missing {sorted(names-found)[:3]}, unexpected {sorted(found-names)[:3]}')
    for name in sorted(names):
        try:
            check_image(folder / name)
        except (ValueError, zlib.error) as error:
            raise ValueError(f'{name}: {error}') from error
    return f'{expected} | {len(names)} PNGs, {len(RIDES)*len(SAMPLES)} samples | {", ".join(RIDES)}'


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    args = parser.parse_args()
    try:
        print(check(args.folder))
    except (OSError, ValueError) as problem:
        sys.exit(f'FAIL {args.folder}: {problem}')
