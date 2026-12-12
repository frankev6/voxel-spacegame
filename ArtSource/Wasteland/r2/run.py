"""Small batches of independent, bounded Blender renders for the second book."""
import argparse
import os
from pathlib import Path
import subprocess

here = Path(__file__).resolve().parent
root = here.parents[2]
out = root / 'docs/design/wasteland/r2/img'
logs = root / 'Logs/wld/r2'
blender = os.environ.get('BLENDER','/Applications/Blender.app/Contents/MacOS/Blender')
if __name__ == '__main__':
    cli = argparse.ArgumentParser()
    cli.add_argument('shots', nargs='+')
    cli.add_argument('--draft', action='store_true')
    args = cli.parse_args()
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
