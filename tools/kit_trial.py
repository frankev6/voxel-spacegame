"""Disposable Unity trials, run with tools/try. No changes to the normal build."""
import argparse
from contextlib import ExitStack, contextmanager
import hashlib
import json
import math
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


def stock_digest(path):
    data = path.read_bytes()
    if len(data) < 8 or data[:4] != b'DW02':
        raise ValueError('Expected DW02 in Art.bytes. Run git lfs pull if this is a Git LFS pointer.')
    return hashlib.sha256(data).hexdigest()


def describe(model):
    """Read the same parent-first hierarchy as the importer before paying for an Editor."""
    with model.open('rb') as f:
        magic, count = struct.unpack('<4sI', f.read(8))
        if magic != b'DWM1' or not 0 < count <= model.stat().st_size // 70:
            raise ValueError('Expected DWM1 meshes')
        meshes = set()
        for _ in range(count):
            key = f.read(f.read(1)[0]).decode('ascii')
            n, m = struct.unpack('<II', f.read(8))
            if not key or key in meshes or n < 3 or m < 3 or m % 3:
                raise ValueError(f'Invalid or duplicate mesh {key}')
            meshes.add(key)
            f.seek(n*16+m*4, 1)
        nodes = json.load(f)['nodes']
    seen = {}
    for node in nodes:
        key = node['name']
        if not key or key in seen or node['parent'] and node['parent'] not in seen:
            raise ValueError(f'Invalid or duplicate part {key}')
        seen[key] = node
    if sorted(n['mesh'] for n in nodes if n.get('mesh')) != sorted(meshes):
        raise ValueError('Mesh keys differ from hierarchy')
    return seen


def local(nodes, name, parent='', *, mesh=False, expected=None):
    """Unity Find(name) here only resolves a direct child. Return its local metres."""
    node = nodes.get(name)
    if not node or node['parent'] != parent or (mesh and not node['mesh']):
        raise ValueError(f'Expected {"mesh" if mesh else "node"} {name} directly under {parent or "root"}')
    xyz = node['position']
    if len(xyz) != 3 or not all(map(math.isfinite, xyz)):
        raise ValueError(f'{name} / invalid position')
    if expected is not None and math.dist(xyz, expected) >= .0001:
        raise ValueError(f'{name} / position {xyz}, expected {expected}')
    return xyz


def bobbin_span(nodes, controls):
    local(nodes, 'body')
    span = local(nodes, 'wheel_R', 'body')[0]
    if span <= 0:
        raise ValueError('Grounded Bobbin needs a positive span')
    local(nodes, 'wheel_R', 'body', expected=(controls.get('span',span),.16,0))
    local(nodes, 'wheel_L', 'body', expected=(-span,.16,0))
    local(nodes, 'cargo', 'body', expected=(0,.82,0))
    return span


def outlet_lift(nodes, controls):
    local(nodes, 'pack')
    for side in ('L','R'):
        local(nodes, 'pack_'+side, 'pack')
        local(nodes, 'jet_'+side, mesh=True)
    lift = local(nodes, 'exhaust_R', 'jet_R')[1]
    local(nodes, 'exhaust_L', 'jet_L', expected=(0,0,-.375))
    local(nodes, 'exhaust_R', 'jet_R', expected=(0,controls.get('lift',lift),-.375))
    return lift


def wheel_fit(path, nodes, snapshot, controls=None):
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
        expected = slots.pop(profile)
        for field, value in zip(('min','cells','turn'), expected):
            if part[field] != value:
                raise ValueError(f"{key} / {field} {part[field]}, expected {value}")
        center = [(a+b*.5)*.25 for a,b in zip(part['min'],part['cells'])]
        local(nodes, part['node'], mesh=True, expected=center)
        local(nodes, part['mount'], part['node'], expected=(0,0,0))
        if profile == 2:
            offset = local(nodes, 'lip', part['node'])[1]
            if controls and 'guard' in controls and abs(controls['guard']*.25-offset) >= .0001:
                raise ValueError(f'lip / offset {offset} m disagrees with guard control')
        bindings.append(dict(id=key, status='reused', profile=profile, mount=part['mount']))
    if slots:
        raise ValueError(f'Missing stock profile(s) {sorted(slots)}')
    if snapshot and snapshot['stockSha256'] != digest(ROOT/'Assets/Game/App/Drywake/Art.bytes'):
        raise ValueError('Stale stock snapshot')
    from fit import report
    result = report(data, snapshot)
    if abs(offset) > .0001:
        bindings.append(dict(id='lip', status='changed', stockY=0, studyY=offset))
    print(f"{path.stem} · {result['summary']}",flush=True)
    return dict(parts=data['parts'],sourceSha256=data['sourceSha256'],bindings=bindings,
                offset=offset,fit=result)


def site_data(path):
    import trial
    site = json.loads(path.with_suffix('.site.json').read_text())
    if (site['version'] != 1 or site['modelSha256'] != digest(path)
            or site['sourceSha256'] != trial.source_digest(site['inputs'])):
        raise ValueError('Stale site or inputs. Export the study again.')
    return site


def export(folder, source, variant, controls, index, scenario, snapshot, poses):
    path = folder/f'{index}.dwmodel'
    cmd = [sys.executable, str(ROOT/'tools/pv'), str(source),
           *(f'{k}={v}' for k,v in controls.items()), '--variant', str(variant), '--unity', str(path)]
    start = monotonic()
    with (folder/f'export-{index}.log').open('w') as log:
        settings = dict(os.environ,DRYWAKE_TRIAL_POSES=poses or '',
                        DRYWAKE_TRIAL_SITE='1' if scenario=='works' else '')
        subprocess.run(cmd, stdout=log, check=True, timeout=180,env=settings)
    nodes = describe(path)
    extra = {}
    if scenario == 'keel':
        extra = wheel_fit(path, nodes, snapshot, controls)
    elif scenario == 'works':
        import routes
        site = site_data(path)
        diagnostic = routes.report(site)
        print(diagnostic['summary'],flush=True)
        # JsonUtility reads Vector3[], but cannot read nested arrays.
        for lane in [*site['routes'],site['pack']]:
            lane['points'] = [dict(zip('xyz',p)) for p in lane['points']]
        extra.update(site=site,diagnostics=diagnostic)
    elif scenario == 'outlets':
        extra.update(outlets=True, lift=outlet_lift(nodes, controls))
    elif source.stem == 'bobbin' and variant == 2:
        extra['span'] = bobbin_span(nodes, controls)
    if poses:
        extra['frames'] = json.loads(path.with_suffix('.poses.json').read_text())
    return dict(file=f'Assets/KitTrial-{folder.name}/{path.name}', sha=digest(path),
                controls=controls, exportSeconds=monotonic()-start, **extra)


@contextmanager
def staged(root, folder, cases, others=()):
    """Only the owner removes the staged inputs, even on test failure or cancellation."""
    from unity_tool_lock import ProjectLock
    lockfile = root/'Temp/UnityLockfile'
    with ProjectLock(root, 'tools/try'):
        if lockfile.exists():
            raise RuntimeError('Close the Editor for this checkout before staging new models')
        with ExitStack() as stack:
            for path, entries in [(folder,cases),*others]:
                stack.enter_context(_stage_models(root,path,entries,lockfile))
            yield


@contextmanager
def _stage_models(root,folder,cases,lockfile):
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
    count = 6 if 'frames' in cases[0] or cases[0].get('outlets') or 'site' in cases[0] else len(cases)
    size = (1920,720) if count==6 else (640*count,360)
    for filename, expected in [('sheet',size)] + [(i,(1280,720)) for i in range(count)]:
        with (folder/f'{filename}.png').open('rb') as f:
            header = f.read(24)
            if len(header) != 24 or header[:8] != b'\x89PNG\r\n\x1a\n' or struct.unpack('>II',header[16:]) != expected:
                raise ValueError(f'Unexpected frame {filename}')
            f.seek(-12, 2)
            if f.read() != bytes.fromhex('0000000049454e44ae426082'):
                raise ValueError(f'Incomplete frame {filename}')
    return float(tests[0].get('duration','0'))


def drive_evidence(folder, index, case):
    """Fail a missing or cross-wired recording before publishing a successful run."""
    drive = json.loads((folder/f'drive-{index}.json').read_text())
    name = f'turn-{index}.json' if index else 'turn.json'
    trace = json.loads((folder/name).read_text())
    if (trace['version'] != 1 or trace['hz'] != 60 or trace['modelSha256'] != case['sha']
            or trace['sourceSha256'] != case['sourceSha256']):
        raise ValueError(f'{name} / stale or incompatible recording')
    rows = trace['samples']
    cut, repair = drive['damageTick'], drive['repairTick']
    if not (0 < cut < repair < len(rows) <= 360 and drive['original'] != drive['repaired']):
        raise ValueError(f'{name} / incomplete wheel loss and restoration')
    for tick,row in enumerate(rows,1):
        owner = drive['original'] if tick <= cut else 0 if tick <= repair else drive['repaired']
        if row['tick'] != tick or row['owner'] != owner or row['present'] != bool(owner):
            raise ValueError(f'{name} / unexpected tick or owner at {tick}')
    return dict(drive,trace=name,ticks=len(rows))


def verify_routes(proof, low):
    """Only completed runs with real contact can supply a traversal."""
    expected = [('under','intact',bool(low)), ('upper','intact',False),
                ('under','cut',False), ('upper','cut',True),
                ('alternate','cut',False), ('alternate','return',False),
                ('upper','restored',False), ('pack','stock',False), ('pack','return',False)]
    trips = proof.get('trips',[])
    if len(trips)!=len(expected):
        raise ValueError('Incomplete native routes')
    previous = 0
    for trip,(name,state,blocked) in zip(trips,expected):
        if ((trip['name'],trip['state']) != (name,state)
                or trip['status'] != ('blocked' if blocked else 'traversed')
                or not previous <= trip['start'] < trip['contact'] <= trip['end']
                or not trip['progress']>0 or (not blocked and not trip['grounded'])):
            raise ValueError(f'Unverified native route {name} / {state}')
        previous = trip['end']


def validate_requests(runs, stock):
    for folder,entries in runs:
        request = json.loads((folder/'request.json').read_text())
        if request['stockSha256']!=stock or request['cases']!=entries:
            raise ValueError(f'Stale stock or changed request in {folder}')


def native(runs):
    folder,cases = runs[0]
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
    original = stock_digest(art)
    validate_requests(runs,original)
    start = monotonic()
    proc = None
    cancelled = False

    # Keep cleanup protected even if a signal arrives during staging or readback.
    def cancel(sig, frame):
        nonlocal cancelled
        cancelled = True
        if proc is not None:
            proc.terminate()

    handlers = {s:signal.signal(s,cancel) for s in (signal.SIGTERM,signal.SIGHUP,signal.SIGINT)}
    try:
        with staged(ROOT,folder,cases,runs[1:]):
            if cancelled:
                raise RuntimeError('Cancelled before Unity launch')
            batch = json.dumps(dict(folders=[str(path) for path,_ in runs]))
            proc = subprocess.Popen(cmd,env=dict(os.environ,DRYWAKE_TRIAL=batch),stdout=subprocess.DEVNULL)
            if cancelled:
                proc.terminate()
            # The guard owns the Editor process group. Wait for exit before removing inputs.
            if proc.wait() != 0:
                xml = folder/'tests.xml'
                reason = ''
                if xml.exists():
                    reason = ElementTree.parse(xml).findtext('.//test-case/failure/message','').strip()[:400]
                raise RuntimeError(f'Unity failed. {reason} See {folder}/editor.log')
            validate_requests(runs,original)
            for path,entries in runs:
                if path!=folder:
                    shutil.copyfile(folder/'tests.xml',path/'tests.xml')
                duration = verify(path,entries)
    finally:
        for sig,handler in handlers.items():
            signal.signal(sig,handler)
    if cancelled:
        raise RuntimeError('Trial cancelled')
    if digest(art) != original:
        raise RuntimeError('Art.bytes changed during trial')
    return dict(session=folder.name,editorSeconds=monotonic()-start, caseSeconds=duration, stockSha256=original, testsPassed=1)


def prepare(argv):
    cli = argparse.ArgumentParser(allow_abbrev=False,description=__doc__+' Join trials with --then to share one Editor launch.',epilog='Example: tools/try bobbin span=.52,.64 --variant 2 --scene yard')
    cli.add_argument('study')
    cli.add_argument('controls',nargs='*',help='name=value or up to three paired revisions')
    mode = cli.add_mutually_exclusive_group()
    mode.add_argument('--scene',choices=['yard','outlets','works'],default='yard')
    mode.add_argument('--vehicle',choices=['keel'],help='check the front-right fitting and guard')
    cli.add_argument('--snapshot',type=Path,help='read measured travel limits from a previous vehicle trial')
    cli.add_argument('--variant',type=int)
    cli.add_argument('--seed', type=int, help='set the works study seed (also accepts seed=N)')
    cli.add_argument('--poses',help='stage six rigid poses from one yard study')
    cli.add_argument('--check',action='store_true',help='only export and validate, no Editor or GPU')
    args = cli.parse_intermixed_args(argv)
    source = recipe(args.study).resolve()
    if not source.is_file():
        cli.error(f'No trusted study at {source}')
    variant = args.variant if args.variant is not None else (2 if source.stem=='bobbin' else 0)
    if args.snapshot:
        if not args.vehicle:
            cli.error('--snapshot needs --vehicle')
        args.snapshot = args.snapshot.resolve()
    scenario = args.vehicle or args.scene
    if args.seed is not None:
        if scenario!='works':
            cli.error('--seed needs --scene works')
        args.controls.append(f'seed={args.seed}')
    os.chdir(ROOT)
    base = ROOT/'Logs/try'
    base.mkdir(parents=True,exist_ok=True)
    folder = Path(tempfile.mkdtemp(dir=base))
    print(f'{source.stem} · {scenario} · {folder}',flush=True)
    edits = pairs(args.controls)
    if args.poses and (scenario!='yard' or len(edits)!=1):
        raise ValueError('Choose a single yard study for --poses')
    if scenario in ('outlets','works') and len(edits) != 1:
        raise ValueError(f'One revision per six-frame {scenario} trial')
    if scenario=='yard' and source.stem=='bobbin' and variant==2 and not args.controls and not args.poses:
        edits = [dict(span=.52),dict(span=.64)]
    def git(*a):
        return subprocess.check_output(['git',*a], text=True).strip()
    request = dict(id=folder.name, subject=source.stem, source=digest(source), variant=variant,
                   stockSha256=stock_digest(ROOT/'Assets/Game/App/Drywake/Art.bytes'),
                   scenario=scenario, revision=git('rev-parse','HEAD'), dirty=git('status','--short'))
    snapshot = json.loads(args.snapshot.read_text()) if args.snapshot else None
    cases = [export(folder,source,variant,edit,i,scenario,snapshot,args.poses) for i,edit in enumerate(edits)]
    if args.vehicle:
        import trial
        for i in range(len(cases)):
            trial.verify(folder/f'{i}.dwmodel')
    if request['source'] != digest(source):
        raise ValueError('Source changed during export, retry')
    (folder/'request.json').write_text(json.dumps(dict(request,cases=cases),indent=2))
    if scenario=='works' and not cases[0]['diagnostics']['ok']:
        raise ValueError('Unexpected clearance. Inspect cases[0].diagnostics in request.json')
    return args,source,folder,request,cases


def finish(args,source,folder,request,cases,start,result):
    scenario = request['scenario']
    if scenario=='works' and not args.check:
        site = site_data(folder/'0.dwmodel')
        proof = json.loads((folder/'site-result.json').read_text())
        if proof['seed'] != site['seed'] or proof['modelSha256'] != cases[0]['sha']:
            raise ValueError('Site evidence does not match this run')
        verify_routes(proof,site['low'])
        for case in cases[0]['diagnostics']['cases']:
            if case['first']:
                trip = next(t for t in proof['trips'] if (t['state'],t['name'])==(case['state'],case['name']))
                case['first']['nativeTick'] = trip['contact'] if trip['name']=='under' else trip['end']
        result.update(works=proof, diagnostics=cases[0]['diagnostics'])
        print(' · '.join(f"{t['name']}/{t['state']} {t['status']}" for t in proof['trips']))
        print(f"seed {site['seed']} · {proof['cells']} cells · {proof['lost']} lost at final cut · restored")
    if scenario=='outlets' and not args.check:
        result['outlets'] = json.loads((folder/'outlets.json').read_text())
        if (folder/'mix.wav').stat().st_size <= 44:
            raise ValueError('Missing outlet audio')
    if args.vehicle and not args.check:
        measured = json.loads((folder/'snapshot.json').read_text())
        if measured['stockSha256'] != result['stockSha256']:
            raise ValueError('Stock library changed between export and test')
        import fit
        import trial
        result['drives'] = []
        for i in range(len(cases)):
            data = trial.verify(folder/f'{i}.dwmodel')
            actual = drive_evidence(folder,i,cases[i])
            actual['fit'] = fit.report(data, measured)
            result['drives'].append(actual)
            print(f"{i} · {measured['workshop']} {actual['fit']['summary']}")
    elapsed = monotonic()-start
    if digest(source)!=request['source']:
        raise ValueError('Study changed during trial, retry')
    result.update(id=folder.name,elapsed=elapsed,mode='export' if args.check else 'graphics PlayMode',
                  requestSha256=digest(folder/'request.json'))
    return source,folder,cases,result


def publish(source,folder,cases,result):
    temporary = folder/'result.tmp'
    temporary.write_text(json.dumps(result,indent=2,allow_nan=False))
    temporary.replace(folder/'result.json')
    print(source.stem,', '.join(c['sha'][:10] for c in cases),result['mode'],f"{result['elapsed']:.2f}s",
          'checked' if result['mode']=='export' else f"1 test passed · {folder/'sheet.png'}")


def main():
    start = monotonic()
    jobs = [[]]
    for arg in sys.argv[1:]:
        if arg=='--then':
            jobs.append([])
        else:
            jobs[-1].append(arg)
    if len(jobs)>1 and any('--check' in job for job in jobs):
        raise SystemExit('Run --check individually. --then groups native trials.')
    try:
        prepared = [prepare(job) for job in jobs]
        runs = [(folder,cases) for _,_,folder,_,cases in prepared]
        result = {} if prepared[0][0].check else native(runs)
        completed = [finish(*job,start,result.copy()) for job in prepared]
        for study in completed:
            publish(*study)
    except (ValueError,RuntimeError,OSError,subprocess.SubprocessError,KeyError,IndexError,struct.error,ElementTree.ParseError) as exc:
        raise SystemExit(f'Trial failed: {exc}') from None
