"""Disposable Unity trials, run with tools/try. No changes to the normal build."""
import argparse
from contextlib import contextmanager
import hashlib
import json
import os
from pathlib import Path
import shutil
import signal
import struct
import subprocess
import sys
import tempfile
from time import monotonic
from xml.etree import ElementTree

from unity_tool_lock import ProjectLock

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT/'ArtSource/Wasteland/r2'))
from run import recipe
from variations import pairs


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def describe(model):
    """Cheap sanity check before paying for an Editor. The importer validates the vertices."""
    with model.open('rb') as f:
        magic, count = struct.unpack('<4sI', f.read(8))
        if magic != b'DWM1' or not 0 < count <= model.stat().st_size // 70:
            raise ValueError('Expected DWM1 meshes')
        for _ in range(count):
            f.read(f.read(1)[0])
            n, m = struct.unpack('<II', f.read(8))
            f.seek(n*16+m*4, 1)
        nodes = json.load(f)['nodes']
    seen = set()
    for node in nodes:
        key = node['name']
        if not key or key in seen or node['parent'] and node['parent'] not in seen:
            raise ValueError(f'Invalid or duplicate part {key}')
        seen.add(key)
    if sum(bool(n.get('mesh')) for n in nodes) != count:
        raise ValueError('Mesh count differs from hierarchy')
    return seen


def export(folder, source, variant, controls, index):
    path = folder/f'{index}.dwmodel'
    cmd = [sys.executable, str(ROOT/'tools/pv'), str(source),
           *(f'{k}={v}' for k,v in controls.items()), '--variant', str(variant), '--unity', str(path)]
    start = monotonic()
    with (folder/f'export-{index}.log').open('w') as log:
        subprocess.run(cmd, stdout=log, check=True, timeout=180)
    names = describe(path)
    span = 0
    if source.stem == 'bobbin' and variant == 2:
        span = controls.get('span', .52)
        if span <= 0 or not {'body','cargo','wheel_L','wheel_R'} <= names:
            raise ValueError('Grounded Bobbin needs positive span, body, cargo and two wheel pivots')
    return dict(file=f'Assets/KitTrial-{folder.name}/{path.name}', sha=digest(path),
                controls=controls, span=span, exportSeconds=monotonic()-start)


@contextmanager
def staged(root, folder, cases):
    """Only the owner removes the staged inputs, even on test failure or cancellation."""
    lockfile = root/'Temp/UnityLockfile'
    with ProjectLock(root, 'tools/try'):
        if lockfile.exists():
            raise RuntimeError('Close the Editor for this checkout before staging new models')
        stage = root/'Assets'/('KitTrial-'+folder.name)
        meta = stage.with_suffix('.meta')
        if meta.exists():
            raise RuntimeError(f'Unexpected staging metadata {meta}')
        stage.mkdir()
        owned = []
        try:
            for i, case in enumerate(cases):
                src = folder/f'{i}.dwmodel'
                dest = stage/src.name
                if dest != root/case['file'] or digest(src) != case['sha']:
                    raise ValueError(f'Stale model or wrong path for revision {i}')
                owned.append(dest)
                shutil.copyfile(src, dest)
            yield
        finally:
            if lockfile.exists():
                raise RuntimeError(f'Editor still holds the project. Check {stage} after exit.')
            for dest in owned:
                dest.unlink(missing_ok=True)
                dest.with_suffix('.dwmodel.meta').unlink(missing_ok=True)
            stage.rmdir()
            meta.unlink(missing_ok=True)


def verify(folder, cases):
    tests = ElementTree.parse(folder/'tests.xml').findall('.//test-case')
    if len(tests) != 1 or not tests[0].get('fullname','').endswith('DrywakeTrialTests.Stage') or tests[0].get('result') != 'Passed':
        raise ValueError('Requested trial missing or failed. Inspect tests.xml')
    if (folder/'receipt').read_text() != folder.name:
        raise ValueError('Stale Unity result')
    for filename, expected in [('sheet', (640*len(cases),360))] + [(i,(1280,720)) for i in range(len(cases))]:
        with (folder/f'{filename}.png').open('rb') as f:
            header = f.read(24)
            if header[:8] != b'\x89PNG\r\n\x1a\n' or struct.unpack('>II',header[16:]) != expected:
                raise ValueError(f'Unexpected frame {filename}')
    return float(tests[0].get('duration','0'))


def native(folder,cases):
    editor = subprocess.check_output(['zsh','-c','source tools/_env.sh; unity_editor'],text=True).strip()
    if not Path(editor).is_file():
        raise RuntimeError('Set UNITY_EDITOR to the project Editor')
    log = folder/'editor.log'
    cmd = [sys.executable,'tools/guard-drywake.py','--log',str(folder/'guard.log'),
           '--watch',str(log),'--timeout','300','--stall','120','--',editor,
           '-batchmode','-force-gfx-mt','-projectPath',str(ROOT),'-runTests',
           '-testPlatform','PlayMode','-testFilter','Game.Tests.PlayMode.App.DrywakeTrialTests.Stage',
           '-testResults',str(folder/'tests.xml'),'-logFile',str(log)]
    art = ROOT/'Assets/Game/App/Drywake/Art.bytes'
    original = digest(art)
    start = monotonic()
    with staged(ROOT,folder,cases):
        proc = subprocess.Popen(cmd,env=dict(os.environ,DRYWAKE_TRIAL=str(folder)),stdout=subprocess.DEVNULL)
        # The guard owns the Editor process group. Let it finish before removing any inputs.
        def cancel(sig, frame):
            proc.terminate()
        handlers = {s:signal.signal(s,cancel) for s in (signal.SIGTERM,signal.SIGHUP,signal.SIGINT)}
        try:
            if proc.wait() != 0:
                raise RuntimeError('Unity failed. Inspect guard.log, tests.xml and editor.log')
        finally:
            for sig,handler in handlers.items():
                signal.signal(sig,handler)
        duration = verify(folder,cases)
    if digest(art) != original:
        raise RuntimeError('Art.bytes changed during trial')
    return dict(editorSeconds=monotonic()-start, caseSeconds=duration, stockSha256=original)


def main():
    cli = argparse.ArgumentParser(description=__doc__,epilog='Example: tools/try bobbin span=.52,.64 --variant 2 --scene yard')
    cli.add_argument('study')
    cli.add_argument('controls',nargs='*',help='name=value or up to three paired revisions')
    cli.add_argument('--scene',choices=['yard'],default='yard')
    cli.add_argument('--variant',type=int)
    cli.add_argument('--check',action='store_true',help='only export and validate, no Editor or GPU')
    args = cli.parse_intermixed_args()
    source = recipe(args.study).resolve()
    if not source.is_file():
        cli.error(f'No trusted study at {source}')
    variant = args.variant if args.variant is not None else (2 if source.stem=='bobbin' else 0)
    os.chdir(ROOT)
    base = ROOT/'Logs/try'
    base.mkdir(parents=True,exist_ok=True)
    folder = Path(tempfile.mkdtemp(dir=base))
    start = monotonic()
    print(f'{source.stem} · {args.scene} · {folder}',flush=True)
    try:
        edits = pairs(args.controls)
        if source.stem=='bobbin' and variant==2 and not args.controls:
            edits = [dict(span=.52),dict(span=.64)]
        def git(*a):
            return subprocess.check_output(['git',*a], text=True).strip()
        request = dict(id=folder.name, subject=source.stem, source=digest(source), variant=variant,
                       scenario=args.scene, revision=git('rev-parse','HEAD'), dirty=git('status','--short'))
        cases = [export(folder,source,variant,edit,i) for i,edit in enumerate(edits)]
        if request['source'] != digest(source):
            raise ValueError('Source changed during export, retry')
        (folder/'request.json').write_text(json.dumps(dict(request,cases=cases),indent=2))
        result = {} if args.check else native(folder,cases)
        elapsed = monotonic()-start
        result.update(id=folder.name,elapsed=elapsed,mode='export' if args.check else 'graphics PlayMode')
        (folder/'result.json').write_text(json.dumps(result,indent=2))
        print(', '.join(c['sha'][:10] for c in cases),result['mode'],f'{elapsed:.2f}s',
              'checked' if args.check else folder/'sheet.png')
    except (ValueError,RuntimeError,OSError,subprocess.SubprocessError,KeyError,IndexError,struct.error,ElementTree.ParseError) as exc:
        raise SystemExit(f'Trial failed: {exc}\n{folder}') from None
