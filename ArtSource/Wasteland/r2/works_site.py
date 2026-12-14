"""Disposable site stamps. Coordinates are Unity X, Y up, Z, in signed bank cells."""
from collections import deque
from itertools import product

from studio import mesh, scenery
import numpy as np

CELL = {'works': .25, 'stone': .5}
# Switchyard.Paint. Apply the same surface classification used for existing studies.
PAINT = ('938f82','77766d','444846','b03d26','d6ceb0','db9539','337375',
         '+ffc06e','f0ae3d','+fa4823','2c2b29','+84dbe6','437927','9db335','e06c24')
FACES = ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1))


def xyz(x,y,z):
    """Unity metres to the study's Z-up frame."""
    return (x,-z,y)


def stamp(key, minimum, size, tint, bank='works'):
    """Append solids or carve a void with -1. Later operations win on overlap."""
    if bank not in CELL or type(tint)!=int or not -1<=tint<len(PAINT):
        raise ValueError(f'{key} / unknown bank or tint')
    if (len(minimum)!=3 or len(size)!=3 or any(type(v)!=int for v in (*minimum,*size))
            or min(size)<1):
        raise ValueError(f'{key} / integer corner and positive integer extents required')
    return dict(key=key,bank=bank,min=list(minimum),size=list(size),type=tint)


def support(node, *cells, bank='works', every=True):
    if not cells or bank not in CELL or any(len(p)!=3 or any(type(i)!=int for i in p) for p in cells):
        raise ValueError(f'{node} / expected at least one bank cell')
    return dict(node=node,all=every,anchors=[dict(bank=bank,cell=list(p)) for p in cells])


def supported(detail, banks):
    test = all if detail['all'] else any
    return test(tuple(a['cell']) in banks[a['bank']] for a in detail['anchors'])


def resolve(boxes):
    banks = {b:{} for b in CELL}
    for box in boxes:
        bank = banks[box['bank']]
        volume = product(*(range(x,x+n) for x,n in zip(box['min'],box['size'])))
        if box['type']==-1:
            for p in volume:
                bank.pop(p,None)
        else:
            bank.update(dict.fromkeys(volume,box['type']))
    return banks


def state(site, cuts=()):
    """Predict isolated works on the level fixture floor. Unity owns the verdict."""
    banks = resolve(site['boxes'])
    if cuts:
        bank = banks['works']
        for key in cuts:
            bank.pop(tuple(site[key]),None)
        grounded = {p for p in bank if p[1]==0}
        frontier = deque(grounded)
        while frontier:
            x,y,z = frontier.popleft()
            for dx,dy,dz in FACES:
                p = x+dx,y+dy,z+dz
                if p in bank and p not in grounded:
                    frontier.append(p)
                    grounded.add(p)
        banks['works'] = {p:v for p,v in bank.items() if p in grounded}
    return banks


def surfaces(banks):
    """Only exposed faces go to Metal. Unity remeshes its own collision banks."""
    with scenery():
        for name,bank in banks.items():
            if not bank:
                continue
            for i, (dx,dy,dz) in enumerate(FACES):
                axis = i//2
                # Cyclic order gives outward normals. Reorder for negative faces.
                a,b = (axis+1)%3,(axis+2)%3
                offsets = np.zeros((4,3))
                offsets[:,axis] = 1-i%2
                offsets[1:3,a] = 1
                offsets[2:,b] = 1
                if i%2:
                    offsets = offsets[::-1]
                visible = {}
                for (x,y,z),tint in bank.items():
                    if (x+dx,y+dy,z+dz) not in bank:
                        color = PAINT[tint] if name=='works' else ('9b6745','bd8755','bc7640')[(y//2)%3]
                        visible.setdefault(color,[]).append((x,y,z))
                for color,points in visible.items():
                    vertices = (np.asarray(points)[:,None,:]+offsets).reshape(-1,3)*CELL[name]
                    faces = np.arange(len(vertices)).reshape(-1,4).tolist()
                    mesh(vertices[:,(0,2,1)]*(1,-1,1), faces, color)
