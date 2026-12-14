"""Run a trusted Python study, or reproduce the earlier Blender book plates."""
import argparse
import ast
import json
import os
from pathlib import Path
import subprocess
import time
import shutil
import tempfile
import sys

here = Path(__file__).resolve().parent
root = here.parents[2]
out = root / 'docs/design/wasteland/r2/img'
logs = root / 'Logs/wld/r2'
blender = os.environ.get('BLENDER') or shutil.which('blender') or '/Applications/Blender.app/Contents/MacOS/Blender'

def recipe(name):
    src = Path(name)
    return src if src.suffix else here.parent / 'studies' / (name + '.py')


def legacy(src):
    # Direct Blender studies need the original runner. Don't match comments or docstrings.
    try:
        tree = ast.parse(src.read_bytes())
    except SyntaxError:
        return False  # The watch can recover on the next save.
    for node in ast.walk(tree):
        if isinstance(node, ast.Name) and node.id in ('bpy','CYCLES_ONLY'):
            return True
        if isinstance(node, ast.ImportFrom) and node.module in ('bpy','mathutils'):
            return True
        if isinstance(node, ast.alias) and node.name in ('bpy','mathutils'):
            return True
        if (isinstance(node, ast.Attribute) and node.attr == 'scene'
                and isinstance(node.value, ast.Name) and node.value.id in ('studio','st')):
            return True
    return False


def preview(args, cli, options=None):
    src = recipe(args.recipe)
    if not src.is_file():
        cli.error(f'No Python study at {src}')
    views = args.views or [1]
    renderer = args.renderer or 'fast'
    variant = args.variant or 0
    if not 1 <= len(views) <= 3 or len(set(views)) != len(views) or min(views) < 1:
        cli.error('Choose one to three distinct views, starting at 1')
    export = (options or {}).get('unity')
    only = (options or {}).get('export_only')
    inspect = (options or {}).get('inspect')
    if (export or inspect) and not only and sys.platform != 'darwin':
        cli.error('Use --unity without views or watch for portable export')
    # Old studies that use Blender directly still get their original runner.
    direct = legacy(src)
    if direct and (options or {}).get('poses'):
        cli.error('Pose review uses a shared Python study')
    if direct and (export or inspect):
        cli.error('Use the shared modeling helpers for Unity export')
    standalone = renderer == 'fast' and not direct and (sys.platform == 'darwin' or only)
    logs.mkdir(parents=True, exist_ok=True)
    dest = Path(tempfile.mkdtemp(prefix=src.stem+'-', dir=logs)).resolve()
    logfile = dest / 'preview.log'
    if standalone:
        cmd = [sys.executable, '-u', str(here/'preview.py'), '--standalone']
    else:
        cmd = [blender, '-b', '--factory-startup', '--disable-autoexec', '--python-exit-code', '1',
               '-P', str(here/'preview.py')]
    cmd.extend(['--', str(src.resolve()), str(dest), renderer, str(variant), str(time.time()), *map(str, views)])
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
            reason = str(error) if isinstance(error, OSError) else '\n'.join(lines[-4:]) or 'Preview failed'
        raise SystemExit(f'{reason}\nLog {logfile}')
    result = logfile.read_text(errors='replace').splitlines()
    if inspect:
        for line in result:
            if line.startswith('FIT '):
                print(line)
        if only and not export and any(s.startswith('FIT ') for s in result):
            return
    if not any(s.startswith('DRAFT ') for s in result):
        raise SystemExit(f'No drafts produced. See {logfile}')
    if only:
        print(result[-1])
        return
    if options:
        data = json.loads((dest/'status.json').read_text())
        if data.get('error'):
            raise SystemExit(f"{data['error']}\nLog {logfile}")
        if export:
            print(next(s for s in reversed(result) if s.startswith('DRAFT Unity ')))
        for line in dict.fromkeys(s for s in result if s.startswith(('FALLBACK ', 'TRACE '))):
            print(line)
        file = 'motion.mp4' if options.get('movie') else data['image']
        print(f"{data['renderer']} {data['seconds']:.3f}s {dest/file}")
        return
    for line in result:
        if line.startswith(('DRAFT ', 'FALLBACK ')):
            print(line)
    print('Log', logfile)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(epilog='If the shape you need is missing, make the tool for it. '
        'Add a Python helper or call mesh() directly. See ArtSource/Wasteland/PREVIZ.md.')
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
