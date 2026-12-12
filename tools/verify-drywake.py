#!/usr/bin/env python3
"""Run a bounded capture in the actual Unity player, writing only to the requested proof folder."""
import argparse
import pathlib
import subprocess
import sys

root = pathlib.Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--app', type=pathlib.Path, default=root / 'Builds/Unity/Drywake.app',
                    help='Path to the Windows Drywake.exe or macOS Drywake.app bundle')
parser.add_argument('--output', type=pathlib.Path, default=root / 'Logs/wld/player-proof')
parser.add_argument('--film', action='store_true', help='Capture the entire continuous seat exchange at 30 frames per second')
args = parser.parse_args()
app = args.app.resolve()
exe = app if app.suffix.lower() == '.exe' else app / 'Contents/MacOS/Drywake'
if not exe.is_file():
    parser.error(f'Player not found at {exe}. Pass --app the extracted Drywake.exe or the Drywake.app bundle.')
out = args.output.resolve()
out.mkdir(parents=True, exist_ok=True)
result = out / 'result.txt'
log = out / 'player.log'
if args.film and next(out.glob('frame*.png'), None):
    parser.error('Use a fresh film directory to keep earlier frames intact.')
result.unlink(missing_ok=True)
log.unlink(missing_ok=True)
(out / 'ticks.txt').unlink(missing_ok=True)
plates = ['start', 'yard', 'keel', 'arch', 'flight', 'landing', 'driver', 'tunnel', 'eject', 'needle', 'basalt-before', 'basalt-after']
for plate in plates:
    (out / (plate + '.png')).unlink(missing_ok=True)
with (out / 'stdout').open('w') as stdout:
    run = subprocess.run([str(exe), '-screen-fullscreen', '0', '-screen-width', '1280',
                          '-screen-height', '720', '-logFile', str(log), '-drywakeProof', str(out)] + (['-drywakeFilm'] if args.film else []),
                         stdout=stdout, stderr=subprocess.STDOUT, timeout=210 if args.film else 90)
summary = result.read_text(encoding='utf-8-sig') if result.exists() else 'No result'
print(summary, out)
errors = [line for line in log.read_text(encoding='utf-8', errors='replace').splitlines()
          if 'Exception:' in line or 'Assertion failed' in line] if log.exists() else ['No player log']
missing = [plate for plate in plates if not (out / (plate + '.png')).is_file()]
if run.returncode or errors or missing or not summary.startswith('PASS '):
    print('Errors', errors[:5], 'Missing captures', missing, file=sys.stderr)
    sys.exit(1)
