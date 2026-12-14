#!/usr/bin/env python3
"""Submit independent Blender shots to Newton Ops using host-local files.

--probe checks the two GPU hosts with the factory scene. For real shots supply
--mac SCENE OUTPUT and/or --windows SCENE OUTPUT using absolute paths on
those machines. This command never checks out a repo or uploads artwork.
"""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path, PurePosixPath, PureWindowsPath
import re
import shlex
import subprocess
import sys

TOOLS = Path(__file__).resolve().parent
# 'pc' and 'newton-windows' reach the same GPU. Use native Blender once.
# Newton interprets a drive letter as a repo-relative cwd. Always use a host root or home.
HOSTS = {'mac': ('METAL', '/'), 'newton-windows': ('OPTIX', '~')}


def job(host, paths, args):
    backend, cwd = HOSTS[host]
    if host == 'mac':
        executable = 'exe=/Applications/Blender.app/Contents/MacOS/Blender'
    else:
        version = '.'.join(args.version.split('.')[:2])
        executable = f'exe="/c/Program Files/Blender Foundation/Blender {version}/blender.exe"'
        if not paths:
            executable += '''
if [ ! -x "$exe" ]; then
    for f in "/c/Program Files/Blender Foundation"/*/blender.exe; do
        if [ -x "$f" ]; then exe="$f"; fi
    done
fi'''
    if paths:
        PathType = PurePosixPath if host == 'mac' else PureWindowsPath
        scene, out = map(PathType, paths)
        if (not scene.is_absolute() or not out.is_absolute() or scene.suffix.lower() != '.blend'
                or any('..' in p.parts or '\n' in str(p) for p in (scene, out))):
            raise ValueError('Supply absolute paths to a staged .blend file and a new output directory')
        worker = 'drywake-blender-preview.py'
        flags = ['--scene', scene.as_posix(), '--out', out.as_posix(), '--version', args.version,
                 '--backend', backend, '--mode', args.mode]
        for k in ('frames', 'samples', 'width'):
            if getattr(args, k) is not None:
                flags.extend(['--' + k, str(getattr(args, k))])
    else:
        worker = 'drywake-render-probe.py'
        flags = [backend, '--quick']
    # Only our reviewed Python worker travels in the command. Use argv quoting for all scene paths.
    script = (TOOLS / worker).read_text(encoding='utf-8')
    command = ('set -e\n' + executable + '\n' +
               'test -x "$exe" || { echo "Requested Blender executable missing" >&2; exit 2; }\n' +
               'exec "$exe" --background --factory-startup --disable-autoexec --python-exit-code 1 ' +
               shlex.join(['--python-expr', script, '--'] + flags))
    return ['newton', 'ops', 'run', '--host', host, '--cwd', cwd, '--title',
            'Drywake Blender ' + backend + ' ' + (args.mode if paths else 'probe'), '--json', '--', command]


def submit(cmd):
    # Submission only. Newton owns process supervision. Never retry an uncertain dispatch.
    result = subprocess.run(cmd, text=True, capture_output=True, timeout=30, cwd=Path.home())
    if result.returncode:
        raise RuntimeError(result.stderr[:500] or 'Check newton ops status before retrying')
    return json.loads(result.stdout)['runId']


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--probe', action='store_true')
    for alias in ('mac', 'windows'):
        parser.add_argument('--' + alias, nargs=2, metavar=('SCENE', 'OUTPUT'))
    parser.add_argument('--mode', choices=('draft','review','motion'), default='draft')
    parser.add_argument('--frames')
    parser.add_argument('--samples', type=int)
    parser.add_argument('--width', type=int)
    parser.add_argument('--version', default='5.2.2')
    parser.add_argument('--plan', action='store_true', help='Print the command arrays without submitting')
    args = parser.parse_args()
    if not re.fullmatch(r'[0-9]+\.[0-9]+\.[0-9]+', args.version):
        parser.error('Specify the exact Blender release')
    if args.probe == bool(args.mac or args.windows):
        parser.error('Choose either --probe or one or two host-local shots')
    if args.mode == 'motion' and not args.frames:
        parser.error('Motion needs --frames START:END[:STEP]')
    try:
        commands = [job(host, paths, args) for host, paths in zip(HOSTS, (args.mac, args.windows))
                    if args.probe or paths]
    except ValueError as e:
        parser.error(str(e))
    if args.plan:
        print(json.dumps(commands))
        return
    failed = False
    with ThreadPoolExecutor(max_workers=len(commands)) as pool:
        pending = [(cmd[4], pool.submit(submit, cmd)) for cmd in commands]
        for host, future in pending:
            try:
                print(host, future.result())
            except (OSError, ValueError, KeyError, subprocess.TimeoutExpired, RuntimeError) as exc:
                print(host, type(exc).__name__, 'Check newton ops status before retrying.', file=sys.stderr)
                failed = True
    sys.exit(int(failed))


if __name__ == '__main__':
    main()
