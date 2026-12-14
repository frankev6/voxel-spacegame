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


def wheel_fit(path, names, snapshot):
    import trial
    if not path.with_suffix('.trial.json').is_file():
        raise ValueError('Visual only. Add fitting() to a stock profile or omit --vehicle')
    data = trial.verify(path)
    if data['case'] != 'keel':
        raise ValueError('Expected a Keel study. Omit --vehicle for visual inspection')
    # Resolve by profile and position, never by order in a recipe.
    slots = {6:([4,0,4],[2,6,6],0), 2:([4,7,7],[2,1,3],1)}
    bindings = []
    for part in data['parts']:
        profile = part['profile']
        key = part['id']
        if profile not in slots:
            raise ValueError(f'{key} / needs game code or a supported slot for {profile}')
        if part['node'] not in names or part['mount'] not in names:
            raise ValueError(f'{key} / missing node or mount')
        expected = slots.pop(profile)
        for field, value in zip(('min','cells','turn'), expected):
            if part[field] != value:
                raise ValueError(f"{key} / {field} {part[field]}, expected {value}")
        bindings.append(dict(id=key, status='reused', profile=profile, mount=part['mount']))
    if slots:
        raise ValueError(f'Missing stock profile(s) {sorted(slots)}')
    if snapshot and snapshot['stockSha256'] != digest(ROOT/'Assets/Game/App/Drywake/Art.bytes'):
        raise ValueError('Stale stock snapshot')
    from fit import report
    result = report(data, snapshot)
    offset = 0
    for c in data['controls']:
        if c['name']=='guard' and c['value']:
            offset = c['value']*.25
            bindings.append(dict(id='lip', status='changed', stockY=0, studyY=offset))
    print(f"{path.stem} · {result['summary']}",flush=True)
    return dict(parts=data['parts'],sourceSha256=data['sourceSha256'],bindings=bindings,
                offset=offset,fit=result)


def export(folder, source, variant, controls, index, vehicle, snapshot, poses):
    path = folder/f'{index}.dwmodel'
    cmd = [sys.executable, str(ROOT/'tools/pv'), str(source),
           *(f'{k}={v}' for k,v in controls.items()), '--variant', str(variant), '--unity', str(path)]
    start = monotonic()
    with (folder/f'export-{index}.log').open('w') as log:
        settings = dict(os.environ,DRYWAKE_TRIAL_POSES=poses or '')
        subprocess.run(cmd, stdout=log, check=True, timeout=180,env=settings)
    names = describe(path)
    span = 0
    if source.stem == 'bobbin' and variant == 2:
        span = controls.get('span', .52)
        if span <= 0 or not {'body','cargo','wheel_L','wheel_R'} <= names:
            raise ValueError('Grounded Bobbin needs positive span, body, cargo and two wheel pivots')
    extra = wheel_fit(path,names,snapshot) if vehicle else {}
    if poses:
        extra['frames'] = json.loads(path.with_suffix('.poses.json').read_text())
    return dict(file=f'Assets/KitTrial-{folder.name}/{path.name}', sha=digest(path),
                controls=controls, span=span, exportSeconds=monotonic()-start, **extra)


@contextmanager
def staged(root, folder, cases):
    """Only the owner removes the staged inputs, even on test failure or cancellation."""
    from unity_tool_lock import ProjectLock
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
    count = 6 if 'frames' in cases[0] else len(cases)
    size = (1920,720) if count==6 else (640*count,360)
    for filename, expected in [('sheet',size)] + [(i,(1280,720)) for i in range(count)]:
        with (folder/f'{filename}.png').open('rb') as f:
            header = f.read(24)
            if header[:8] != b'\x89PNG\r\n\x1a\n' or struct.unpack('>II',header[16:]) != expected:
                raise ValueError(f'Unexpected frame {filename}')
    return float(tests[0].get('duration','0'))


def native(folder,cases):
    if sys.platform != 'darwin':
        raise RuntimeError('Use --check here. The graphics trial requires the Mac Unity runner.')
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
    mode = cli.add_mutually_exclusive_group()
    mode.add_argument('--scene',choices=['yard'],default='yard')
    mode.add_argument('--vehicle',choices=['keel'],help='check the front-right fitting and guard')
    cli.add_argument('--snapshot',type=Path,help='read measured travel limits from a previous vehicle trial')
    cli.add_argument('--variant',type=int)
    cli.add_argument('--poses',help='stage six rigid poses from one yard study')
    cli.add_argument('--check',action='store_true',help='only export and validate, no Editor or GPU')
    args = cli.parse_intermixed_args()
    source = recipe(args.study).resolve()
    if not source.is_file():
        cli.error(f'No trusted study at {source}')
    variant = args.variant if args.variant is not None else (2 if source.stem=='bobbin' else 0)
    if args.snapshot:
        if not args.vehicle:
            cli.error('--snapshot needs --vehicle')
        args.snapshot = args.snapshot.resolve()
    scenario = args.vehicle or args.scene
    os.chdir(ROOT)
    base = ROOT/'Logs/try'
    base.mkdir(parents=True,exist_ok=True)
    folder = Path(tempfile.mkdtemp(dir=base))
    start = monotonic()
    print(f'{source.stem} · {scenario} · {folder}',flush=True)
    try:
        edits = pairs(args.controls)
        if args.poses and (args.vehicle or len(edits)!=1):
            raise ValueError('Choose a single yard study for --poses')
        if source.stem=='bobbin' and variant==2 and not args.controls and not args.poses:
            edits = [dict(span=.52),dict(span=.64)]
        def git(*a):
            return subprocess.check_output(['git',*a], text=True).strip()
        request = dict(id=folder.name, subject=source.stem, source=digest(source), variant=variant,
                       stockSha256=digest(ROOT/'Assets/Game/App/Drywake/Art.bytes'),
                       scenario=scenario, revision=git('rev-parse','HEAD'), dirty=git('status','--short'))
        snapshot = json.loads(args.snapshot.read_text()) if args.snapshot else None
        cases = [export(folder,source,variant,edit,i,args.vehicle,snapshot,args.poses) for i,edit in enumerate(edits)]
        if args.vehicle:
            import trial
            for i in range(len(cases)):
                trial.verify(folder/f'{i}.dwmodel')
        if request['source'] != digest(source):
            raise ValueError('Source changed during export, retry')
        (folder/'request.json').write_text(json.dumps(dict(request,cases=cases),indent=2))
        result = {} if args.check else native(folder,cases)
        if args.vehicle and not args.check:
            measured = json.loads((folder/'snapshot.json').read_text())
            if measured['stockSha256'] != result['stockSha256']:
                raise ValueError('Stock library changed between export and test')
            import fit
            result['drives'] = []
            for i in range(len(cases)):
                data = trial.verify(folder/f'{i}.dwmodel')
                actual = json.loads((folder/f'drive-{i}.json').read_text())
                actual['fit'] = fit.report(data, measured)
                result['drives'].append(actual)
                print(f"{i} · {measured['workshop']} {actual['fit']['summary']}")
        elapsed = monotonic()-start
        result.update(id=folder.name,elapsed=elapsed,mode='export' if args.check else 'graphics PlayMode')
        (folder/'result.json').write_text(json.dumps(result,indent=2))
        print(', '.join(c['sha'][:10] for c in cases),result['mode'],f'{elapsed:.2f}s',
              'checked' if args.check else folder/'sheet.png')
    except (ValueError,RuntimeError,OSError,subprocess.SubprocessError,KeyError,IndexError,struct.error,ElementTree.ParseError) as exc:
        raise SystemExit(f'Trial failed: {exc}\n{folder}') from None
