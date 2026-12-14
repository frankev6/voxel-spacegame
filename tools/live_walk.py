"""tools/try --walk market   or   tools/try bobbin inverted --walk"""
import argparse
from concurrent.futures import ThreadPoolExecutor
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / 'Builds/Unity/Walk/Drywake.app/Contents/MacOS/Drywake'


def launch():
    if '--help' in sys.argv or '-h' in sys.argv:
        arguments()
    if not APP.is_file():
        sys.exit('Build the local preview once with tools/build-drywake.sh --walk (see docs/08-tools.md).')
    base = ROOT/'Logs/walk'
    base.mkdir(parents=True, exist_ok=True)
    folder = Path(tempfile.mkdtemp(dir=base))
    check = '--check' in sys.argv
    print(f'Live walk → {folder}\nClose the preview window to stop watching.', flush=True)
    os.execv(sys.executable, [sys.executable, str(ROOT/'tools/guard-drywake.py'),
             '--log', str(folder/'walk.log'), '--watch', str(folder/'player.log'), '--watch', str(folder),
             '--timeout', '420' if check else '7200', '--stall', '180' if check else '3600',
             '--', sys.executable, '-Bu', __file__, str(folder), str(time.time_ns()), *sys.argv[1:]])


def arguments():
    parser = argparse.ArgumentParser(prog='tools/try', description=__doc__)
    parser.add_argument('--walk', action='store_true', required=True, help='watch a new walkaround in the preview player')
    parser.add_argument('studies', nargs='+', help='market for all eight, or up to eight study names')
    parser.add_argument('--check', action='store_true', help='walk the whole market, save paired views and quit')
    parser.add_argument('--shots', action='store_true', help='save a still on load and after replacements')
    return parser.parse_args()


def run(folder, start):
    from walk_export import MERCHANTS, export, sources
    args = arguments()
    names = MERCHANTS if args.studies == ['market'] else tuple(args.studies)
    if len(names) > 8 or len(set(names)) != len(names) or any("\n" in name or "\r" in name for name in names):
        sys.exit('Choose 1–8 distinct studies.')
    if args.check and (names != MERCHANTS or args.shots):
        sys.exit('Use tools/try --walk market --check for the eight scripted approaches.')
    files = [tuple(sources(name)) for name in names]

    def stamps():
        def modified(path):
            try:
                return path.stat().st_mtime_ns
            except FileNotFoundError:
                return 0
        return [tuple(map(modified, group)) for group in files]

    def changed(i):
        export(names[i], folder/f'{i+1}.dwmodel')

    def elapsed(ns):
        return f'{(ns-start)/1e9:.3f}s'

    (folder/'lineup.txt').write_text(''.join(
        f'{MERCHANTS.index(n)+1 if n in MERCHANTS else 0} {n}\n' for n in names))
    command = [str(APP), '-drywakeWalk', str(folder), '-logFile', str(folder/'player.log'),
               '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720']
    if args.shots:
        (folder/'shots').mkdir()
    if args.check:
        command += ['-drywakeProof', str(folder/'route'), '-drywakeMarkets']
    before = stamps()
    with ThreadPoolExecutor(max_workers=4) as pool:
        list(pool.map(changed, range(len(names))))
        print('Exported', *names, 'at', elapsed(time.time_ns()))
        frames = folder/'frames.tsv'
        ready = False
        deadline = time.monotonic() + 120
        with subprocess.Popen(command) as player:
            try:
                while player.poll() is None:
                    if not ready and frames.exists():
                        ready = True
                        print('First frame', elapsed(frames.stat().st_mtime_ns))
                    if not ready and time.monotonic() > deadline:
                        sys.exit('No preview frame. Rebuild the walk player and check player.log.')
                    if not args.check:
                        after = stamps()
                        for i,(old,new) in enumerate(zip(before,after)):
                            if old == new:
                                continue
                            try:
                                changed(i)
                                print('Saved', names[i], elapsed(time.time_ns()))
                            except (ValueError, OSError, subprocess.SubprocessError) as error:
                                print('Keeping previous model. Fix and save again.', str(error).replace('\n',' '))
                        before = after
                    time.sleep(.1)
            finally:
                if player.poll() is None:
                    player.terminate()
    if player.returncode or not ready:
        sys.exit(f'Player exited {player.returncode}. See player.log')
    if args.check:
        route = folder/'route'
        lines = (route/'walk.txt').read_text().splitlines()
        expected = {f'{i}-{view}.png' for i in range(1,9) for view in ('approach','counter')}
        if (not (route/'result.txt').read_text().startswith('PASS') or len(lines) != 8
                or any('ground=True' not in line for line in lines)
                or expected != {p.name for p in route.glob('*.png') if p.stat().st_size}):
            sys.exit('Incomplete market walk.')
    print('Finished', elapsed(time.time_ns()))
    for path in folder.glob('*.dwmodel'):
        path.unlink()  # Keep receipts and requested stills, avoid accumulating 100 MB per walk.


if __name__ == '__main__':
    folder, start = Path(sys.argv[1]), int(sys.argv[2])
    del sys.argv[1:3]
    run(folder, start)
