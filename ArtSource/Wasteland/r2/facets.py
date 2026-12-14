"""Shared triangle soup for concept previews and imports. All dimensions in metres."""
from itertools import chain

import numpy as np


def _ears(polygon, normal):
    """A simple concave cap. Project along its most stable axis and preserve winding."""
    axis = np.argmax(abs(normal))
    xy = polygon[:, [(axis+1)%3, (axis+2)%3]]
    sign = np.sign(normal[axis])

    def side(a, b, c):
        u,v = xy[b]-xy[a]
        x,y = xy[c]-xy[a]
        return sign * (u*y-v*x)

    remaining = list(range(len(xy)))
    faces = []
    while len(remaining) > 3:
        for i,b in enumerate(remaining):
            a,c = remaining[i-1], remaining[(i+1) % len(remaining)]
            if side(a,b,c) <= 0:
                continue
            if any(min(side(a,b,p),side(b,c,p),side(c,a,p)) >= 0
                   for p in remaining if p not in (a,b,c)):
                continue
            faces.append([a,b,c])
            remaining.pop(i)
            break
        else:
            raise ValueError('Cannot triangulate cap. Supply a simple polygon or explicit triangles.')
    return polygon[faces+[remaining]]


def _fill(points, sizes, offsets, source=None):
    # Most inputs are boxes or tapered cylinders. Process equal-sized faces together.
    blocks = []
    for n in np.unique(sizes):
        ix = offsets[sizes == n,None] + np.arange(-n,0)
        if source is not None:
            ix = source[ix]
        if n == 3:
            blocks.append(points[ix])
            continue
        fan = [(0,i,i+1) for i in range(1,n-1)]
        tris = points[ix[:,fan]]
        norms = np.cross(tris[:,:,1]-tris[:,:,0], tris[:,:,2]-tris[:,:,0])
        if n == 4:
            # A reflex corner may require the other diagonal.
            swap = np.einsum('ij,ij->i', norms[:,0], norms[:,1]) < 0
            if swap.any():
                tris[swap] = points[ix[swap][:, [(1,2,3),(1,3,0)]]]
        else:
            normal = norms.sum(axis=1)
            concave = (np.einsum('ijk,ik->ij', norms,normal) <= 0).any(axis=1)
            for i in np.flatnonzero(concave):
                tris[i] = _ears(points[ix[i]],normal[i])
        blocks.append(tris.reshape(-1,3,3))
    result = blocks[0] if len(blocks) == 1 else np.concatenate(blocks)
    return result.astype(np.float32,copy=False)


def triangles(verts, faces, bevel=0):
    """Return (body, chamfers), each float32 [triangle, corner, xyz].

    Give closed solids a single flat chamfer. Supply explicit triangles for unusual
    topology. Open sheets and simple concave silhouettes work without a bevel.
    """
    empty = np.empty((0,3,3), np.float32)
    if not len(faces):
        return empty, empty
    points = np.asarray(verts)
    if points.ndim != 2 or points.shape[1] != 3 or not np.isfinite(points).all():
        raise ValueError('Expected finite xyz vertices')
    sizes = np.fromiter(map(len,faces),np.intp,count=len(faces))
    if sizes.min() < 3:
        raise ValueError('A face needs at least three corners')
    offsets = sizes.cumsum()
    v = np.fromiter(chain.from_iterable(faces),np.intp,count=offsets[-1])
    if v.min() < 0 or v.max() >= len(points):
        raise ValueError('Vertex index outside mesh')
    if not bevel:
        return _fill(points, sizes, offsets, v), empty
    if not np.isfinite(bevel) or bevel < 0:
        raise ValueError('Invalid bevel width')

    # One corner per face loop. Pair oppositely wound edges within each solid.
    corners = np.arange(len(v))
    after, before = corners+1, corners-1
    after[offsets-1] -= sizes
    before[offsets-sizes] += sizes
    end = v[after]
    keys = np.minimum(v,end)*len(points) + np.maximum(v,end)
    order = np.argsort(keys)
    a,b = order[::2], order[1::2]
    if (len(a) != len(b) or (v[a] != end[b]).any() or (v[b] != end[a]).any()
            or (keys[a[1:]] == keys[a[:-1]]).any()):
        raise ValueError('Bevel requires closed, consistently wound faces. Use bevel=0 for sheets.')

    # Inset corners along both adjacent edges. Clamp on tiny parts to avoid inversion.
    delta = points[end]-points[v]
    length = np.linalg.norm(delta,axis=1)
    step = delta * np.minimum(.4, bevel / np.maximum(length,1e-12))[:,None]
    inset = points[v] + step - step[before]
    body = _fill(inset,sizes,offsets)
    strips = np.stack([after[a],a,after[b],after[b],b,after[a]],axis=1)
    edges = [strips.reshape(-1,3)]

    # Walk neighbouring loops around each original vertex to fill the end caps.
    twin = np.empty_like(v)
    twin[a],twin[b] = b,a
    around = twin[before]
    first = np.full(len(points),len(v),np.intp)
    np.minimum.at(first,v,corners)
    counts = np.bincount(v,minlength=len(points))
    for degree in np.unique(counts):
        if not degree:
            continue
        start = first[counts == degree]
        current = around[start]
        for _ in range(degree-2):
            following = around[current]
            if (following == start).any():
                raise ValueError("Bevel requires a single closed fan at each vertex")
            edges.append(np.stack([start,current,following],axis=1))
            current = following
    return body, inset[np.concatenate(edges)].astype(np.float32)
