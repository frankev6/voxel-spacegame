"""The authored scene. Named parts go to Unity, all visible surfaces go to Metal."""
from collections import defaultdict
from contextlib import contextmanager
import json
from pathlib import Path
import re

import numpy as np
import shapes

_settings = Path(__file__).resolve().parents[3]/'docs/design/wasteland/approved/settings/enamel.json'
_palette = {v['key']: v['hex'] for v in json.loads(_settings.read_text())['palette'].values()}
_rocks = set('9b6745 e3b686 ad825d 574843 bd8755 bc7640 954d2b 683720 edbc73 b07a4e 643c29'.split())
_wear = {'coat','trim','172026','743320','464f51','c5b799'}
nodes = {}
sockets = set()
fittings = {}
_batches = defaultdict(list)
_owner = ''


def surface(key):
    # @ selects wet chitin and @+ its breathing luminous pores (Ochre 10/11).
    chitin = key.startswith('@')
    if chitin:
        key = key[1:]
    rgb = bytes.fromhex(_palette.get(key, key).lstrip('+'))
    if len(rgb) != 3:
        raise ValueError(f'Expected a six-digit pigment, got {key!r}')
    kind = (1 if key.startswith('+') or key in ('beacon','dial') else 2 if key == 'coat'
            else 3 if key == 'glass' else 4 if key in ('918c7c','464f51','ac7941') else 0)
    return rgb, (10 + (kind == 1) if chitin else kind)


def _capture(vertices, faces, color, bevel):
    _batches[_owner or '', color, bevel].append((vertices, faces))


def clear_geometry():
    _batches.clear()


def reset():
    global _owner
    _owner = ''
    nodes.clear()
    sockets.clear()
    fittings.clear()
    clear_geometry()
    shapes.reset()
    shapes.emit = _capture


def valid_name(name):
    return isinstance(name, str) and re.fullmatch(r'[A-Za-z0-9_-]{1,100}', name)


def _node(name, pivot):
    if not valid_name(name) or name in nodes:
        raise ValueError(f'Invalid or duplicate part or socket name: {name!r}')
    nodes[name] = (_owner, shapes.point(pivot), shapes.rotation())


@contextmanager
def _use(name):
    global _owner
    previous, _owner = _owner, name
    try:
        yield
    finally:
        _owner = previous


def part(name, pivot=(0,0,0)):
    """Name a moving group in the current frame without moving any vertices."""
    if _owner is None:
        return scenery()
    _node(name, pivot)
    return _use(name)


def socket(name, center=(0,0,0)):
    """An empty transform, oriented by the enclosing at()."""
    if _owner is not None:
        _node(name, center)
        sockets.add(name)


def fitting(name, *, profile, mount, cells=None, axle=None, travel=None, boxes=(), rubber=None):
    """Tag this part, including raw mesh() geometry, with an existing stock fit."""
    if _owner is None:
        return
    if not _owner or not valid_name(name) or name in fittings:
        raise ValueError(f'Expected a part and unique fitting ID for {name!r}')
    if any(other['node'] == _owner for other in fittings.values()):
        raise ValueError(f'{_owner} already owns a fitting')
    import trial
    item = trial.describe(name, _owner, profile, mount, cells, axle, travel)
    if boxes:
        item['boxes'] = [trial.proxy(*args) for args in boxes]
    if axle is not None:
        # Width in the actual mesh includes the asymmetric trim. Keep a
        # separate envelope for rubber, which sweeps much closer to the guard.
        _, origin, basis = nodes[_owner]
        groups = [(color, v) for (owner,color,_),items in _batches.items()
                  if owner == _owner for v,_ in items]
        if groups:
            x = np.einsum('ij,j->i',np.concatenate([v for _,v in groups])-origin,basis[:,0])
            item['width'] = [float(x.min()),float(x.max())]
        tyres = [v for color,v in groups if color in ('1c2021','292c2b')]
        if rubber is None and tyres:
            points = np.einsum('ij,jk->ik',np.concatenate(tyres)-origin,basis)
            rubber = abs(points[:,0]).max(), np.linalg.norm(points[:,1:],axis=1).max()
        if rubber is not None:
            if len(rubber) != 2 or not all(np.isfinite(v) and 0 < v <= 5 for v in rubber):
                raise ValueError(f'{name} / provide (half width, radius) in metres')
            item['rubber'] = list(map(float,rubber))
    fittings[name] = item


def scenery():
    """Include props in the shot but keep them out of the exported hierarchy."""
    return _use(None)


def batches(*, subject_only=False, stock=False, rolled=True):
    from facets import triangles
    for (owner, color, bevel), items in _batches.items():
        if subject_only and not owner:
            continue
        vertices = np.concatenate([v for v, _ in items])
        faces = []
        offset = 0
        for v, polys in items:
            faces.extend(tuple(i+offset for i in face) for face in polys)
            offset += len(v)
        edge = 0 if stock and (not rolled or bevel < .009) else bevel
        body, edges = triangles(vertices, faces, edge)
        if len(body):
            yield owner, color, body
        if len(edges):
            exposed = color in ('coat','mark','trim','464f51','172026','743320') and bevel <= .016
            yield owner, '918c7c' if exposed else color, edges


def _metal_paint(color):
    # Only Metal has a two-colour glow. Store both RGB555 endpoints in the
    # paint word. The high bit is clear on ordinary paint and constant lights.
    if color.startswith('~'):
        if not re.fullmatch(r'~[0-9a-fA-F]{6}:[0-9a-fA-F]{6}',color):
            raise ValueError('Expected ~rrggbb:rrggbb for an iridescent glow')
        def packed(hex_code):
            r,g,b = (round(v*31/255) for v in bytes.fromhex(hex_code))
            return r<<10 | g<<5 | b
        return 0x80000000 | packed(color[1:7])<<15 | packed(color[8:])
    rgb,kind = surface(color)
    return int.from_bytes(rgb,'big') | ((kind in (1,11)) << 24)


def metal_mesh(chunks, owners=None):
    """The native shader takes one packed pigment and wear class per triangle."""
    for owner, color, verts in chunks:
        buf = np.empty((len(verts),11), dtype='<f4')
        for i in range(3):
            p = buf[:,i*4:i*4+3]
            p[:,0], p[:,1], p[:,2] = verts[:,i,0], verts[:,i,2], -verts[:,i,1]
        buf.view('<u4')[:,3] = _metal_paint(color)
        buf.view('<u4')[:,7] = 1 if color in _rocks else 2 if color in _wear else 0
        if owners:
            # High bits select the transform. The low two bits retain the wear class.
            buf.view('<u4')[:,7] |= owners.get(owner, 0) << 2
        yield buf.tobytes()
