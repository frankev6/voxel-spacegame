"""Small batches of independent, bounded Blender renders for the second book."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import time
import shutil
import tempfile

here = Path(__file__).resolve().parent
root = here.parents[2]
out = root / 'docs/design/wasteland/r2/img'
logs = root / 'Logs/wld/r2'
blender = os.environ.get('BLENDER') or shutil.which('blender') or '/Applications/Blender.app/Contents/MacOS/Blender'

def recipe(name):
    src = Path(name)
    return src if src.suffix else here.parent / 'studies' / (name + '.py')


def preview(args, cli, options=None):
    src = recipe(args.recipe)
    if not src.is_file():
        cli.error(f'No Python study at {src}')
    views = args.views or [1]
    renderer = args.renderer or 'fast'
    variant = args.variant or 0
    if not 1 <= len(views) <= 3 or len(set(views)) != len(views) or min(views) < 1:
        cli.error('Choose one to three distinct views, starting at 1')
    logs.mkdir(parents=True, exist_ok=True)
    dest = Path(tempfile.mkdtemp(prefix=src.stem+'-', dir=logs)).resolve()
    logfile = dest / 'preview.log'
    cmd = [blender, '-b', '--factory-startup', '--disable-autoexec', '--python-exit-code', '1',
           '-P', str(here/'preview.py'), '--', str(src.resolve()), str(dest), renderer,
           str(variant), str(time.time()), *map(str, views)]
    watch = 0
    if options:
        cmd.extend(['--pv', json.dumps(options)])
        watch = options['watch']
        if watch:
            print(dest, flush=True)
    try:
        with logfile.open('w') as log:
            # Stay in the guard's process group, including during a watch.
            subprocess.run(cmd, stdout=log, stderr=subprocess.STDOUT, check=True, timeout=180+watch)
    except (OSError, subprocess.SubprocessError) as error:
        lines = logfile.read_text(errors='replace').splitlines()
        reason = next((s for s in reversed(lines) if 'Error:' in s and not s.startswith('Error:')), '')
        if not reason:
            reason = str(error) if isinstance(error, OSError) else '\n'.join(lines[-4:]) or 'Blender failed'
        raise SystemExit(f'{reason}\nLog {logfile}')
    result = logfile.read_text(errors='replace').splitlines()
    if not any(s.startswith('DRAFT ') for s in result):
        raise SystemExit(f'Blender returned no drafts. See {logfile}')
    if options:
        data = json.loads((dest/'status.json').read_text())
        if data.get('error'):
            raise SystemExit(f"{data['error']}\nLog {logfile}")
        for line in dict.fromkeys(s for s in result if s.startswith('FALLBACK ')):
            print(line)
        print(f"{data['renderer']} {data['seconds']:.3f}s {dest/data['image']}")
        return
    for line in result:
        if line.startswith(('DRAFT ', 'FALLBACK ')):
            print(line)
    print('Log', logfile)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(epilog='If the shape you need is missing, make the tool for it. '
        'Add a Python helper, call mesh() directly or use bpy. See ArtSource/Wasteland/PREVIZ.md.')
    cli.add_argument('shots', nargs='*', help='existing book plates')
    cli.add_argument('--recipe', help='study name or path to a trusted local Python file')
    cli.add_argument('--renderer', choices=['fast', 'cycles', 'both'], help='default fast')
    cli.add_argument('--variant', type=int)
    cli.add_argument('--views', type=int, nargs='+', help='up to three cameras on one build')
    cli.add_argument('--draft', action='store_true')
    args = cli.parse_args()
    if args.recipe:
        if args.shots or args.draft:
            cli.error("Use --recipe separately from book plates")
        preview(args, cli)
        raise SystemExit()
    if args.renderer or args.variant is not None or args.views:
        cli.error('--renderer, --variant and --views require --recipe')
    if not args.shots:
        cli.error('Specify --recipe or a book plate')
    logs.mkdir(exist_ok=True, parents=True)
    out.mkdir(exist_ok=True, parents=True)
    for name in args.shots:
        if not name.replace('-', '').isalnum():
            cli.error('Invalid plate name')
        path = (logs if args.draft else out) / (name+'.jpg')
        cmd = [blender, '-b', '--factory-startup', '--python-exit-code', '1',
               '--python', str(here/'studio.py'), '--', name, str(path)]
        if args.draft:
            cmd.append('--draft')
        with (logs/(name+'.log')).open('w') as log:
            subprocess.run(cmd, stdout=log, stderr=subprocess.STDOUT, check=True, timeout=270)
        print(name, path.stat().st_size, flush=True)
