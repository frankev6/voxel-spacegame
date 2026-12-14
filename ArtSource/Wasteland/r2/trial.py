"""Private fitting study data. Only DWM1 ever crosses the art import boundary."""
import hashlib
import json
import os
from pathlib import Path
import sys

import numpy as np

import garage_fleet
import model
import shapes
from transfer import _axes, save


ROOT = Path(__file__).resolve().parents[3]
CELL = .25


def describe(name, node, profile, mount, cells, axle, travel):
    """The fitted part's own rest transform defines the turn and signed box."""
    if type(profile) is not int or not 0 <= profile < len(garage_fleet.sizes):
        raise ValueError(f'{name} / unknown profile {profile!r}, needs game code or a stock mapping')
    size = garage_fleet.sizes[profile]
    if cells is not None and (tuple(cells) != size or any(type(c) is not int for c in cells)):
        raise ValueError(f'{name} / profile {profile} needs {size} cells before turning')
    _, center, rotation = model.nodes[node]
    if mount not in model.sockets or model.nodes[mount][0] != node:
        raise ValueError(f'{name} / missing socket {mount!r} directly on {node}')
    origin = model.nodes[mount][1]
    if not np.allclose(origin, center, rtol=0, atol=1e-6):
        raise ValueError(f'{name} / {mount} at {tuple(_axes @ origin)} m, expected {tuple(_axes @ center)} m')
    # A signed permutation rotates the box about its centre. Its absolute
    # value rotates the extents, including reflection of the far Y boundary.
    basis = np.rint(rotation).astype(int)
    if (not np.allclose(rotation, basis, atol=1e-7) or basis[2,2] != 1 or
            not np.array_equal(basis.T @ basis, np.eye(3)) or np.linalg.det(basis) < 0):
        raise ValueError(f'{name} / expected a quarter turn about Z')
    turn = [(1,0),(0,1),(-1,0),(0,-1)].index(tuple(basis[:2,0]))
    dimensions = abs(_axes @ basis) @ size
    minimum = _axes @ center / CELL - dimensions * .5
    if not np.allclose(minimum, np.rint(minimum), rtol=0, atol=1e-6):
        raise ValueError(f'{name} / off grid at {tuple(minimum)} cells')
    item = dict(id=name, node=node, profile=profile, mount=mount, turn=turn,
                min=np.rint(minimum).astype(int).tolist(), cells=dimensions.tolist())
    if profile in (6,15,16,25) or axle is not None or travel is not None:
        for key, axis, expected in [('axle',axle,(1,0,0)), ('travel',travel,(0,0,1))]:
            if not np.array_equal(axis, expected):
                raise ValueError(f'{name} / {key} expected local {expected}, got {axis}')
            item[key] = (_axes @ axis).tolist()
    return item


def proxy(name, center, size):
    """Explicit enclosing box in rig metres, including the current visual offset."""
    origin = shapes.point(center)
    extents = [abs(_axes @ (shapes.point(origin_delta+center)-origin)) for origin_delta in np.diag(size)]
    return dict(name=name, center=(_axes @ origin).tolist(), size=np.sum(extents,axis=0).tolist())


def _digest(data):
    return hashlib.sha256(data).hexdigest()


def _inputs(source):
    # Use stable relative names, excluding the destination and machine paths.
    helpers = {source, model._settings}
    for module in list(sys.modules.values()):
        file = getattr(module, '__file__', '') or ''
        if isinstance(file, str) and file.endswith('.py') and file.startswith((str(ROOT/'ArtSource'), str(source.parent))):
            helpers.add(Path(file))
    return sorted(Path(os.path.relpath(p, ROOT)).as_posix() for p in helpers)


def source_digest(files):
    entries = [(f, _digest((ROOT/f).read_bytes())) for f in files]
    return _digest(json.dumps(entries, separators=(',',':')).encode())


def verify(path):
    """Refuse a stale recipe, altered helper, interrupted pair or incompatible version."""
    path = Path(path)
    data = json.loads(path.with_suffix('.trial.json').read_text())
    if data['version'] != 1 or _digest(path.read_bytes()) != data['modelSha256']:
        raise ValueError(f'{path.name} / unsupported trial version or stale model digest')
    if source_digest(data['inputs']) != data['sourceSha256']:
        raise ValueError(f'{path.name} / stale source digest, export the study again')
    return data


def publish(path, data, recipe, variant, seed, content):
    path = Path(path).resolve()
    if ROOT/'Logs' not in path.parents:
        save(path, data)  # Selected art can still go through ordinary import.
        return
    meta = path.with_suffix('.trial.json')
    if not model.fittings:
        save(path, data)
        meta.unlink(missing_ok=True)
        return
    source = Path(recipe['__file__'])
    if not model.valid_name(recipe.get('CASE')):
        raise ValueError('Set CASE to a trial name for a fitted study')
    if source.read_bytes() != content:
        raise ValueError(f'{source.name} changed while exporting')
    files = _inputs(source)
    info = dict(version=1, recipe=source.stem, variant=variant, seed=seed, case=recipe['CASE'],
                controls=[dict(name=k,value=v) for k,v in sorted(recipe.get('DESIGN',{}).items())],
                modelSha256=_digest(data), inputs=files, sourceSha256=source_digest(files),
                parts=list(model.fittings.values()))
    description = json.dumps(info, separators=(',',':'), allow_nan=False).encode()
    # Validate everything before replacing either file. Metadata is the commit
    # marker. Roll back on an ordinary write failure, reject torn pairs on read.
    previous = path.read_bytes() if path.exists() else None
    save(path, data)
    try:
        save(meta, description)
    except OSError:
        if previous is None:
            path.unlink(missing_ok=True)
        else:
            save(path, previous)
        raise
