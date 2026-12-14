#!/usr/bin/env python3
"""Make the private, scrubbable Molter colour study from Metal frames."""
import argparse
from base64 import b64encode
from concurrent.futures import ThreadPoolExecutor
from io import BytesIO
import json
from pathlib import Path
import subprocess
import sys
import time

from PIL import Image, ImageDraw, ImageFont
import review_pages

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'ArtSource/Wasteland'
STUDY = ART / 'studies/molter_light.py'
FONT = ROOT / 'Assets/Game/UI/Theme/Fonts/Inter'
FRAMES = ROOT / 'Logs/molter044/frames'
NAMES = ('Original', 'Tideglass', 'Firefly', 'Opal silk')


def frame(v, i):
    return FRAMES / str(v) / f'fast-{i}.png'


def render(v):
    folder = FRAMES / str(v)
    folder.mkdir(parents=True, exist_ok=True)
    subprocess.run([sys.executable, '-B', ART / 'r2/preview.py', '--standalone', '--',
                    STUDY, folder, 'fast', str(v), str(time.time()), *map(str, range(1, 41)),
                    '--pv', json.dumps({'pairs': [{}]})], cwd=ROOT, check=True, timeout=80)


def check(v):
    # Three independent shots precede the sweep in the study.
    for a, b in ((1, 4), (2, 22), (3, 40)):
        if frame(v, a).read_bytes() != frame(v, b).read_bytes():
            raise ValueError(f'Angle did not repeat for {NAMES[v]} at view {a}')


def sheet(path):
    width, height, gap, caption = 704, 396, 6, 44
    sheet = Image.new('RGB', (width*2+gap, 3*(height+caption)), '#0b1421')
    draw = ImageDraw.Draw(sheet)
    label = ImageFont.truetype(str(FONT / 'FNT_Inter-SemiBold.ttf'), 21)
    angle = ImageFont.truetype(str(FONT / 'FNT_Inter-Regular.ttf'), 17)
    for v in (1, 2, 3):
        y = (v-1)*(height+caption)
        draw.text((16, y+8), f'0{v}   {NAMES[v]}', font=label, fill='#fff2d8')
        for x, index, title in ((0, 9, '26° left'), (width+gap, 35, '26° right')):
            draw.text((x+width-16, y+10), title, font=angle, anchor='ra', fill='#b5cfdf')
            with Image.open(frame(v, index)) as image:
                sheet.paste(image.resize((width, height), Image.Resampling.LANCZOS), (x, y+caption))
    sheet.save(path, quality=95, subsampling=0)


def encode(path):
    data = BytesIO()
    with Image.open(path) as image:
        if image.size != (1280, 720):
            raise ValueError(f'Unexpected resolution in {path}')
        image.save(data, 'WEBP', quality=90, method=3)
    return b64encode(data.getvalue()).decode('ascii')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--reuse', action='store_true', help='Repack frames already rendered in Logs')
    parser.add_argument('--out', type=Path, default=Path.home()/'Documents/Drywake/Molter WLD-044')
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    for v in range(4):
        if not args.reuse:
            render(v)
        check(v)
    sheet(args.out / 'Molter.jpg')
    page = STUDY.with_suffix('.html').read_text()
    with ThreadPoolExecutor(max_workers=5) as pool:
        views = [list(pool.map(encode, [frame(v, i) for i in range(4, 41)])) for v in range(4)]
    for style in ('Regular', 'SemiBold'):
        data = (FONT / f'FNT_Inter-{style}.ttf').read_bytes()
        page = page.replace('__'+style+'__', b64encode(data).decode('ascii'))
    page = page.replace('__LICENSE__', (FONT / 'OFL.txt').read_text())
    page = page.replace('__NAMES__', json.dumps(NAMES)).replace('__FRAMES__', json.dumps(views))
    target = args.out / 'The Molter.html'
    review_pages.write_atomic(target, page)
    review_pages.publish(target, name='molter-light')


if __name__ == '__main__':
    main()
