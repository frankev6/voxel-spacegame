"""Keel view replay. The driving simulation runs in Unity, never in this module."""
import json
import math
from pathlib import Path

import numpy as np

import model
import poses
from transfer import _axes as B, _rotation


def blend(a,b,t):
    """GarageView interpolates channels, then applies rotation and guard rise."""
    if t == 0 or t == 1:
        return a if t == 0 else b
    if not 0 < t < 1:
        raise ValueError('Blend outside [0,1]')
    if (not a['present'] or not b['present'] or a['owner'] != b['owner'] or
            a['revision'] != b['revision'] or b.get('reset') or b['tick'] != a['tick']+1):
        raise ValueError(f"Cannot interpolate across break at tick {b['tick']}")
    delta = (b['spin']-a['spin'])%360
    if delta > 180:
        delta -= 360
    return dict(tick=a['tick']+t,owner=a['owner'],revision=a['revision'],present=True,
                spin=a['spin']+t*delta,
                **{k:a[k]+t*(b[k]-a[k]) for k in ('travel','steer')})


def sample(row,wheel,guard):
    present = row['present']
    up = (0,0,1)
    travel = row['travel'] if present else 0.
    local = {guard:poses.slide(up,max(0,travel-.1))}
    if present:
        local[wheel] = (poses.slide(up,travel) @ poses.rotor(up,row['steer'])
                        @ poses.rotor((1,0,0),row['spin']))
    result = poses.pose(local)
    if not present:
        result['hidden'].add(wheel)
        for name,(parent,_,_) in model.nodes.items():
            if parent in result['hidden']:
                result['hidden'].add(name)
    return result


def verify_sample(row,m,wheel,guard,hub):
    """Compare directly with sampled Unity poses, before selecting preview frames."""
    def check(key,xyz):
        expected = np.asarray(row[key],dtype=float)
        if expected.shape != (3,) or not np.isfinite(expected).all():
            raise ValueError(f"tick {row['tick']} / malformed {key} point")
        error = abs(B@xyz-expected)
        if max(error) > .0011:
            raise ValueError(f"tick {row['tick']} / {key} delta {error*1000} mm")

    def point(key,offset=(0,0,0)):
        _,origin,basis = model.nodes[key]
        return m[key][:3,:3] @ (origin+basis@offset) + m[key][:3,3]

    if row['present']:
        check('hub',point(hub))
        check('rim',point(wheel,(0,0,.75)))
        q = np.asarray(row['rotation'],dtype=float)
        if q.shape != (4,) or not math.isclose(np.linalg.norm(q),1,abs_tol=1e-4):
            raise ValueError(f"tick {row['tick']} / malformed rotation")
        actual = _rotation(B @ m[wheel][:3,:3] @ model.nodes[wheel][2] @ B.T)
        angle = math.degrees(2*math.acos(min(1.,abs(q@actual)/np.linalg.norm(q))))
        if angle > .1:
            raise ValueError(f"tick {row['tick']} / {wheel} orientation delta {angle:.3f}°")
    check('guard',point(guard))
    check('lip',point('lip'))


def replay(data,model_sha,source_sha):
    if data.get('version') != 1 or data.get('hz') != 60:
        raise ValueError('Expected a version 1, 60 Hz garage trace')
    if data.get('modelSha256') != model_sha or data.get('sourceSha256') != source_sha:
        raise ValueError('Stale trace. Match the study and controls or repeat the native trial.')
    rows = data['samples']
    if not 1 <= len(rows) <= 360:
        raise ValueError('Expected a bounded trace of up to 360 ticks')
    parts = sorted(model.fittings.values(),key=lambda p:p['profile'])
    if [p['profile'] for p in parts]!=[2,6] or parts[1]['min']!=data.get('slot'):
        raise ValueError('Study and recorded Keel slot do not match')
    guard,wheel = (p['node'] for p in parts)
    if model.nodes.get('lip', ('',))[0] != guard:
        raise ValueError('Missing lip under guard')
    prior = None
    samples = []
    removed = set()
    for row in rows:
        tick = row['tick']
        if prior and (tick<=prior['tick'] or tick!=prior['tick']+1 and not row.get('reset')):
            raise ValueError(f"Missing or unordered tick after {prior['tick']}")
        if prior and row['revision'] < prior['revision']:
            raise ValueError(f"tick {tick} / stale revision")
        if bool(row['owner']) != row['present']:
            raise ValueError(f"tick {tick} / invalid owner")
        if row['present'] and not all(math.isfinite(row[key]) for key in ('spin','deltaSpin','steer','travel')):
            raise ValueError(f"tick {tick} / nonfinite channel")
        if prior and prior['present'] and row['owner'] != prior['owner']:
            removed.add(prior['owner'])
        if row['owner'] in removed:
            raise ValueError(f"tick {tick} / reused a removed wheel")
        if (prior and row['present'] and prior['owner']==row['owner'] and
                not row.get('reset') and prior['revision']==row['revision']):
            drift = math.remainder(row['spin']-prior['spin']-row['deltaSpin'],360)
            if abs(drift) > .1:
                raise ValueError(f"tick {tick} / spin increment delta {drift:.3f}°")
        result = sample(row,wheel,guard)
        verify_sample(row,result['matrices'],wheel,guard,parts[1]['mount'])
        mid = row.get('mid') or {}
        if len(mid.get('hub') or []) == 3:
            if prior is None:
                raise ValueError(f'tick {tick} / no previous sample for half-step')
            between = blend(prior,row,.5)
            halfway = sample(between,wheel,guard)
            verify_sample(dict(mid,**between),halfway['matrices'],wheel,guard,parts[1]['mount'])
        result.update(time=(tick-rows[0]['tick'])/60.,label=f"tick {tick} · owner {row['owner']}")
        samples.append(result)
        prior = row
    return samples


def read(filename,model_sha,source_sha):
    data = json.loads(Path(filename).read_text())
    samples = replay(data,model_sha,source_sha)
    rows = data['samples']
    present = [i for i,row in enumerate(rows) if row['present']]
    if not present:
        raise ValueError('No live wheel poses in trace')
    peak = max(present,key=lambda i:rows[i]['travel'])
    turn = max(present,key=lambda i:abs(rows[i]['steer']))
    loss = next((i for i,row in enumerate(rows) if not row['present']),None)
    repair = next((i for i in present if loss is not None and i>loss),None)
    chosen = [0,turn,peak,loss,repair,len(rows)-1]
    available = set(i for i in chosen if i is not None)
    while len(available) < min(6,len(rows)):
        available.add(max(range(len(rows)),key=lambda i:min(abs(i-j) for j in available)))
    selected = sorted(available)
    interior = sum(len((row.get('mid') or {}).get('hub') or []) == 3 for row in rows)
    print(f'TRACE {len(samples)} exact ticks, {interior} half steps verified')
    return samples, selected
