"""Rigid study poses in authoring metres. Every sample starts from model.nodes."""
import math
import numpy as np

import model


def _unit(direction):
    v = np.asarray(direction,dtype=float)
    n = np.linalg.norm(v)
    if v.shape != (3,) or not np.isfinite(n) or n < 1e-10:
        raise ValueError(f'Expected a nonzero finite axis, got {direction}')
    return v/n


def _limit(value, limits):
    if not np.isfinite(value):
        raise ValueError('Nonfinite motion input')
    if limits is None:
        return value
    lo, hi = limits
    if not np.isfinite([lo,hi]).all() or lo > hi:
        raise ValueError(f'Reversed or invalid limits {limits}')
    return min(hi,max(lo,value))


def frame(rotation=np.eye(3), origin=(0,0,0)):
    matrix = np.eye(4)
    matrix[:3,:3] = rotation
    matrix[:3,3] = origin
    return matrix


def slide(axis, metres, limits=None):
    return frame(origin=_unit(axis)*_limit(metres,limits))


def rotor(axis, degrees):
    x,y,z = _unit(axis)
    angle = math.radians(_limit(degrees,None))
    cross = np.array(((0,-z,y),(z,0,-x),(-y,x,0)))
    return frame(np.eye(3)+math.sin(angle)*cross+(1-math.cos(angle))*(cross @ cross))


def hinge(axis, degrees, limits):
    return rotor(axis, _limit(degrees,limits))


def _align(a,b):
    a,b = _unit(a),_unit(b)
    axis = np.cross(a,b)
    angle = math.degrees(math.atan2(np.linalg.norm(axis),a@b))
    if np.linalg.norm(axis) < 1e-10:
        axis = np.cross(a,np.eye(3)[np.argmin(abs(a))])
    return rotor(axis,angle)[:3,:3]


def two_link(base, elbow, tip, target, hint=None):
    """Return local rotations for nested pins in a common rest basis, plus missed metres."""
    a,b,c,goal = map(lambda p:np.asarray(p,dtype=float),(base,elbow,tip,target))
    upper,lower = np.linalg.norm(b-a),np.linalg.norm(c-b)
    distance = np.linalg.norm(goal-a)
    forward = _unit(goal-a if distance > 1e-10 else c-a if np.any(c!=a) else b-a)
    reach = np.clip(distance,abs(upper-lower),upper+lower)
    side = b-a if hint is None else np.array(hint,dtype=float)
    side = side-forward*(side@forward)
    if np.linalg.norm(side) < 1e-10:
        side = np.cross(forward,np.eye(3)[np.argmin(abs(forward))])
    along = (upper**2-lower**2+reach**2)/(2*reach) if reach else 0
    knee = a+forward*along+_unit(side)*math.sqrt(max(0,upper**2-along**2))
    top = _align(b-a,knee-a)
    bottom = _align(c-b,a+forward*reach-knee)
    return frame(top), frame(top.T @ bottom), abs(float(distance-reach))


def _span(a,b,start,end):
    """Keep both caps. Stretch only along the original chord."""
    source, target = b-a,end-start
    if np.linalg.norm(target) < 1e-8:
        return None
    direction = _unit(source)
    stretch = np.linalg.norm(target)/np.linalg.norm(source)
    linear = _align(source,target) @ (np.eye(3)+(stretch-1)*np.outer(direction,direction))
    return frame(linear,start-linear@a)


def pose(local, spans=None):
    """Local deltas or (node, matrix) pairs → absolute rest-to-pose matrices."""
    spans = spans or {}
    changes, matrices, hidden, visiting = {}, {}, set(), set()
    for name, value in (local.items() if isinstance(local,dict) else local):
        if name in changes or name in spans:
            raise ValueError(f'{name} has competing writers')
        value = np.asarray(value,dtype=float)
        if (value.shape != (4,4) or not np.isfinite(value).all() or
                not np.allclose(value[3],[0,0,0,1]) or np.linalg.det(value[:3,:3]) < 1e-10):
            raise ValueError(f'{name} needs a finite nonsingular transform')
        changes[name] = value
    unknown = (changes.keys() | spans.keys()) - model.nodes.keys()
    if unknown:
        raise ValueError(f'Missing part {sorted(unknown)[0]}')

    def resolve(name):
        if name in matrices:
            return matrices[name]
        if name not in model.nodes or name in visiting:
            raise ValueError(f'Missing endpoint or cycle at {name}')
        visiting.add(name)
        parent, origin, basis = model.nodes[name]
        result = resolve(parent) if parent else np.eye(4)
        if name in spans:
            a,b = spans[name]
            ma,mb = resolve(a),resolve(b)
            p,q = model.nodes[a][1],model.nodes[b][1]
            result = _span(p,q,ma[:3,:3]@p+ma[:3,3],mb[:3,:3]@q+mb[:3,3])
            if result is None or a in hidden or b in hidden:
                hidden.add(name)
                result = np.eye(4)
        elif name in changes:
            result = result @ frame(basis,origin) @ changes[name] @ frame(basis.T,-basis.T@origin)
        if parent in hidden:
            hidden.add(name)
        visiting.remove(name)
        matrices[name] = result
        return result

    for name in model.nodes:
        resolve(name)
    return dict(matrices=matrices,hidden=hidden)


def sequence(recipe, name, fps=None):
    """Six inspection samples by default. Periodic drivers omit the duplicated end."""
    motions = recipe.get('MOTION',{})
    if name not in motions:
        raise ValueError(f'No motion {name}, available: {", ".join(motions) or "none"}')
    duration, loop = motions[name]
    if duration < 0 or not math.isfinite(duration) or (fps is not None and fps <= 0):
        raise ValueError('Invalid duration or sample rate')
    count = max(1,round(duration*fps)) if fps else 6
    times = np.linspace(0,1,count if duration else 1,endpoint=not loop)
    samples = []
    for t in times:
        sample = pose(recipe['poses'](name,float(t)),recipe.get('SPANS'))
        sample.update(time=float(t*duration),label=f'{name} {t*duration:.2f}s')
        samples.append(sample)
    return samples
