"""Render the counter, approach and 25 walk positions in the mechanics review.
Run from the project root with the normal preview guard. Needs Metal, NumPy and Pillow.
"""
import argparse
import base64
import json
import re
import shutil
from pathlib import Path
import subprocess
import sys
import tempfile
import time

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'ArtSource/Wasteland'
GUIDE = ROOT / 'docs/design/wasteland/field-guide'
SHOPS = {name: ('merchant', i) for i, name in enumerate(
    ('0-underbite', '1-snip', '2-tassel', '3-double-take'))}
SHOPS.update({k: (k, 0) for k in ('inverted', 'tenant', 'many', 'appraiser', 'molter')})
COUNT = 25
SIZE = 40


def renders(folder, recipe, variant, walk):
    # One Metal process for the entire walk. The wide view only needs the middle pose.
    options = {'pairs': [{'walk': (i-12)/12} for i in range(COUNT)] if walk else [{'walk': 0.0}]}
    command = [sys.executable, str(ART/'r2/preview.py'), '--standalone', '--',
               str(ART/'studies'/f'{recipe}.py'), str(folder), 'fast', str(variant),
               str(time.time()), '1' if walk else '2', '--pv', json.dumps(options)]
    subprocess.run(command, check=True, stdout=subprocess.DEVNULL, timeout=150)
    if walk:
        return [folder/chr(65+i)/'fast-1.png' for i in range(COUNT)]
    return folder/'fast-2.png'


def encode(files, dest):
    # Only pack 40 px tiles that changed. Mask the static pixels so each step keeps
    # the same background and needs no approximate 2D transforms of the artwork.
    base = np.asarray(Image.open(files[COUNT//2])).astype(np.int16)
    masks, patches = [], []
    for path in files:
        color = np.asarray(Image.open(path))
        diff = np.max(abs(color-base), axis=2)
        alpha = np.asarray(Image.fromarray((diff > 3).astype('uint8')*255).filter(ImageFilter.MaxFilter(5)))
        tiles = np.dstack((color,alpha)).reshape(18,SIZE,32,SIZE,4).swapaxes(1,2)
        active = tiles[...,3].any(axis=(2,3))
        patches.append(tiles[active])
        masks.append(np.packbits(active).tobytes())
    if not len(patches[0]) or not len(patches[-1]):
        raise ValueError('No movement at the counter')
    patches = np.concatenate(patches)
    rows = (len(patches)+63)//64
    atlas = np.zeros((rows*64,SIZE,SIZE,4), np.uint8)
    atlas[:len(patches)] = patches
    atlas = atlas.reshape(rows,64,SIZE,SIZE,4).swapaxes(1,2).reshape(rows*SIZE,64*SIZE,4)
    Image.fromarray(atlas).save(dest, quality=88, method=2)
    return base64.b64encode(b''.join(masks)).decode('ascii')


def rebuild(key, dest):
    recipe, variant = SHOPS[key]
    start = time.monotonic()
    with tempfile.TemporaryDirectory(dir=ROOT/'Logs') as tmp:
        frames = renders(Path(tmp), recipe, variant, True)
        wide = renders(Path(tmp), recipe, variant, False)
        for path, name in ((frames[12],key), (wide,key+'-wide')):
            with Image.open(path) as file:
                file.save(dest/(name+'.jpg'), quality=93, subsampling=0)
        data = encode(frames, dest/(key+'.webp'))
    # The review references the atlas through the same offline packer as stills.
    (dest/(key+'.mask')).write_text(data)
    print(key, round(time.monotonic()-start,1), 's', flush=True)


def install(keys, source):
    page = GUIDE/'index.html'
    text = page.read_text()
    for key in keys:
        mask = (source/(key+'.mask')).read_text()
        pattern = r'(<img src="img/' + re.escape(key) + r'\.webp" alt="" data-tiles=")[^"]*"'
        text, n = re.subn(pattern, lambda m: m[1] + mask + '"', text)
        if n != 1:
            raise ValueError(f'Expected one atlas template for {key}')
        for ext in ('.webp', '.jpg', '-wide.jpg'):
            shutil.copyfile(source/(key+ext), GUIDE/'img'/(key+ext))
    page.write_text(text)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('shops', nargs='+', choices=SHOPS)
    cli.add_argument('--out', type=Path, default=ROOT/'Logs/wld/stalls')
    cli.add_argument('--install', action='store_true', help='Copy a reviewed render into the guide without rendering again')
    args = cli.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    if args.install:
        install(args.shops, args.out)
    else:
        for key in args.shops:
            rebuild(key, args.out)
