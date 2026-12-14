"""Write DW02 vertex records plus a small parent-first table for the Unity importer."""
from collections import defaultdict
import json
import math
import os
from pathlib import Path
import struct
import tempfile

import numpy as np

import model

# The game already rotates mesh points and normals. Only transform nodes here.
_axes = np.array(((1,0,0),(0,0,1),(0,-1,0)))
_identity = np.eye(3)
_vertex = np.dtype([('point','<i2',3),('normal','i1',3),('color','u1',3),('kind','u1'),('pad','u1',3)])


def _rotation(matrix):
    """XYZW from a proper rotation. Use the largest component even at half turns."""
    (a,b,c),(d,e,f),(g,h,i) = matrix
    products = np.array(((1+a-e-i,b+d,c+g,h-f),
                         (b+d,1-a+e-i,f+h,c-g),
                         (c+g,f+h,1-a-e+i,d-b),
                         (h-f,c-g,d-b,1+a+e+i)))
    q = products[np.argmax(products.diagonal())]
    return (q / np.linalg.norm(q)).tolist()


def indexed(chunks, millimetres=1):
    """Quantize once. Merge only identical positions, normals, pigments and surface IDs."""
    rows = np.zeros((sum(len(p) for _,p in chunks),3), dtype=_vertex)
    points = np.concatenate([p for _,p in chunks])
    quantized = np.rint(points * (1000./millimetres))
    if not np.isfinite(quantized).all() or np.max(np.abs(quantized)) > 32767:
        raise ValueError('Out of range mesh. Split the subject at a local pivot.')
    rows['point'] = quantized
    normals = np.cross(points[:,1]-points[:,0], points[:,2]-points[:,0])
    length = np.linalg.norm(normals, axis=1)
    rows['normal'] = np.rint(normals * (127/np.maximum(length,1e-30))[:,None])[:,None,:]
    start = 0
    for color, verts in chunks:
        if color.startswith('~'):
            # Keep both RGB555 endpoints intact. Color32.a in 128..191
            # marks a paired pigment and carries the upper six payload bits.
            word = model._metal_paint(color).to_bytes(4, 'big')
            rgb,kind = word[1:],word[0]
        else:
            rgb,kind = model.surface(color)
        batch = rows[start:start+len(verts)]
        batch['color'] = tuple(rgb)
        batch['kind'] = kind
        start += len(verts)
    # Tiny bevel tips can collapse to a line at the game's millimetre precision.
    a,b,c = quantized.astype(np.int64).transpose(1,0,2)
    keep = (length > 0) & np.any(np.cross(b-a,c-a), axis=1)
    if not keep.any():
        raise ValueError('Mesh is empty after quantization')
    packed, indices = np.unique(rows[keep].view('V16').ravel(),return_inverse=True)
    return (len(packed), indices.size, packed.tobytes()+indices.astype('<u4').tobytes())


def encode(chunks):
    by_name = defaultdict(list)
    for name,color,vertices in chunks:
        if name:
            by_name[name].append((color,vertices))
    if not by_name:
        raise ValueError('No named geometry. Wrap the subject in with part("body"): before exporting.')
    for entry in model.fittings.values():
        if entry['node'] not in by_name:
            raise ValueError(f"{entry['id']} / missing mesh on {entry['node']}")
    records = bytearray(struct.pack('<4sI',b'DWM1',len(by_name)))
    hierarchy = []
    for name,(parent,origin,turn) in model.nodes.items():
        _,base,basis = model.nodes[parent] if parent else ('',np.zeros(3),_identity)
        entry = dict(name=name,parent=parent,mesh='',
                     position=(_axes @ basis.T @ (origin-base)).tolist(),
                     rotation=_rotation(_axes @ basis.T @ turn @ _axes.T))
        hierarchy.append(entry)
        if name not in by_name:
            continue
        # Bake inherited scale into vertices, never into socket transforms.
        local = [(color,(points-origin) @ turn) for color,points in by_name[name]]
        extent = max(np.abs(p).max() for _,p in local)
        step = max(1,math.ceil(extent * 1000/32767))
        if step > 1024:
            raise ValueError(f'{name} exceeds the maximum extent. Split into local parts.')
        n,m,data = indexed(local,step)
        entry.update(mesh=name,millimetres=step)
        records.extend(bytes([len(name)])+name.encode('ascii')+struct.pack('<II',n,m))
        records.extend(data)
        print(f'MESH {name} {n} vertices {m//3} triangles {step}mm')
    records.extend(json.dumps(dict(nodes=hierarchy),separators=(',',':'),allow_nan=False).encode())
    return records


def save(output, data):
    """Keep the last successful asset and its .meta stable while an edit is in flight."""
    path = Path(output)
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.is_file() and path.read_bytes() == data:
        return
    with tempfile.NamedTemporaryFile(dir=path.parent, prefix='.', delete=False) as temp:
        tmp = Path(temp.name)
        try:
            temp.write(data)
            temp.close()
            os.replace(tmp,path)
        finally:
            tmp.unlink(missing_ok=True)
