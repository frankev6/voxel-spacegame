#!/usr/bin/env python3
"""Run a bounded capture in the actual Unity player, writing only to the requested proof folder."""
import argparse
import pathlib
import shutil
import struct
import subprocess
import sys

root = pathlib.Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--app', type=pathlib.Path, default=root / 'Builds/Unity/Drywake.app',
                    help='Path to the Windows Drywake.exe or macOS Drywake.app bundle')
parser.add_argument('--output', type=pathlib.Path, default=root / 'Logs/wld/player-proof')
parser.add_argument('--film', action='store_true', help='Capture the entire continuous seat exchange at 30 frames per second')
plates = ['start', 'yard', 'keel', 'arch', 'flight', 'landing', 'driver', 'tunnel', 'eject', 'needle', 'basalt-before', 'basalt-after']
parser.add_argument('--fps', type=int, choices=(15, 30), help='Transfer film rate (default 30), keep 60 Hz simulation')
size = parser.add_mutually_exclusive_group()
size.add_argument('--draft', action='store_true', help='Quick 960x540 iteration, default is 1280x720')
size.add_argument('--review', action='store_true', help='1920x1080 stills when detail matters')
parser.add_argument('--stills', nargs='+', choices=plates, help='Copy one to three chosen plates to a new share/ folder after PASS')
args = parser.parse_args()
if args.fps and not args.film:
    parser.error('--fps requires --film')
if args.review and args.film:
    parser.error('Use --review for stills only')
if args.stills and (len(args.stills) > 3 or len(set(args.stills)) != len(args.stills)):
    parser.error('Choose up to three distinct plates')
width, height = (960, 540) if args.draft else (1920, 1080) if args.review else (1280, 720)
app = args.app.resolve()
exe = app if app.suffix.lower() == '.exe' else app / 'Contents/MacOS/Drywake'
if not exe.is_file():
    parser.error(f'Player not found at {exe}. Pass --app the extracted Drywake.exe or the Drywake.app bundle.')
out = args.output.resolve()
out.mkdir(parents=True, exist_ok=True)
if args.stills and (out / 'share').exists():
    parser.error('Choose a fresh output folder to preserve the previous selection')
result = out / 'result.txt'
log = out / 'player.log'
if args.film and next(out.glob('frame*.png'), None):
    parser.error('Use a fresh film directory to keep earlier frames intact.')
result.unlink(missing_ok=True)
log.unlink(missing_ok=True)
(out / 'ticks.txt').unlink(missing_ok=True)
for plate in plates:
    (out / (plate + '.png')).unlink(missing_ok=True)
options = ['-drywakeFilm'] if args.film else []
if args.draft:
    options.append('-drywakeDraft')
if args.review:
    options.append('-drywakeReview')
if args.fps == 15:
    options.append('-drywakeFilm15')
with (out / 'stdout').open('w') as stdout:
    run = subprocess.run([str(exe), '-screen-fullscreen', '0', '-screen-width', str(width),
                          '-screen-height', str(height), '-logFile', str(log), '-drywakeProof', str(out)] + options,
                         stdout=stdout, stderr=subprocess.STDOUT, timeout=210 if args.film else 90)
summary = result.read_text(encoding='utf-8-sig') if result.exists() else 'No result'
print(summary, out)
errors = [line for line in log.read_text(encoding='utf-8', errors='replace').splitlines()
          if 'Exception:' in line or 'Assertion failed' in line] if log.exists() else ['No player log']
missing = [plate for plate in plates if not (out / (plate + '.png')).is_file()]
if run.returncode or errors or missing or not summary.startswith('PASS '):
    print('Errors', errors[:5], 'Missing captures', missing, file=sys.stderr)
    sys.exit(1)


def verify_image(path):
    with path.open('rb') as png:
        hdr = png.read(24)
        if len(hdr) != 24 or not hdr.startswith(b'\x89PNG\r\n\x1a\n') or struct.unpack('>II', hdr[16:]) != (width, height):
            sys.exit(f'Unexpected size or format in {path.name}. Rebuild the player for {width}x{height}.')


for plate in plates:
    verify_image(out / (plate + '.png'))
if args.film:
    frames = sorted(out.glob('frame*.png'))
    if len(frames) < 2 or any(p.name != f'frame{i:04}.png' for i, p in enumerate(frames, 1)):
        sys.exit('Missing or non-consecutive film frames')
    for frame in frames:
        verify_image(frame)
    # The transfer starts on render frame ten. Tick samples bracket the cut to stage four.
    trace = [line.split()[:2] for line in (out / 'ticks.txt').read_text(encoding='utf-8-sig').splitlines()]
    lower = max((int(t) for t, stage in trace if stage == '3'), default=0)
    upper = min((int(t) for t, stage in trace if stage == '4'), default=0)
    stride = 60 // (args.fps or 30)
    ticks = (len(frames) - 9) * stride
    if not lower or ticks < lower or ticks - stride >= upper:
        sys.exit('Film length does not match tick trace and requested rate. Rebuild the player.')
    (out / 'frame.fps').write_text(str(args.fps or 30) + '\n')
if args.stills:
    share = out / 'share'
    share.mkdir()
    for plate in args.stills:
        shutil.copyfile(out / (plate + '.png'), share / (plate + '.png'))
